//! Search the references embedded in this build. Long-lived MCP sessions reuse the indexes.

use serde_json::{json, Value};
use std::cmp::Reverse;
use std::collections::{BTreeMap, BTreeSet};
use std::fs::File;
use std::io::Read;
use std::path::Path;
use std::sync::LazyLock;

macro_rules! reference {
    ($file:literal) => {
        include_str!(concat!("../../skills/unity-expert/references/", $file))
    };
}

struct Topic {
    id: u16,
    label: String,
    body: String,
    data: Value,
}

// The curriculum and the lab record have different columns. Both use a
// numeric first cell for topic IDs, unlike their Markdown table headers.
fn rows(text: &str) -> impl Iterator<Item = Vec<&str>> {
    text.lines().filter_map(|line| {
        let line = line.strip_prefix('|')?.trim_start();
        if !line.as_bytes().first()?.is_ascii_digit() {
            return None;
        }
        Some(
            line.trim_end_matches('|')
                .split('|')
                .map(str::trim)
                .collect(),
        )
    })
}

fn fold(text: &str) -> String {
    text.to_lowercase().replace('ß', "ss")
}

static TOPICS: LazyLock<Vec<Topic>> = LazyLock::new(|| {
    let titles: BTreeMap<u16, _> = reference!("CURRICULUM.md")
        .lines()
        .filter_map(|line| {
            let (id, name) = line.split_once(". ")?;
            Some((id.parse().ok()?, name))
        })
        .collect();
    let mut labs = BTreeMap::<u16, Vec<Value>>::new();
    for row in rows(reference!("observations.md")) {
        for id in row[0].split(',') {
            let id = id.trim().parse().expect("lab topic ID");
            labs.entry(id)
                .or_default()
                .push(json!({"probe": row[1], "observation": row[2]}));
        }
    }

    let mut topics = Vec::new();
    for table in [
        reference!("checks-001-160.md"),
        reference!("checks-161-320.md"),
        reference!("checks-321-500.md"),
    ] {
        for row in rows(table) {
            let id: u16 = row[0].parse().expect("check topic ID");
            let title = row[1];
            let title_de = titles[&id];
            let label = if title == title_de {
                fold(title)
            } else {
                fold(&format!("{title} / {title_de}"))
            };
            let body = fold(&format!("{label} {} {}", row[2], row[3]));
            topics.push(Topic {
                id,
                label,
                body,
                data: json!({
                    "id": id, "title": title, "title_de": title_de,
                    "decision": row[2], "test": row[3],
                    "labs": labs.remove(&id).unwrap_or_default(),
                }),
            });
        }
    }
    topics
});

pub fn topics(query: &str, limit: usize) -> Result<Value, String> {
    let query = fold(query.trim());
    if query.is_empty() || limit == 0 {
        return Err("Supply a topic ID or search words and a positive result limit.".into());
    }
    let numeric = query.bytes().all(|byte| byte.is_ascii_digit());
    let id = query.parse::<u16>().ok();
    let mut hits = Vec::new();
    for topic in TOPICS.iter() {
        let matched = if numeric {
            Some(topic.id) == id
        } else {
            query
                .split_whitespace()
                .all(|word| topic.body.contains(word))
        };
        if matched {
            hits.push(topic);
        }
    }
    hits.sort_unstable_by_key(|topic| {
        (
            !topic.label.contains(&query),
            !topic.body.contains(&query),
            topic.id,
        )
    });
    if hits.is_empty() {
        return Ok(
            json!({"matches": [], "note": "No matching local check. Try fewer words or an API lookup."}),
        );
    }
    let matches: Vec<_> = hits
        .into_iter()
        .take(limit)
        .map(|topic| &topic.data)
        .collect();
    Ok(json!({"matches": matches}))
}

// Accept both German orthography and ASCII input, including decomposed umlauts.
fn normalize(text: &str) -> String {
    let folded = fold(text)
        .replace("a\u{308}", "ae")
        .replace("o\u{308}", "oe")
        .replace("u\u{308}", "ue")
        .replace('ä', "ae")
        .replace('ö', "oe")
        .replace('ü', "ue");
    folded
        .split(|c: char| !c.is_alphanumeric())
        .filter(|s| !s.is_empty())
        .collect::<Vec<_>>()
        .join(" ")
}

struct Card {
    title: String,
    tags: Vec<(String, String)>,
    data: Value,
}

static CATALOG: LazyLock<Vec<Card>> = LazyLock::new(|| {
    let mut cards = Vec::new();
    for source in [
        reference!("games/interface.json"),
        reference!("games/systems.json"),
        reference!("games/worlds.json"),
    ] {
        for data in serde_json::from_str::<Vec<Value>>(source).expect("embedded game records") {
            let title = normalize(data["game"].as_str().expect("game title"));
            let tags = data["tags"]
                .as_array()
                .expect("game tags")
                .iter()
                .map(|value| {
                    let tag = value.as_str().expect("game tag");
                    (normalize(tag), tag.to_owned())
                })
                .collect();
            cards.push(Card { title, tags, data });
        }
    }
    cards
});

pub fn project_profile(project: &Path) -> Result<Option<std::path::PathBuf>, String> {
    crate::assets::root(project)?;
    let dir = project.join("Design");
    let file = dir.join("game-profile.json");
    if crate::assets::is_link(&dir) || crate::assets::is_link(&file) {
        return Err("Expected a local design brief.".into());
    }
    Ok(file.is_file().then_some(file))
}

