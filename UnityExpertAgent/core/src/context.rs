//! Read the Unity editor patch and package state without resolving dependencies.

use crate::assets::{is_link, read_text};
use regex::Regex;
use serde_json::{json, Map, Value};
use std::collections::{BTreeMap, BTreeSet};
use std::fs;
use std::io::ErrorKind;
use std::path::{Path, PathBuf};
use std::sync::OnceLock;

pub fn valid_package_id(id: &str) -> bool {
    let mut bytes = id.bytes();
    bytes.next().is_some_and(|b| b.is_ascii_alphanumeric())
        && bytes.all(|b| b.is_ascii_alphanumeric() || matches!(b, b'.' | b'_' | b'-'))
}

fn read_dependencies(dir: &Path, name: &str) -> Result<Option<Map<String, Value>>, String> {
    let invalid = || format!("Could not read {name} as JSON.");
    let text = match fs::read_to_string(dir.join(name)) {
        Ok(text) => text,
        Err(error) if error.kind() == ErrorKind::NotFound => return Ok(None),
        Err(_) => return Err(invalid()),
    };
    let mut document: Value = serde_json::from_str(text.strip_prefix('\u{feff}').unwrap_or(&text))
        .map_err(|_| invalid())?;
    let Some(Value::Object(dependencies)) = document.get_mut("dependencies").map(Value::take)
    else {
        return Err(format!("Missing dependencies object in {name}."));
    };
    if dependencies.keys().any(|key| !valid_package_id(key)) {
        return Err(format!("Invalid package identifier in {name}."));
    }
    Ok(Some(dependencies))
}

fn safe_version(value: &Value) -> Value {
    // Both files can contain private Git URLs and local paths in version fields.
    static VERSION: OnceLock<Regex> = OnceLock::new();
    let pattern = VERSION.get_or_init(|| {
        Regex::new(r"^[0-9]+\.[0-9]+\.[0-9]+(?:[-+][0-9A-Za-z.+-]+)?$").expect("version regex")
    });
    match value.as_str() {
        Some(version) if pattern.is_match(version) => value.clone(),
        _ => Value::Null,
    }
}

pub fn snapshot(project: &Path, selection: &[String]) -> Result<Value, String> {
    if selection.iter().any(|id| !valid_package_id(id)) {
        return Err("--package requires a package ID.".into());
    }
    let text = fs::read_to_string(project.join("ProjectSettings/ProjectVersion.txt"))
        .map_err(|_| "Could not read ProjectSettings/ProjectVersion.txt.")?;
    let settings = text
        .strip_prefix('\u{feff}')
        .unwrap_or(&text)
        .replace('\r', "\n");
    let editor = Regex::new(r"(?m)^m_EditorVersion:\s*([0-9][a-zA-Z0-9.-]*)\s*$")
        .expect("editor version regex")
        .captures(&settings)
        .ok_or("Missing m_EditorVersion in ProjectVersion.txt.")?;

    let dir = project.join("Packages");
    let manifest = read_dependencies(&dir, "manifest.json")?;
    let locked = read_dependencies(&dir, "packages-lock.json")?;
    let names: BTreeSet<&String> = if selection.is_empty() {
        manifest
            .iter()
            .chain(locked.iter())
            .flat_map(Map::keys)
            .collect()
    } else {
        selection.iter().collect()
    };
    let mut rows = Map::new();
    for name in names {
        let mut row = json!({});
        let requested = manifest.as_ref().and_then(|deps| deps.get(name));
        if let Some(version) = requested {
            row["requested_version"] = safe_version(version);
        }
        if let Some(entry) = locked.as_ref().and_then(|deps| deps.get(name)) {
            if !entry.is_object() {
                return Err("Invalid package entry in packages-lock.json.".into());
            }
            const SOURCES: &[&str] = &[
                "registry",
                "builtin",
                "git",
                "local",
                "local-tarball",
                "embedded",
            ];
            let source = entry["source"]
                .as_str()
                .filter(|s| SOURCES.contains(s))
                .unwrap_or("unknown");
            row["source"] = json!(source);
            row["state"] = json!("locked");
            row["resolved_version"] = safe_version(&entry["version"]);
        } else if requested.is_some() {
            row["state"] = json!("requested_only");
        } else {
            row["state"] = json!(if locked.is_some() {
                "not_listed"
            } else {
                "unknown"
            });
        }
        rows.insert(name.clone(), row);
    }
    Ok(json!({
        "editor_version": &editor[1],
        "manifest_available": manifest.is_some(),
        "lock_available": locked.is_some(),
        "packages": rows,
    }))
}

// Cache suffixes may be hashes. Validate package names and versions against
// the lockfile and leave ambiguous installations out of both lookup paths.
pub fn installed_packages(
    project: &Path,
    snapshot: &Value,
    notes: &mut BTreeSet<String>,
) -> Result<BTreeMap<String, PathBuf>, String> {
    let library = project.join("Library");
    let cache = library.join("PackageCache");
    if snapshot["lock_available"] != true || is_link(&library) || is_link(&cache) || !cache.is_dir()
    {
        notes.insert("Package lookup needs a lockfile and local Library/PackageCache.".into());
        return Ok(BTreeMap::new());
    }
    let mut installed = BTreeMap::<String, Vec<PathBuf>>::new();
    for entry in fs::read_dir(cache).map_err(|_| "Cannot read Library/PackageCache.")? {
        let path = entry
            .map_err(|_| "Cannot enumerate package directory.")?
            .path();
        if is_link(&path) || !path.is_dir() {
            continue;
        }
        let Some((id, _)) = path
            .file_name()
            .and_then(|s| s.to_str())
            .and_then(|s| s.split_once('@'))
        else {
            continue;
        };
        let locked = &snapshot["packages"][id];
        if !matches!(locked["source"].as_str(), Some("registry" | "builtin"))
            || !locked["resolved_version"].is_string()
        {
            continue;
        }
        let raw = read_text(&path.join("package.json"), 1024 * 1024, notes);
        let Ok(info) = serde_json::from_str::<Value>(&raw) else {
            notes.insert("Skipped unreadable package metadata.".into());
            continue;
        };
        if info["name"] == id && info["version"] == locked["resolved_version"] {
            installed.entry(id.to_owned()).or_default().push(path);
        }
    }
    let mut unique = BTreeMap::new();
    for (id, mut folders) in installed {
        if folders.len() == 1 {
            unique.insert(id, folders.pop().expect("single directory"));
        } else {
            notes.insert(format!("Multiple matching cache directories for {id}."));
        }
    }
    Ok(unique)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn package_versions_hide_dependency_locations() {
        for value in [
            json!("file:../local-package"),
            json!("https://example.invalid/repo.git#1.2.3"),
            json!("1.2.3+file:/private"),
            json!({"url": "private"}),
        ] {
            assert_eq!(safe_version(&value), Value::Null);
        }
        let version = json!("1.2.3-preview.4+build.2");
        assert_eq!(safe_version(&version), version);
    }
}
