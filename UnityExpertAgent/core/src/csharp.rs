//! Read-only lexical review of Unity callbacks. Findings are measurement leads.
use crate::assets::{local_file, read_text, relative, root, walk};
use serde_json::{json, Value};
use std::collections::BTreeSet;
use std::path::Path;

const MAX_SCRIPTS: usize = 4096;
const MAX_BYTES: u64 = 1024 * 1024;
const CALLBACKS: &[&str] = &["Update", "LateUpdate", "FixedUpdate", "OnGUI", "OnUpdate"];

#[derive(Clone, Copy)]
struct Token<'a> {
    text: &'a str,
    line: usize,
}

// Return the length of one literal or comment. Treat interpolation as opaque
// so examples of calls in log messages never become evidence of actual calls.
fn non_code(text: &str) -> Option<usize> {
    if text.starts_with("//") {
        return Some(text.find('\n').unwrap_or(text.len()));
    }
    if let Some(body) = text.strip_prefix("/*") {
        return Some(body.find("*/").map_or(text.len(), |i| i + 4));
    }
    let bytes = text.as_bytes();
    let prefix = text.trim_start_matches(['$', '@']);
    if prefix.len() != text.len() && !prefix.starts_with('"') {
        return Some(text.len() - prefix.len());
    }
    let quote = *prefix.as_bytes().first()?;
    if !matches!(quote, b'"' | b'\'') {
        return None;
    }
    let start = text.len() - prefix.len();
    let verbatim = text[..start].contains('@');
    let interpolated = text[..start].contains('$');
    if !verbatim && prefix.starts_with("\"\"\"") {
        let quotes = prefix.bytes().take_while(|&b| b == b'"').count();
        return Some(
            prefix[quotes..]
                .find(&prefix[..quotes])
                .map_or(text.len(), |i| start + quotes + i + quotes),
        );
    }
    let mut i = start + 1;
    let mut braces = 0usize;
    while i < bytes.len() {
        let c = bytes[i];
        if braces > 0 {
            if matches!(c, b'"' | b'\'' | b'/') {
                if let Some(size) = non_code(&text[i..]) {
                    i += size;
                    continue;
                }
            }
            match c {
                b'{' => braces += 1,
                b'}' => braces -= 1,
                _ => {}
            }
        } else if c == quote {
            if !verbatim || bytes.get(i + 1) != Some(&quote) {
                return Some(i + 1);
            }
            i += 1;
        } else if c == b'\\' && !verbatim {
            i += 1;
        } else if c == b'{' && interpolated {
            if bytes.get(i + 1) == Some(&b'{') {
                i += 1;
            } else {
                braces = 1;
            }
        }
        i += 1;
    }
    Some(text.len())
}

fn tokens(mut source: &str) -> Vec<Token<'_>> {
    let mut result = Vec::new();
    let mut line = 1;
    let mut conditions = Vec::new();
    let mut excluded = false;
    while !source.is_empty() {
        let first = source.as_bytes()[0];
        let mut emit = !excluded;
        let size = if first.is_ascii_whitespace() {
            emit = false;
            1
        } else if first == b'#' {
            emit = false;
            let end = source.find('\n').unwrap_or(source.len());
            let directive = source[1..end].split("//").next().unwrap().trim();
            if let Some(condition) = directive.strip_prefix("if ") {
                let player = match condition.trim() {
                    "UNITY_EDITOR" | "false" => Some(false),
                    "!UNITY_EDITOR" | "true" => Some(true),
                    _ => None,
                };
                conditions.push((excluded, player));
                excluded |= player == Some(false);
            } else if directive == "else" || directive.starts_with("elif ") {
                if let Some(&(parent, player)) = conditions.last() {
                    excluded = parent || player == Some(true);
                }
            } else if directive == "endif" {
                excluded = conditions.pop().is_some_and(|(parent, _)| parent);
            }
            end
        } else if let Some(size) = non_code(source) {
            emit = false;
            size
        } else if source.starts_with("=>") {
            2
        } else if first.is_ascii_alphanumeric() || first == b'_' || !first.is_ascii() {
            source
                .bytes()
                .take_while(|b| b.is_ascii_alphanumeric() || *b == b'_' || !b.is_ascii())
                .count()
        } else {
            1
        };
        let (part, rest) = source.split_at(size);
        if emit {
            result.push(Token { text: part, line });
        }
        line += part.bytes().filter(|&b| b == b'\n').count();
        source = rest;
    }
    result
}

