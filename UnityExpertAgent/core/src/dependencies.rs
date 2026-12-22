//! Follow Unity's serialized file references using GUIDs from sibling .meta files.
use crate::assets::{is_link, local_file, read_text, relative, root, walk};
use regex::Regex;
use serde_json::{json, Value};
use std::collections::{BTreeMap, BTreeSet, VecDeque};
use std::path::{Path, PathBuf};
use std::sync::LazyLock;

const EDGE_LIMIT: usize = 2_000;
const FILE_LIMIT: u64 = 8 * 1024 * 1024;
static OWNER: LazyLock<Regex> =
    LazyLock::new(|| Regex::new(r"(?m)^guid:[ \t]*([a-fA-F0-9]{32})[ \t]*\r?$").unwrap());
// Match Unity's inline object references. A bare guid field can be ordinary game data.
static REFERENCE: LazyLock<Regex> = LazyLock::new(|| {
    Regex::new(r"\{\s*fileID:\s*-?[0-9]+,\s*guid:\s*([a-fA-F0-9]{32})\s*[,}]").unwrap()
});

fn index(assets: &Path, notes: &mut BTreeSet<String>) -> BTreeMap<String, Vec<PathBuf>> {
    let mut metadata = Vec::new();
    walk(assets, notes, |file| {
        if file.extension().is_some_and(|ext| ext == "meta") {
            metadata.push(file);
        }
    });
    let mut owners = BTreeMap::<String, Vec<PathBuf>>::new();
    for meta in metadata {
        let asset = meta.with_extension("");
        if is_link(&asset) || !asset.is_file() {
            continue;
        }
        let text = read_text(&meta, 1024 * 1024, notes);
        if let Some(owner) = OWNER.captures(&text) {
            owners
                .entry(owner[1].to_ascii_lowercase())
                .or_default()
                .push(asset);
        }
    }
    owners
}

fn supports_yaml(path: &Path) -> bool {
    let ext = path
        .extension()
        .unwrap_or_default()
        .to_string_lossy()
        .to_ascii_lowercase();
    matches!(
        ext.as_str(),
        "unity"
            | "prefab"
            | "mat"
            | "asset"
            | "controller"
            | "overridecontroller"
            | "anim"
            | "playable"
            | "spriteatlas"
            | "rendertexture"
            | "physicmaterial"
            | "physicsmaterial2d"
            | "mask"
            | "lighting"
            | "guiskin"
    )
}

fn reserved(guid: &str) -> bool {
    matches!(
        guid,
        "00000000000000000000000000000000"
            | "0000000000000000e000000000000000"
            | "0000000000000000f000000000000000"
    )
}

// PackageCache folder suffixes can be hashes. Confirm the actual name and
// version from package.json, and only use uniquely matched installations.
fn resolve_packages(
    project: &Path,
    edges: &mut [Value],
    notes: &mut BTreeSet<String>,
) -> Result<(), String> {
    let wanted: BTreeSet<String> = edges
        .iter()
        .filter(|edge| edge["status"] == "unresolved")
        .filter_map(|edge| edge["guid"].as_str().map(str::to_owned))
        .collect();
    if wanted.is_empty() {
        return Ok(());
    }
    let snapshot = crate::context::snapshot(project, &[])?;
    let installed = crate::context::installed_packages(project, &snapshot, notes)?;
    let mut found = BTreeMap::<String, Vec<Value>>::new();
    for (id, folder) in installed {
        for (guid, paths) in index(&folder, notes) {
            if !wanted.contains(&guid) {
                continue;
            }
            for path in paths {
                let local = path.strip_prefix(&folder).expect("path inside package");
                let file = local.to_string_lossy().replace('\\', "/");
                found.entry(guid.clone()).or_default().push(json!({
                    "to": format!("Packages/{id}/{file}"),
                    "version": snapshot["packages"][&id]["resolved_version"],
                }));
            }
        }
    }
    for edge in edges
        .iter_mut()
        .filter(|edge| edge["status"] == "unresolved")
    {
        if let Some(matches) = edge["guid"].as_str().and_then(|id| found.get(id)) {
            if let [target] = matches.as_slice() {
                edge["status"] = json!("package");
                edge["to"] = target["to"].clone();
                edge["version"] = target["version"].clone();
            } else {
                edge["status"] = json!("ambiguous");
                edge["candidates"] =
                    json!(matches.iter().take(8).map(|v| &v["to"]).collect::<Vec<_>>());
                edge["candidate_count"] = json!(matches.len());
            }
        }
    }
    Ok(())
}

pub fn inspect(project: &Path, asset: &Path, depth: u8, packages: bool) -> Result<Value, String> {
    let assets = root(project)?;
    let start = local_file(&assets, asset)?;
    if !supports_yaml(&start) {
        return Err(
            "Select a Unity YAML asset such as a .unity, .prefab, .asset or .mat file.".into(),
        );
    }
    let mut notes = BTreeSet::new();
    let owners = index(&assets, &mut notes);
    let mut queue = VecDeque::from([(start.clone(), 0)]);
    let mut seen = BTreeSet::from([start.clone()]);
    let mut scanned = Vec::new();
    let mut edges = Vec::new();
    let mut skipped = Vec::new();
    'visit: while let Some((file, level)) = queue.pop_front() {
        let source = relative(&assets, &file);
        let text = read_text(&file, FILE_LIMIT, &mut notes);
        if !text.starts_with("%YAML") && !text.starts_with("--- !u!") {
            if level == 0 {
                return Err(
                    "Expected readable Unity YAML up to 8 MiB for the selected asset.".into(),
                );
            }
            skipped.push(source);
            continue;
        }
        scanned.push(source.clone());
        let mut used = BTreeSet::new();
        for found in REFERENCE.captures_iter(&text) {
            let guid = found[1].to_ascii_lowercase();
            if !used.insert(guid.clone()) {
                continue;
            }
            if edges.len() == EDGE_LIMIT {
                notes.insert(format!("Stopped after {EDGE_LIMIT} references."));
                break 'visit;
            }
            let mut edge = json!({"from": source, "guid": guid, "depth": level + 1});
            if reserved(&guid) {
                edge["status"] = json!("reserved");
            } else if let Some(matches) = owners.get(&guid) {
                if let [target] = matches.as_slice() {
                    edge["status"] = json!("resolved");
                    edge["to"] = json!(relative(&assets, target));
                    if level + 1 < depth && supports_yaml(target) && seen.insert(target.clone()) {
                        queue.push_back((target.clone(), level + 1));
                    }
                } else {
                    edge["status"] = json!("ambiguous");
                    edge["candidates"] = json!(matches
                        .iter()
                        .take(8)
                        .map(|p| relative(&assets, p))
                        .collect::<Vec<_>>());
                    edge["candidate_count"] = json!(matches.len());
                }
            } else {
                edge["status"] = json!("unresolved");
            }
            edges.push(edge);
        }
    }
    if packages {
        resolve_packages(project, &mut edges, &mut notes)?;
    }
    Ok(json!({
        "root": relative(&assets, &start), "scope": "Assets", "depth": depth, "package_lookup": packages,
        "scanned": scanned, "skipped": skipped, "edges": edges, "notes": notes
    }))
}
