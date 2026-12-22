//! Search the version-matched Unity Hub XML documentation one member at a time.

use crate::context;
use quick_xml::{escape::resolve_predefined_entity, events::Event, Reader};
use std::collections::{BTreeSet, BinaryHeap};
use std::env;
use std::fs::File;
use std::io::{BufRead, BufReader};
use std::path::{Path, PathBuf};

fn managed_directory(version: &str, supplied: Option<&Path>) -> Result<PathBuf, String> {
    if let Some(path) = supplied {
        let directory = path
            .canonicalize()
            .map_err(|_| "Cannot open the Managed directory.")?;
        if !directory.iter().any(|part| part == version) {
            return Err(format!(
                "Expected a Hub installation with {version} in the Managed path."
            ));
        }
        return Ok(directory);
    }

    let program_files = env::var_os("ProgramFiles").unwrap_or_else(|| "C:/Program Files".into());
    let mut roots = vec![
        PathBuf::from(program_files).join("Unity/Hub/Editor"),
        PathBuf::from("/Applications/Unity/Hub/Editor"),
    ];
    if let Some(home) = env::home_dir() {
        roots.push(home.join("Unity/Hub/Editor"));
    }
    for root in roots {
        for suffix in ["Editor/Data/Managed", "Unity.app/Contents/Managed"] {
            let directory = root.join(version).join(suffix);
            if directory.join("UnityEngine.xml").is_file() {
                return Ok(directory);
            }
        }
    }
    Err(format!(
        "Cannot locate {version}. Supply its Managed folder with --managed."
    ))
}

// Exact matches sort before partial matches. Retain only the requested number
// of rows even for a query matching thousands of members across both files.
type Row = (bool, String, String);

fn scan(
    source: impl BufRead,
    term: &str,
    limit: usize,
    best: &mut BinaryHeap<Row>,
) -> Result<usize, Box<dyn std::error::Error>> {
    let mut reader = Reader::from_reader(source);
    reader.config_mut().expand_empty_elements = true;
    let mut buffer = Vec::new();
    let mut current = None;
    let mut text = String::new();
    let exact_suffix = format!(".{term}");
    let mut count = 0;
    let mut depth = 0usize;
    let mut seen_root = false;
    loop {
        match reader.read_event_into(&mut buffer)? {
            Event::Start(tag) => {
                if depth == 0 && seen_root {
                    return Err("Multiple XML roots.".into());
                }
                seen_root = true;
                depth += 1;
                if tag.name().as_ref() == b"member" {
                    if let Some(name) = tag.try_get_attribute("name")? {
                        let signature = name.unescape_value()?;
                        let symbol = signature
                            .get(2..)
                            .unwrap_or_default()
                            .split('(')
                            .next()
                            .unwrap_or_default()
                            .to_lowercase();
                        if symbol.contains(term) {
                            let exact = symbol == term || symbol.ends_with(&exact_suffix);
                            current = Some((!exact, signature.into_owned()));
                            text.clear();
                        }
                    }
                }
            }
            Event::Text(content) if current.is_some() => text.push_str(&content.decode()?),
            Event::CData(content) if current.is_some() => text.push_str(&content.decode()?),
            Event::GeneralRef(entity) if current.is_some() => {
                if let Some(ch) = entity.resolve_char_ref()? {
                    text.push(ch);
                } else {
                    text.push_str(
                        resolve_predefined_entity(&entity.decode()?)
                            .ok_or("Unknown XML entity.")?,
                    );
                }
            }
            Event::End(tag) => {
                depth -= 1;
                if tag.name().as_ref() == b"member" {
                    if let Some((partial, signature)) = current.take() {
                        count += 1;
                        let summary = text.split_whitespace().collect::<Vec<_>>().join(" ");
                        best.push((partial, signature, summary.chars().take(700).collect()));
                        if best.len() > limit {
                            best.pop();
                        }
                    }
                }
            }
            Event::Eof if depth == 0 && seen_root => return Ok(count),
            Event::Eof => return Err("Empty or incomplete Unity XML documentation.".into()),
            _ => {}
        }
        buffer.clear();
    }
}

fn heading_underline(line: &str) -> bool {
    let mark = line.trim();
    !mark.is_empty() && (mark.bytes().all(|c| c == b'=') || mark.bytes().all(|c| c == b'-'))
}

