//! Project-bound stdio MCP. No socket, shell, arbitrary file reader or project mutations.
use crate::{assets, context, csharp, dependencies, design, knowledge, lookup, reports};
use serde_json::{json, Value};
use std::io::{self, BufRead, Read, Write};
use std::path::Path;
use std::sync::LazyLock;

const VERSIONS: &[&str] = &[
    "2026-07-28",
    "2025-11-25",
    "2025-06-18",
    "2025-03-26",
    "2024-11-05",
];
const MAX_LINE: u64 = 1024 * 1024;

fn tool(name: &str, description: &str, properties: Value, required: &[&str]) -> Value {
    json!({"name":name, "description":description,
        "annotations":{"readOnlyHint":true,"openWorldHint":false},
        "inputSchema":{"type":"object","properties":properties,"required":required,"additionalProperties":false}})
}

static TOOLS: LazyLock<Vec<Value>> = LazyLock::new(|| {
    let text = json!({"type":"string","minLength":1,"maxLength":512});
    let limit = json!({"type":"integer","minimum":1,"maximum":100});
    vec![
        tool("unity_context","Editor version and package lock. Optionally select one package ID.",json!({"package":text}),&[]),
        tool("unity_profile","Scene components, material samples and project inputs. Optional Assets-relative scene.",json!({"scene":text}),&[]),
        tool("unity_dependencies","Trace serialized GUID references from a Unity YAML asset under Assets.",json!({
            "asset":text,"depth":{"type":"integer","minimum":1,"maximum":16},"packages":{"type":"boolean"}}),&["asset"]),
        tool("unity_lookup","Search local Editor XML or the specified package manual.",json!({"term":text,"package":text,"limit":limit}),&["term"]),
        tool("unity_csharp","Inspect C# frame callbacks for potential costs. Optional Assets-relative .cs file.",json!({"file":text,"limit":limit}),&[]),
        tool("unity_editor","Read the latest exported hierarchy and missing script snapshot.",json!({}),&[]),
        tool("unity_performance","Analyze the last exported Play Mode frame intervals against a target FPS.",json!({"fps":{"type":"integer","minimum":1,"maximum":1000}}),&[]),
        tool("unity_topic","Find Unity checks and lab evidence by topic number or keywords.",json!({"query":text,"limit":limit}),&["query"]),
        tool("unity_games","Use keywords or one exact game title. Applies project preferences. Omit both to list titles.",json!({"query":text,"game":text,"limit":limit}),&[]),
        tool("unity_design","Diagnose a design problem using English or German keywords. Returns a prototype, test and sourced precedents. Omit query for an index.",json!({"query":text,"limit":limit}),&[]),
    ]
});

fn validate(schema: &Value, args: &Value) -> Result<(), String> {
    let fields = args
        .as_object()
        .ok_or("Expected an object for arguments.")?;
    for name in schema["required"].as_array().unwrap() {
        let key = name.as_str().unwrap();
        if !fields.contains_key(key) {
            return Err(format!("Missing argument {key}."));
        }
    }
    for (name, value) in fields {
        let rule = &schema["properties"][name];
        let valid = match rule["type"].as_str() {
            Some("string") => value
                .as_str()
                .is_some_and(|s| !s.trim().is_empty() && s.chars().count() <= 512),
            Some("boolean") => value.is_boolean(),
            Some("integer") => value
                .as_u64()
                .is_some_and(|n| n >= 1 && n <= rule["maximum"].as_u64().unwrap()),
            _ => false,
        };
        if !valid {
            return Err(format!("Unknown or invalid argument {name}."));
        }
    }
    Ok(())
}

fn call(project: &Path, name: &str, args: &Value) -> Result<String, String> {
    let string = |key: &str| args[key].as_str();
    let number = |key: &str, default| args[key].as_u64().unwrap_or(default) as usize;
    let data = match name {
        "unity_context" => context::snapshot(
            project,
            &string("package")
                .into_iter()
                .map(str::to_owned)
                .collect::<Vec<_>>(),
        )?,
        "unity_profile" => design::profile(project, string("scene").map(Path::new))?,
        "unity_dependencies" => dependencies::inspect(
            project,
            Path::new(string("asset").unwrap()),
            number("depth", 3) as u8,
            args["packages"].as_bool().unwrap_or(false),
        )?,
        "unity_lookup" => {
            return lookup::search(
                project,
                string("term").unwrap(),
                None,
                string("package"),
                number("limit", 6),
            )
            .map(|r| r.0)
        }
        "unity_csharp" => {
            csharp::analyze(project, string("file").map(Path::new), number("limit", 50))?
        }
        "unity_editor" => reports::editor(project)?,
        "unity_performance" => reports::performance(project, number("fps", 60) as u32)?,
        "unity_topic" => knowledge::topics(string("query").unwrap(), number("limit", 5))?,
        "unity_design" => knowledge::design_review(
            string("query").unwrap_or(""),
            knowledge::project_profile(project)?.as_deref(),
            number("limit", 2),
        )?,
        "unity_games" => knowledge::games(
            string("query").unwrap_or(""),
            string("game"),
            knowledge::project_profile(project)?.as_deref(),
            number("limit", 3),
        )?,
        _ => return Err("Unknown tool.".into()),
    };
    Ok(data.to_string())
}