fn word<'a>(tokens: &[Token<'a>], index: usize) -> &'a str {
    tokens.get(index).map_or("", |token| token.text)
}

fn after_generic(tokens: &[Token<'_>], start: usize) -> usize {
    if word(tokens, start) != "<" {
        return start;
    }
    let mut depth = 1;
    for (i, token) in tokens.iter().enumerate().skip(start + 1).take(64) {
        match token.text {
            "<" => depth += 1,
            ">" => {
                depth -= 1;
                if depth == 0 {
                    return i + 1;
                }
            }
            "(" | ";" | "{" => break,
            _ => {}
        }
    }
    start
}

struct Cue {
    rule: &'static str,
    confidence: &'static str,
    check: &'static str,
}

fn classify(tokens: &[Token<'_>], i: usize, linq: bool) -> Option<Cue> {
    let name = word(tokens, i);
    let previous = word(tokens, i.wrapping_sub(1));
    let owner = if previous == "." {
        word(tokens, i.wrapping_sub(2))
    } else {
        ""
    };
    if name == "new" {
        let mut ty = i + 1;
        while word(tokens, ty + 1) == "." {
            ty += 2;
        }
        let managed = matches!(
            word(tokens, ty),
            "List" | "HashSet" | "Queue" | "Stack" | "Dictionary" | "StringBuilder"
        );
        let array = word(tokens, ty) == "[" || word(tokens, after_generic(tokens, ty + 1)) == "[";
        if managed || array {
            return Some(Cue {
                rule: "managed-allocation", confidence: "high",
                check: "Inspect GC.Alloc call stacks. Compare buffer reuse with identical results and a measured peak capacity.",
            });
        }
    }
    if word(tokens, after_generic(tokens, i + 1)) != "(" {
        return None;
    }
    let (rule, confidence, check) = match name {
        "Find" | "FindWithTag" | "FindGameObjectWithTag" | "FindGameObjectsWithTag"
            if owner == "GameObject" => (
            "scene-search", "high",
            "Measure search time and call count at the target object count. Compare a validated reference refreshed on spawn and unload."),
        "FindObjectOfType" | "FindObjectsOfType" | "FindFirstObjectByType" |
        "FindAnyObjectByType" | "FindObjectsByType" => (
            "scene-search", "medium",
            "Confirm the Unity API and profile the search. Check inactive-object and ordering requirements before caching or changing the query."),
        "GetComponent" | "TryGetComponent" | "GetComponents" | "GetComponentInChildren" |
        "GetComponentInParent" | "GetComponentsInChildren" | "GetComponentsInParent" => (
            "component-query", "medium",
            "Check call counts and the chosen overload in the CPU Profiler. Cache only if the target stays valid through pooling and hierarchy changes."),
        "Log" | "LogWarning" | "LogError" | "LogFormat" | "LogWarningFormat" | "LogErrorFormat"
            if owner == "Debug" => (
            "logging", "high",
            "Compare frame time and GC.Alloc with diagnostic logging gated before formatting. Preserve actionable errors."),
        "Instantiate" | "Destroy" | "AddComponent" => (
            "object-lifecycle", "medium",
            "Count creations and removals in a representative Player capture. Test pooling only if churn is material and state resets correctly."),
        "SetActive" if previous == "." => (
            "activation", "medium",
            "Confirm this is GameObject.SetActive. Compare calls with actual activeSelf changes and profile any child activation and OnEnable or OnDisable work."),
        "RaycastAll" | "SphereCastAll" | "OverlapSphere" | "OverlapBox" | "OverlapCapsule"
            if owner == "Physics" => (
            "physics-results", "high",
            "Measure result-array allocations. Test a reusable buffer with dense hits and handle saturation explicitly."),
        "Where" | "SelectMany" | "OrderBy" | "OrderByDescending" | "FirstOrDefault" | "GroupBy" |
        "Select" | "ToList" | "ToArray" if previous == "." && (linq || name == "ToArray") => (
            "sequence-query", "medium",
            "Confirm the resolved method, enumeration frequency and GC.Alloc stack. Compare a direct loop on the same input."),
        _ => return None,
    };
    Some(Cue {
        rule,
        confidence,
        check,
    })
}

#[derive(Default)]
struct Review {
    callbacks: usize,
    total: usize,
    findings: Vec<Value>,
}

// A handler registered in Update can run much later. Skip its body, keeping
// the closing delimiter available for a surrounding call or statement.
fn deferred_end(tokens: &[Token<'_>], mut start: usize) -> usize {
    let block = word(tokens, start) == "{";
    let mut depth = 0usize;
    while start < tokens.len() {
        match tokens[start].text {
            "{" | "[" | "(" => depth += 1,
            ")" | "}" | "]" if depth == 0 => break,
            ")" | "}" | "]" => {
                depth -= 1;
                if block && depth == 0 {
                    return start + 1;
                }
            }
            "," | ";" if depth == 0 => break,
            _ => {}
        }
        start += 1;
    }
    start
}

impl Review {
    fn scan(&mut self, file: &str, source: &str, limit: usize) {
        let tokens = tokens(source);
        let linq = tokens.windows(4).any(|w| {
            w[0].text == "using" && w[1].text == "System" && w[2].text == "." && w[3].text == "Linq"
        });
        let mut i = 0;
        while i < tokens.len() {
            let method = word(&tokens, i + 1);
            if tokens[i].text != "void"
                || !CALLBACKS.contains(&method)
                || word(&tokens, i + 2) != "("
                || word(&tokens, i.wrapping_sub(1)) == "static"
            {
                i += 1;
                continue;
            }
            let close = if word(&tokens, i + 3) == ")" {
                i + 3
            } else if method == "OnUpdate"
                && word(&tokens, i + 3) == "ref"
                && word(&tokens, i + 4) == "SystemState"
                && word(&tokens, i + 6) == ")"
            {
                i + 6
            } else {
                i += 1;
                continue;
            };
            let body = word(&tokens, close + 1);
            if !matches!(body, "{" | "=>") {
                i += 1;
                continue;
            }
            self.callbacks += 1;
            i = close + 2;
            let mut depth = 0usize;
            while i < tokens.len() {
                let token = tokens[i];
                i += 1;
                match token.text {
                    "=>" => {
                        i = deferred_end(&tokens, i);
                        continue;
                    }
                    "delegate" | "void" => {
                        // Local void functions and anonymous delegates.
                        while i < tokens.len() && !matches!(tokens[i].text, "{" | "=>" | ";" | "}")
                        {
                            i += 1;
                        }
                        if word(&tokens, i) == "{" {
                            i = deferred_end(&tokens, i);
                        }
                        continue;
                    }
                    "{" => depth += 1,
                    "}" if depth == 0 => break,
                    "}" => depth -= 1,
                    ";" if body == "=>" && depth == 0 => break,
                    _ => {}
                }
                if let Some(cue) = classify(&tokens, i - 1, linq) {
                    self.total += 1;
                    if self.findings.len() < limit {
                        let evidence = if token.text == "new" {
                            format!("new {}", word(&tokens, i))
                        } else {
                            token.text.to_owned()
                        };
                        self.findings.push(json!({
                            "file": file, "line": token.line, "method": method,
                            "rule": cue.rule, "evidence": evidence,
                            "confidence": cue.confidence, "check": cue.check
                        }));
                    }
                }
            }
        }
    }
}

fn script(path: &Path) -> bool {
    path.extension()
        .is_some_and(|ext| ext.eq_ignore_ascii_case("cs"))
}

pub fn analyze(project: &Path, file: Option<&Path>, limit: usize) -> Result<Value, String> {
    if !(1..=1000).contains(&limit) {
        return Err("Supply a finding limit between 1 and 1000.".into());
    }
    let assets = root(project)?;
    let mut notes = BTreeSet::new();
    let mut files = Vec::new();
    if let Some(selected) = file {
        let path = local_file(&assets, selected)?;
        if !script(&path) {
            return Err("Select a .cs file under Assets.".into());
        }
        files.push(path);
    } else {
        walk(&assets, &mut notes, |path| {
            if script(&path) {
                files.push(path);
            }
        });
    }
    let mut review = Review::default();
    let mut scanned = 0;
    for path in &files {
        if scanned == MAX_SCRIPTS {
            notes.insert(format!("Stopped after {MAX_SCRIPTS} scripts."));
            break;
        }
        let name = relative(&assets, path);
        let lower = name.to_ascii_lowercase();
        if lower
            .split('/')
            .any(|p| p == "editor" || p.ends_with('~') || p.starts_with('.'))
            || [".g.cs", ".generated.cs", ".designer.cs"]
                .iter()
                .any(|ext| lower.ends_with(ext))
        {
            notes.insert("Excluded Editor, hidden or generated paths.".into());
            continue;
        }
        let text = read_text(path, MAX_BYTES, &mut notes);
        if text.is_empty() {
            continue;
        }
        if text.lines().take(5).any(|l| l.contains("<auto-generated")) {
            notes.insert("Excluded generated scripts.".into());
            continue;
        }
        scanned += 1;
        review.scan(&name, &text, limit);
    }
    Ok(json!({
        "scope": "Lexical cues in Unity-style callbacks. Confirm symbol binding, build conditions, execution frequency and cost in a target Player.",
        "files_scanned": scanned, "files_skipped": files.len() - scanned,
        "callbacks_scanned": review.callbacks, "findings_total": review.total,
        "truncated": review.total > limit, "findings": review.findings, "notes": notes
    }))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn checks_activation_calls_in_recurring_code() {
        let mut review = Review::default();
        review.scan(
            "Assets/Beacon.cs",
            "void Awake() { pier.SetActive(false); }\n\
             void FixedUpdate() { pier.SetActive(nearby); SetActive(); }",
            4,
        );
        assert_eq!(review.total, 1);
        assert_eq!(review.findings[0]["rule"], "activation");
        assert_eq!(review.findings[0]["line"], 2);
    }

    #[test]
    fn filters_comments_literals_editor_code_and_initialization() {
        let mut review = Review::default();
        review.scan(
            "Assets/Player.cs",
            r####"
            void Awake() { GetComponent<Rigidbody>(); }
            void Update() {
                // GameObject.Find("target");
                /* } Debug.Log(1); */
                var sample = @"} new List<int>() "" Debug.Log(2);";
                var raw = """Debug.Log(3);""";
                var label = $"Label: {Format("Debug.Log(4);")}";
                #if UNITY_EDITOR
                Debug.Log(5);
                #endif
                if (ready) { GetComponent<Camera>(); }
                transform.position = new Vector3();
                list.Find(Matches);
            }
            void Reset() { Instantiate(template); }
        "####,
            4,
        );
        assert_eq!(review.callbacks, 1);
        assert_eq!(review.total, 1);
        assert_eq!(review.findings[0]["rule"], "component-query");
        assert_eq!(review.findings[0]["line"], 12);
    }

    #[test]
    fn skips_deferred_handlers_but_keeps_subsequent_calls() {
        let mut review = Review::default();
        review.scan(
            "Assets/Player.cs",
            r#"
            void LateUpdate() {
                void OnDone() { Debug.Log(0); }
                Action callback = () => Debug.Log(1);
                button.onClick.AddListener(() => { Instantiate(prefab); });
                Action other = delegate { Destroy(gameObject); };
                GetComponent<Camera>();
            }
        "#,
            10,
        );
        assert_eq!(review.total, 1);
        assert_eq!(review.findings[0]["rule"], "component-query");
    }

    #[test]
    fn records_cost_candidates_and_obeys_the_output_limit() {
        let mut review = Review::default();
        review.scan(
            "Assets/Tick.cs",
            r#"
            using System.Linq;
            void FixedUpdate() => Physics.RaycastAll(ray);
            void LateUpdate() { var x = new int[10]; GameObject.Find("a"); }
            public void OnUpdate(ref SystemState state) {
                var ys = xs.Where(Ready).ToList();
                Debug.Log(ys.Count);
            }
        "#,
            4,
        );
        assert_eq!(review.callbacks, 3);
        assert_eq!(review.total, 6);
        assert_eq!(review.findings.len(), 4);
        assert_eq!(review.findings[0]["rule"], "physics-results");
        assert_eq!(review.findings[1]["rule"], "managed-allocation");
        assert_eq!(review.findings[2]["rule"], "scene-search");
        assert_eq!(review.findings[3]["rule"], "sequence-query");
    }
}