fn read_profile(path: &Path) -> Result<Value, String> {
    // Limit both the allocation and decoded character count for multibyte UTF-8.
    const MAX_CHARS: usize = 65_536;
    let mut raw = String::new();
    File::open(path)
        .and_then(|file| {
            file.take((4 * MAX_CHARS + 4) as u64)
                .read_to_string(&mut raw)
        })
        .map_err(|_| "Cannot read design profile as UTF-8.")?;
    let text = raw.trim_start_matches('\u{feff}');
    if text.chars().count() > MAX_CHARS {
        return Err("Keep the design profile under 64K characters.".into());
    }
    let profile: Value = serde_json::from_str(text).map_err(|_| "Invalid design profile JSON.")?;
    if !profile.is_object() {
        return Err("Expected a design profile object.".into());
    }
    Ok(profile)
}

fn preferences(profile: &Value, key: &str) -> Result<BTreeSet<String>, String> {
    let Some(items) = profile.get(key) else {
        return Ok(BTreeSet::new());
    };
    let invalid = || format!("{key} must be an array of nonempty strings.");
    items
        .as_array()
        .ok_or_else(invalid)?
        .iter()
        .map(|v| {
            v.as_str()
                .map(normalize)
                .filter(|s| !s.is_empty())
                .ok_or_else(invalid)
        })
        .collect()
}

pub fn games(
    query: &str,
    game: Option<&str>,
    profile: Option<&Path>,
    limit: usize,
) -> Result<Value, String> {
    if limit == 0 || (game.is_some() && !query.trim().is_empty()) {
        return Err("Use either keywords or an exact game title and a positive limit.".into());
    }
    let profile = profile
        .map(read_profile)
        .transpose()?
        .unwrap_or(Value::Null);
    search(query, game, profile, limit)
}

fn search(query: &str, game: Option<&str>, profile: Value, limit: usize) -> Result<Value, String> {
    let preferred = preferences(&profile, "prefer_tags")?;
    let excluded = preferences(&profile, "exclude_games")?;
    if game.is_none() && query.trim().is_empty() {
        let mut titles = json!({});
        for card in CATALOG.iter() {
            titles[card.data["game"].as_str().expect("game title")] = card.data["tags"].clone();
        }
        return Ok(titles);
    }

    let terms = normalize(game.unwrap_or(query));
    if terms.is_empty() {
        return Err("Supply a title or at least one search term.".into());
    }
    let phrase = format!(" {terms} ");
    let mut ranked = Vec::new();
    for card in CATALOG.iter() {
        let exact = card.title == terms;
        if excluded.contains(&card.title) || (game.is_some() && !exact) {
            continue;
        }
        let mut covered = BTreeSet::new();
        let mut matched = Vec::new();
        let mut fit = BTreeMap::new();
        for (tag, original) in &card.tags {
            if game.is_none() && phrase.contains(&format!(" {tag} ")) {
                matched.push(original);
                covered.extend(tag.split_whitespace());
            }
            if preferred.contains(tag) {
                fit.insert(tag, original);
            }
        }
        if exact || !matched.is_empty() {
            let rank = (
                !exact,
                Reverse(covered.len()),
                Reverse(fit.len()),
                &card.title,
            );
            let mut entry = card.data.clone();
            entry["matched_tags"] = json!(matched);
            entry["preferred_tags"] = json!(fit.into_values().collect::<Vec<_>>());
            ranked.push((rank, entry));
        }
    }
    ranked.sort_unstable_by_key(|row| row.0);
    let matches: Vec<_> = ranked
        .into_iter()
        .take(limit)
        .map(|(_, entry)| entry)
        .collect();
    let mut output = json!({"profile": profile, "matches": matches});
    if matches.is_empty() {
        output["note"] = json!(
            "No local match after exclusions. Check title and scope, then research if allowed."
        );
    }
    Ok(output)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn embedded_topics_keep_both_titles_and_observations() {
        assert_eq!(TOPICS.len(), 500);
        for (index, topic) in TOPICS.iter().enumerate() {
            assert_eq!(topic.id as usize, index + 1);
            assert!(topic.data["title_de"]
                .as_str()
                .is_some_and(|s| !s.is_empty()));
        }
        let topic = &topics("348", 1).unwrap()["matches"][0];
        assert_eq!(topic["title"], "Enableable state");
        assert!(topic["labs"]
            .as_array()
            .unwrap()
            .iter()
            .any(|lab| lab["probe"] == "FILTERS"));
        assert_eq!(
            topics("Kräfte und Drehmomente", 1).unwrap()["matches"][0]["id"],
            126
        );
        assert_eq!(topics("99999", 1).unwrap()["matches"], json!([]));
    }

    #[test]
    fn game_rank_requires_matching_terms_and_respects_the_brief() {
        assert_eq!(
            games("", None, None, 1).unwrap().as_object().unwrap().len(),
            27
        );
        let brief = json!({"prefer_tags":["kapazität"], "exclude_games":["Persona-5"]});
        let results = search("inventar", None, brief, 10).unwrap();
        assert_eq!(results["matches"][0]["game"], "Resident Evil Requiem");
        assert!(results["matches"]
            .as_array()
            .unwrap()
            .iter()
            .all(|row| row["game"] != "Persona 5"));
        assert_eq!(
            games("menue farben", None, None, 1).unwrap(),
            games("Menu\u{308} Farben", None, None, 1).unwrap()
        );
        assert_eq!(
            games("", Some("Persona 6"), None, 1).unwrap()["matches"],
            json!([])
        );
        assert!(search("ui", None, json!({"prefer_tags":"inventory"}), 3).is_err());
    }
}