fn package_rows(docs: &Path, term: &str, limit: usize) -> Result<(usize, BinaryHeap<Row>), String> {
    let mut notes = BTreeSet::new();
    let mut pages = Vec::new();
    crate::assets::walk(docs, &mut notes, |path| {
        if path
            .extension()
            .is_some_and(|s| s.eq_ignore_ascii_case("md"))
        {
            pages.push(path);
        }
    });
    let mut best = BinaryHeap::new();
    let mut count = 0;
    for page in pages {
        let text = crate::assets::read_text(&page, 8 * 1024 * 1024, &mut notes);
        let mut candidate = None;
        let mut lines = text.lines().enumerate().peekable();
        while let Some((number, line)) = lines.next() {
            let underlined = !line.trim().is_empty()
                && lines
                    .peek()
                    .is_some_and(|(_, next)| heading_underline(next));
            let heading = line.trim_start().starts_with('#') || underlined;
            if candidate.is_some() && !heading {
                continue;
            }
            let lower = line.to_lowercase();
            let Some(position) = lower.find(term) else {
                continue;
            };
            let start = lower[..position].chars().count().saturating_sub(110);
            let mut excerpt: String = line.chars().skip(start).take(360).collect();
            if heading {
                if underlined {
                    lines.next();
                }
                // Include the first explanation, stopping before another section.
                for _ in 0..10 {
                    let Some((_, following)) = lines.next() else {
                        break;
                    };
                    let following = following.trim();
                    if following.is_empty() {
                        continue;
                    }
                    if following.starts_with('#')
                        || excerpt.chars().count() >= 360
                        || lines
                            .peek()
                            .is_some_and(|(_, next)| heading_underline(next))
                    {
                        break;
                    }
                    excerpt.push(' ');
                    excerpt.extend(following.chars().take(360 - excerpt.chars().count()));
                }
            }
            let path = page.strip_prefix(docs).expect("manual page");
            let path = path.to_string_lossy().replace('\\', "/");
            candidate = Some((
                !heading,
                format!("{path}:{}", number + 1),
                excerpt.trim().to_owned(),
            ));
            if heading {
                break;
            }
        }
        if let Some(row) = candidate {
            best.push(row);
            count += 1;
            if best.len() > limit {
                best.pop();
            }
        }
    }
    if !notes.is_empty() {
        return Err(format!(
            "Incomplete manual scan. {}",
            notes.into_iter().collect::<Vec<_>>().join(" ")
        ));
    }
    Ok((count, best))
}

pub fn search(
    project: &Path,
    term: &str,
    managed: Option<&Path>,
    package: Option<&str>,
    limit: usize,
) -> Result<(String, bool), String> {
    let term = term.trim().to_lowercase();
    if term.is_empty() || limit == 0 {
        return Err("Provide a search term and a positive result limit.".into());
    }
    let selection: Vec<_> = package.into_iter().map(str::to_owned).collect();
    let snapshot = context::snapshot(project, &selection)?;
    let version = snapshot["editor_version"]
        .as_str()
        .ok_or("Missing Unity Editor version.")?;
    if let Some(id) = package {
        let mut notes = BTreeSet::new();
        let installed = context::installed_packages(project, &snapshot, &mut notes)?;
        let folder = installed.get(id).ok_or_else(|| {
            format!("Expected one version-matched registry or built-in package for {id}.")
        })?;
        let docs = folder.join("Documentation~");
        if !docs.is_dir() || crate::assets::is_link(&docs) {
            return Err(format!("Missing local Documentation~ folder for {id}."));
        }
        let resolved = snapshot["packages"][id]["resolved_version"]
            .as_str()
            .expect("matched version");
        let (count, best) = package_rows(&docs, &term, limit)?;
        let label = format!("{id} {resolved} Documentation~");
        return Ok(format_results(version, &label, count, best));
    }
    let directory = managed_directory(version, managed)?;
    let mut best = BinaryHeap::new();
    let mut count = 0;
    for name in ["UnityEngine.xml", "UnityEditor.xml"] {
        let file = File::open(directory.join(name))
            .map_err(|_| format!("Missing {name} in the selected Editor."))?;
        count += scan(BufReader::new(file), &term, limit, &mut best)
            .map_err(|err| format!("Cannot read {name}: {err}"))?;
    }
    Ok(format_results(
        version,
        "UnityEngine.xml and UnityEditor.xml",
        count,
        best,
    ))
}

fn format_results(
    version: &str,
    label: &str,
    count: usize,
    best: BinaryHeap<Row>,
) -> (String, bool) {
    let mut output = format!("Unity {version} | {label} | {count} matches\n");
    for (_, signature, summary) in best.into_sorted_vec() {
        output.push_str(&format!("{signature}\n  {summary}\n"));
    }
    (output, count != 0)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn overloads_rank_before_substrings_and_decode_nested_text() {
        let xml = br#"<members>
            <member name="M:A.MoveFast" />
            <member name="M:B.Go(A.Move)" />
            <member name="M:B.Move(Int32&amp;)"><summary>
                <para>Move <b>up</b> &amp; down&#33;</para>
                <para><![CDATA[x < 5]]></para>
            </summary></member>
            <member name="M:B.Move()"/>
        </members>"#;
        let mut best = BinaryHeap::new();
        assert_eq!(scan(xml.as_slice(), "move", 2, &mut best).unwrap(), 3);
        assert_eq!(
            best.into_sorted_vec(),
            vec![
                (false, "M:B.Move()".into(), String::new()),
                (
                    false,
                    "M:B.Move(Int32&)".into(),
                    "Move up & down! x < 5".into()
                ),
            ]
        );
    }
}
