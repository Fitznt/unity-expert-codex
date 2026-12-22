//! Read the same bounded samples of authored Unity assets as design_profile.py.

use crate::assets::{inventory, local_file, read_text, root, GUID};
use regex::Regex;
use serde_json::{json, Value};
use std::collections::{BTreeMap, BTreeSet, HashSet};
use std::path::{Path, PathBuf};
use std::sync::LazyLock;

const SAMPLE: usize = 8;
const MAX_MATERIALS: usize = 2048;
const KIB: u64 = 1024;
const MIB: u64 = KIB * KIB;

static COLOR: LazyLock<Regex> = LazyLock::new(|| {
    Regex::new(concat!(
        r"(?m)^\s*-\s+([\pL\pN_.]+):\s*\{r:\s*([\d.eE+-]+),\s*g:\s*([\d.eE+-]+),",
        r"\s*b:\s*([\d.eE+-]+),\s*a:\s*([\d.eE+-]+)\s*\}"
    ))
    .unwrap()
});
static DEVICE: LazyLock<Regex> =
    LazyLock::new(|| Regex::new(r"^<([\pL\pN_-]+)>/[\pL\pN_/{}.*-]+$").unwrap());
static NAME: LazyLock<Regex> = LazyLock::new(|| Regex::new(r"^[\pL\pN_ .()-]+$").unwrap());

fn scene_path(assets: &Path, selected: &Path) -> Result<PathBuf, String> {
    if !selected
        .extension()
        .is_some_and(|ext| ext.eq_ignore_ascii_case("unity"))
    {
        return Err("Use a relative scene path such as Assets/Scenes/Main.unity.".into());
    }
    local_file(assets, selected)
}

fn valid_name(name: &str) -> bool {
    name.chars().count() <= 80 && NAME.is_match(name)
}

fn input_summary(text: &str) -> Option<Value> {
    let data: Value = serde_json::from_str(text).ok()?;
    let mut devices = BTreeSet::new();
    let mut samples = BTreeMap::new();
    let mut alternatives: BTreeMap<String, Vec<String>> = BTreeMap::new();
    let mut parts = Vec::new();
    let mut maps = Vec::new();
    for entry in data.get("maps")?.as_array()? {
        let Some(name) = entry.get("name")?.as_str().filter(|s| valid_name(s)) else {
            continue;
        };
        if maps.len() < SAMPLE {
            maps.push(name);
        }
        for binding in entry.get("bindings")?.as_array()? {
            let control = binding.get("path")?.as_str()?;
            if let Some(device) = DEVICE.captures(control) {
                devices.insert(device[1].to_owned());
                let Some(action) = binding.get("action")?.as_str().filter(|s| valid_name(s)) else {
                    continue;
                };
                let key = format!("{name}/{action}");
                let control: String = control.chars().take(100).collect();
                if binding["isPartOfComposite"] == true {
                    if parts.len() < SAMPLE {
                        let part = binding["name"].as_str().filter(|s| valid_name(s));
                        parts.push(json!({"action": key, "part": part, "path": control}));
                    }
                    continue;
                }
                if let Some(first) = samples.get(&key) {
                    if first != &control {
                        let others = alternatives.entry(key).or_default();
                        if others.len() < SAMPLE && !others.contains(&control) {
                            others.push(control);
                        }
                    }
                } else if samples.len() < SAMPLE {
                    samples.insert(key, control);
                }
            }
        }
    }
    let layouts: Vec<_> = devices.into_iter().take(16).collect();
    Some(json!({
        "maps": maps, "device_layouts": layouts, "binding_sample": samples,
        "binding_alternatives": alternatives, "composite_part_sample": parts
    }))
}

