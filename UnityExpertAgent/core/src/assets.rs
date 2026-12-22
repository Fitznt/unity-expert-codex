//! Deterministic asset enumeration and bounded reads shared by both asset queries.
use regex::Regex;
use std::collections::{BTreeMap, BTreeSet};
use std::fs::{self, File, Metadata};
use std::io::Read;
use std::path::{Component, Path, PathBuf};
use std::sync::LazyLock;

const MAX_FILES: usize = 50_000;
const EXTENSIONS: [&str; 6] = [".unity", ".uxml", ".uss", ".tss", ".inputactions", ".mat"];

pub(crate) static GUID: LazyLock<Regex> =
    LazyLock::new(|| Regex::new(r"(?i)\bguid:\s*([0-9a-f]{32})\b").unwrap());

#[cfg(windows)]
fn linked(path: &Path, metadata: &Metadata) -> bool {
    use std::os::windows::fs::MetadataExt;
    // Both junctions and cloud placeholders can be reparse points. Allow a
    // placeholder only when it resolves to the same file in its own directory.
    if metadata.is_symlink() || metadata.file_attributes() & 0x400 == 0 {
        return metadata.is_symlink();
    }
    let Some((parent, name)) = path.parent().zip(path.file_name()) else {
        return true;
    };
    match (parent.canonicalize(), path.canonicalize()) {
        (Ok(dir), Ok(target)) => dir.join(name) != target,
        _ => true,
    }
}

#[cfg(not(windows))]
fn linked(_path: &Path, metadata: &Metadata) -> bool {
    metadata.is_symlink()
}

pub fn is_link(path: &Path) -> bool {
    fs::symlink_metadata(path).is_ok_and(|meta| linked(path, &meta))
}

pub fn root(project: &Path) -> Result<PathBuf, String> {
    let invalid = "Expected a Unity project with a local Assets directory.";
    let assets = project.canonicalize().map_err(|_| invalid)?.join("Assets");
    if is_link(&assets) || !assets.is_dir() {
        return Err(invalid.into());
    }
    assets.canonicalize().map_err(|_| invalid.into())
}

pub fn local_file(assets: &Path, selected: &Path) -> Result<PathBuf, String> {
    let selected = selected.strip_prefix(".").unwrap_or(selected);
    let selected = selected.strip_prefix("Assets").unwrap_or(selected);
    let mut path = assets.to_owned();
    for component in selected.components() {
        let Component::Normal(segment) = component else {
            return Err("Supply a project-relative path under Assets.".into());
        };
        if cfg!(windows) && segment.to_string_lossy().contains(':') {
            return Err("Invalid asset path.".into());
        }
        path.push(segment);
        if is_link(&path) {
            return Err("Linked asset paths are unsupported.".into());
        }
    }
    if !path.is_file() || !path.canonicalize().is_ok_and(|p| p.starts_with(assets)) {
        return Err("Missing asset under Assets.".into());
    }
    Ok(path)
}

pub fn relative(assets: &Path, path: &Path) -> String {
    let local = path.strip_prefix(assets).expect("path under Assets");
    format!("Assets/{}", local.to_string_lossy().replace('\\', "/"))
}

// Match os.walk with sorted filenames first, then sorted subdirectories.
pub fn walk(assets: &Path, notes: &mut BTreeSet<String>, mut visit: impl FnMut(PathBuf)) {
    let mut stack = vec![assets.to_owned()];
    let mut count = 0;
    while let Some(dir) = stack.pop() {
        let Ok(entries) = fs::read_dir(dir) else {
            notes.insert("Unreadable asset directory.".into());
            continue;
        };
        let mut files = Vec::new();
        let mut dirs = Vec::new();
        for entry in entries {
            let Ok((path, kind)) = entry.and_then(|e| Ok((e.path(), e.file_type()?))) else {
                notes.insert("Unreadable asset directory.".into());
                continue;
            };
            if kind.is_dir() && !is_link(&path) {
                dirs.push(path);
            } else if kind.is_file() {
                files.push(path);
            }
        }
        files.sort_unstable();
        for file in files {
            if count == MAX_FILES {
                notes.insert(format!("Inventory stopped after {MAX_FILES} files."));
                return;
            }
            count += 1;
            visit(file);
        }
        dirs.sort_unstable();
        stack.extend(dirs.into_iter().rev());
    }
}

pub fn inventory(assets: &Path, notes: &mut BTreeSet<String>) -> BTreeMap<String, Vec<PathBuf>> {
    let mut files: BTreeMap<_, _> = EXTENSIONS.map(|name| (name.to_owned(), Vec::new())).into();
    walk(assets, notes, |file| {
        if let Some(ext) = file.extension().and_then(|s| s.to_str()) {
            if let Some(group) = files.get_mut(&format!(".{}", ext.to_ascii_lowercase())) {
                group.push(file);
            }
        }
    });
    files
}

pub(crate) fn read_text(path: &Path, limit: u64, notes: &mut BTreeSet<String>) -> String {
    const UNREADABLE: &str = "Skipped unreadable, missing or non-UTF-8 files.";
    let read = || {
        let metadata = fs::symlink_metadata(path).map_err(|_| UNREADABLE)?;
        if linked(path, &metadata) || metadata.len() > limit {
            return Err("Skipped oversized or linked files.");
        }
        if !metadata.is_file() {
            return Err(UNREADABLE);
        }
        let mut bytes = Vec::with_capacity(metadata.len() as usize);
        File::open(path)
            .and_then(|file| file.take(limit + 1).read_to_end(&mut bytes))
            .map_err(|_| UNREADABLE)?;
        if bytes.len() as u64 > limit || bytes.contains(&0) {
            return Err("Skipped oversized or binary files.");
        }
        if bytes.starts_with(b"\xef\xbb\xbf") {
            bytes.drain(..3);
        }
        String::from_utf8(bytes).map_err(|_| UNREADABLE)
    };
    read().unwrap_or_else(|note| {
        notes.insert(note.into());
        String::new()
    })
}