fn error(id: &Value, code: i32, message: &str) -> Value {
    json!({"jsonrpc":"2.0","id":id,"error":{"code":code,"message":message}})
}

fn handle(project: &Path, req: &Value, initialized: &mut bool) -> Option<Value> {
    let id = &req["id"];
    if req["jsonrpc"] != "2.0" || !req["method"].is_string() {
        return Some(error(&Value::Null, -32600, "Invalid request"));
    }
    let method = req["method"].as_str()?;
    req.get("id")?; // Notifications have no reply.
    if !id.is_string() && !id.is_i64() && !id.is_u64() {
        return Some(error(&Value::Null, -32600, "Invalid request ID"));
    }
    let params = &req["params"];
    let server = json!({"name":"unity-expert","version":env!("CARGO_PKG_VERSION")});
    let meta = &params["_meta"];
    let version = &meta["io.modelcontextprotocol/protocolVersion"];
    let modern = !version.is_null();
    if modern && version != VERSIONS[0] {
        let mut reply = error(id, -32022, "Unsupported protocol version");
        reply["error"]["data"] = json!({"requested":version,"supported":VERSIONS});
        return Some(reply);
    }
    let mut result = match method {
        "initialize" => {
            let Some(requested) = params["protocolVersion"].as_str() else {
                return Some(error(id, -32602, "Missing protocolVersion"));
            };
            let agreed = if VERSIONS[1..].contains(&requested) {
                requested
            } else {
                VERSIONS[1]
            };
            *initialized = true;
            json!({"protocolVersion":agreed, "capabilities":{"tools":{}},"serverInfo":server})
        }
        "server/discover" => json!({"supportedVersions":VERSIONS,"capabilities":{"tools":{}}}),
        "ping" => json!({}),
        _ if !*initialized && !modern => {
            return Some(error(
                id,
                -32600,
                "Initialize first or provide request metadata.",
            ))
        }
        "tools/list" => json!({"tools":&*TOOLS}),
        "tools/call" => {
            let Some(tool) = TOOLS.iter().find(|t| t["name"] == params["name"]) else {
                return Some(error(id, -32602, "Unknown tool"));
            };
            let empty = json!({});
            let args = params.get("arguments").unwrap_or(&empty);
            if let Err(message) = validate(&tool["inputSchema"], args) {
                return Some(error(id, -32602, &message));
            }
            let (failed, text) = match call(project, tool["name"].as_str().unwrap(), args) {
                Ok(data) => (false, data),
                Err(message) => (true, message),
            };
            json!({"isError":failed,"content":[{"type":"text","text":text}]})
        }
        _ => return Some(error(id, -32601, "Method not found")),
    };
    if modern || method == "server/discover" {
        result["resultType"] = json!("complete");
        result["_meta"] = json!({"io.modelcontextprotocol/serverInfo":server});
    }
    Some(json!({"jsonrpc":"2.0","id":id,"result":result}))
}

pub fn serve(project: &Path) -> Result<(), String> {
    let project = project
        .canonicalize()
        .map_err(|_| "Cannot open the selected project.")?;
    assets::root(&project)?;
    let mut input = io::stdin().lock();
    let mut output = io::stdout().lock();
    let mut initialized = false;
    let mut line = Vec::new();
    loop {
        line.clear();
        let size = input
            .by_ref()
            .take(MAX_LINE + 1)
            .read_until(b'\n', &mut line)
            .map_err(|_| "Cannot read MCP input.")?;
        if size == 0 {
            return Ok(());
        }
        if size as u64 > MAX_LINE {
            return Err("MCP request exceeds 1 MiB.".into());
        }
        let response = match serde_json::from_slice::<Value>(&line) {
            Ok(req) => handle(&project, &req, &mut initialized),
            Err(_) => Some(error(&Value::Null, -32700, "Parse error")),
        };
        if let Some(reply) = response {
            writeln!(output, "{reply}")
                .and_then(|_| output.flush())
                .map_err(|_| "MCP output closed.")?;
        }
    }
}