fn material_colors(text: &str) -> BTreeMap<&str, [f64; 4]> {
    let mut colors = BTreeMap::new();
    for found in COLOR.captures_iter(text) {
        let property = found.get(1).unwrap().as_str();
        let key = property.to_ascii_lowercase();
        if !key.contains("color") && !key.contains("tint") && !key.contains("emission") {
            continue;
        }
        let rgba = [2usize, 3, 4, 5].map(|i| found[i].parse::<f64>().unwrap_or(f64::NAN));
        if rgba.iter().all(|v| v.is_finite()) {
            colors.insert(property, rgba);
        }
        if colors.len() == 5 {
            break;
        }
    }
    colors
}

pub fn profile(project: &Path, selected: Option<&Path>) -> Result<Value, String> {
    let assets = root(project)?;
    let mut notes = BTreeSet::new();
    let files = inventory(&assets, &mut notes);
    let relative = |path: &Path| crate::assets::relative(&assets, path);

    let selected_scene = selected.map(|path| scene_path(&assets, path)).transpose()?;
    let scenes = selected_scene
        .as_ref()
        .map(std::slice::from_ref)
        .unwrap_or(&files[".unity"]);
    let mut scene_details = Vec::new();
    let mut referenced = HashSet::new();
    for scene in scenes.iter().take(SAMPLE) {
        let text = read_text(scene, 8 * MIB, &mut notes);
        let mut row = json!({"asset": relative(scene)});
        if text
            .lines()
            .any(|line| line.starts_with("%YAML") || line.starts_with("--- !u!"))
        {
            if selected.is_some() {
                referenced.extend(GUID.captures_iter(&text).map(|m| m[1].to_ascii_lowercase()));
            }
            let mut components = BTreeMap::new();
            for kind in ["Camera", "Light", "Canvas", "RectTransform"] {
                components.insert(kind, text.matches(&format!("\n{kind}:")).count());
            }
            row["serialized_components"] = json!(components);
        } else {
            row["status"] = json!("unavailable_as_unity_text");
        }
        scene_details.push(row);
    }

    let mut materials = Vec::new();
    let candidates: &[PathBuf] = if selected.is_some() && referenced.is_empty() {
        &[]
    } else {
        &files[".mat"]
    };
    if candidates.len() > MAX_MATERIALS {
        notes.insert(format!(
            "Material search limited to {MAX_MATERIALS} assets."
        ));
    }
    for path in candidates.iter().take(MAX_MATERIALS) {
        if selected.is_some() {
            let mut meta = path.as_os_str().to_owned();
            meta.push(".meta");
            let text = read_text(Path::new(&meta), 64 * KIB, &mut notes);
            let Some(guid) = GUID.captures(&text) else {
                continue;
            };
            if !referenced.contains(&guid[1].to_ascii_lowercase()) {
                continue;
            }
        }
        let text = read_text(path, 512 * KIB, &mut notes);
        let colors = material_colors(&text);
        if !colors.is_empty() {
            materials.push(json!({"asset": relative(path), "serialized_rgba": colors}));
        }
        if materials.len() == SAMPLE {
            break;
        }
    }

    let scope = if selected.is_some() {
        "direct_scene_asset_guids"
    } else {
        "project_assets"
    };
    let counts: BTreeMap<_, _> = files
        .iter()
        .map(|(suffix, paths)| (suffix, paths.len()))
        .collect();
    let ui: Vec<_> = [".uxml", ".uss", ".tss"]
        .iter()
        .flat_map(|suffix| &files[*suffix])
        .take(SAMPLE)
        .map(|path| relative(path))
        .collect();
    let mut inputs = Vec::new();
    for path in files[".inputactions"].iter().take(SAMPLE) {
        let text = read_text(path, 2 * MIB, &mut notes);
        let declared = input_summary(&text);
        if declared.is_none() {
            notes.insert("One or more Input Actions assets could not be parsed.".into());
        }
        inputs.push(json!({"asset": relative(path), "declared": declared}));
    }
    Ok(json!({
        "scene_sample": scene_details,
        "material_scope": scope,
        "material_sample": materials,
        "project_inventory": {"counts": counts, "ui_asset_sample": ui, "input_assets": inputs},
        "notes": notes,
    }))
}
