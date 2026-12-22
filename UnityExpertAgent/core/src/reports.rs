//! Read snapshots exported by the optional Unity Editor package.
use crate::assets::{is_link, read_text};
use crate::context;
use serde_json::{json, Value};
use std::collections::BTreeSet;
use std::path::Path;

fn load(project: &Path, file: &str) -> Result<Value, String> {
    let library = project.join("Library");
    let dir = library.join("UnityExpert");
    let path = dir.join(file);
    if is_link(&library) || is_link(&dir) || is_link(&path) || !path.is_file() {
        return Err(format!("Expected Library/UnityExpert/{file}. Export a snapshot in Tools > Unity Expert > Inspector."));
    }
    let text = read_text(&path, 4 * 1024 * 1024, &mut BTreeSet::new());
    let mut report: Value = serde_json::from_str(&text)
        .map_err(|_| "Unreadable snapshot. Expected UTF-8 JSON up to 4 MiB.")?;
    if report["schema_version"] != 1
        || !report["scene"].is_string()
        || !report["captured_utc"]
            .as_str()
            .is_some_and(|s| !s.is_empty())
    {
        return Err("Missing snapshot metadata or unknown schema version.".into());
    }
    let actual = context::snapshot(project, &[])?;
    if report["editor_version"] != actual["editor_version"] {
        return Err(
            "Snapshot belongs to another Editor patch. Export again in this project.".into(),
        );
    }
    report["source"] = json!(format!("Library/UnityExpert/{file}"));
    Ok(report)
}

pub fn editor(project: &Path) -> Result<Value, String> {
    let report = load(project, "editor.json")?;
    if !report["scenes"].is_array()
        || !report["play_mode"].is_boolean()
        || ["objects", "components", "active_objects", "missing_scripts"]
            .iter()
            .any(|k| !report[k].is_u64())
    {
        return Err("Malformed Editor snapshot.".into());
    }
    Ok(report)
}

fn percentile(sorted: &[f64], percent: usize) -> f64 {
    sorted[(sorted.len() * percent).div_ceil(100) - 1]
}

fn analyze(report: &Value, fps: u32) -> Result<Value, String> {
    if !(1..=1000).contains(&fps) {
        return Err("Target fps must be between 1 and 1000.".into());
    }
    let budget = 1000.0 / f64::from(fps);
    let samples = report["frame_ms"]
        .as_array()
        .filter(|a| (1..=1800).contains(&a.len()))
        .ok_or("Expected 1 to 1800 frame intervals.")?;
    let mut times = Vec::with_capacity(samples.len());
    let mut worst = 0;
    for (index, sample) in samples.iter().enumerate() {
        let ms = sample
            .as_f64()
            .filter(|v| v.is_finite() && *v > 0.0)
            .ok_or("Invalid frame interval in snapshot.")?;
        times.push(ms);
        if ms > times[worst] {
            worst = index;
        }
    }
    let count = times.len();
    let mean = times.iter().sum::<f64>() / count as f64;
    if !mean.is_finite() || !(1000.0 / mean).is_finite() {
        return Err("Frame values out of range.".into());
    }
    let over = times.iter().filter(|&&ms| ms > budget).count();
    times.sort_unstable_by(f64::total_cmp);
    let gc = match report["gc_available"].as_bool() {
        Some(true) => {
            let bytes = report["gc_alloc_bytes"]
                .as_array()
                .filter(|a| a.len() == count)
                .ok_or("Allocation and interval counts differ.")?;
            let mut total = 0u64;
            let mut max = 0;
            let mut nonzero = 0;
            for sample in bytes {
                let value = sample.as_u64().ok_or("Invalid allocation sample.")?;
                total = total
                    .checked_add(value)
                    .ok_or("Allocation total out of range.")?;
                max = max.max(value);
                nonzero += usize::from(value > 0);
            }
            json!({"total_bytes":total,"peak_bytes":max,"samples_with_allocations":nonzero})
        }
        Some(false) => Value::Null,
        None => return Err("Missing gc_available flag.".into()),
    };
    Ok(json!({
        "source":report["source"], "captured_utc":report["captured_utc"],
        "editor_version":report["editor_version"], "scene":report["scene"],
        "stop_reason":report["stop_reason"], "scope":"Editor Play Mode, unscaled frame intervals including waits",
        "sample_count":count, "target_fps":fps, "budget_ms":budget, "over_budget":over,
        "over_budget_percent":100.0 * over as f64 / count as f64, "effective_fps":1000.0 / mean,
        "frame_ms":{"mean":mean,"p50":percentile(&times,50),"p95":percentile(&times,95),
            "p99":percentile(&times,99),"max":times[count - 1]},
        "worst_sample_1based":worst + 1, "gc_alloc":gc
    }))
}

pub fn performance(project: &Path, fps: u32) -> Result<Value, String> {
    analyze(&load(project, "frames.json")?, fps)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn percentile_thresholds_and_missing_allocations() {
        let data = json!({"frame_ms":[10,30,20,20],"gc_available":false});
        let stats = analyze(&data, 50).unwrap();
        assert_eq!(stats["over_budget"], 1);
        assert_eq!(stats["frame_ms"]["p95"], 30.0);
        assert_eq!(stats["effective_fps"], 50.0);
        assert_eq!(stats["worst_sample_1based"], 2);
        assert!(stats["gc_alloc"].is_null());
    }

    #[test]
    fn reject_invalid_frames_and_misaligned_counters() {
        for frames in [json!([]), json!([0]), json!([-1]), json!(["16"])] {
            assert!(analyze(&json!({"frame_ms":frames, "gc_available":false}), 60).is_err());
        }
        let mut data = json!({"frame_ms":[12,18],"gc_available":true,"gc_alloc_bytes":[128]});
        assert!(analyze(&data, 60).is_err());
        data["gc_alloc_bytes"] = json!([128, 256]);
        assert_eq!(analyze(&data, 60).unwrap()["gc_alloc"]["total_bytes"], 384);
    }
}
