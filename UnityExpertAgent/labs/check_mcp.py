"""Exercise the stdio protocol without changing the user's Codex configuration."""
import argparse
import json
from pathlib import Path
import subprocess
import tempfile

from compare_core import BINARY, create_fixture, SCENE


def send(binary, project, messages):
    payload = "".join(json.dumps(message) + "\n" for message in messages).encode("utf-8")
    process = subprocess.run([binary, "mcp", project], input=payload, stdout=subprocess.PIPE,
                             check=True, timeout=30)
    replies = [json.loads(row) for row in process.stdout.splitlines()]
    expected = [request["id"] for request in messages if "id" in request]
    if [reply["id"] for reply in replies] != expected:
        raise RuntimeError("Unexpected replies to MCP notifications or request IDs.")
    return {entry["id"]: entry for entry in replies}


def request(index, method, **params):
    return {"jsonrpc": "2.0", "id": index, "method": method, "params": params}


def check(condition, reason):
    if not condition:
        raise RuntimeError(reason)


def verify(binary, project):
    reports = project / "Library/UnityExpert"
    reports.mkdir(parents=True)
    metadata = dict(schema_version=1, editor_version="6000.3.26f1", captured_utc="2026-01-01T10:00:00Z", scene=SCENE)
    (reports / "editor.json").write_text(json.dumps(dict(metadata, scenes=[], play_mode=False, objects=2,
        active_objects=1, components=3, missing_scripts=0)), encoding="utf-8")
    (reports / "frames.json").write_text(json.dumps(dict(metadata, frame_ms=[15, 20, 25], gc_available=False)))
    version_dir = project / "Library/PackageCache/com.example.tools@abc"
    docs = version_dir / "Documentation~"
    docs.mkdir(parents=True)
    (version_dir / "package.json").write_text('{"name":"com.example.tools","version":"1.2.3"}')
    (docs / "tools.md").write_text("# Survey instruments\n\nThe dial uses meters.\n\n  ## Next\nOther section.\n")
    (docs / "units.md").write_text("Survey units\n===\nRead in meters.\n\nNext\n---\nOther section.\n")
    (project / "Design").mkdir()
    (project / "Design/game-profile.json").write_text(json.dumps({"exclude_games": ["PEAK"]}))
    calls = {
        "unity_context": {"package": "com.example.local"},
        "unity_profile": {"scene": SCENE},
        "unity_dependencies": {"asset": SCENE},
        "unity_lookup": {"term": "survey", "package": "com.example.tools"},
        "unity_editor": {}, "unity_performance": {"fps": 50},
        "unity_topic": {"query": "348"}, "unity_games": {"game": "Persona 5"},
        "unity_design": {"query": "Koop Leerlauf", "limit": 1},
        "unity_csharp": {},
    }
    meta = {"io.modelcontextprotocol/protocolVersion": "2026-07-28",
            "io.modelcontextprotocol/clientInfo": {"name": "integration", "version": "1"},
            "io.modelcontextprotocol/clientCapabilities": {}}
    modern = send(binary, project, [
        request(1, "server/discover", _meta=meta),
        request(2, "tools/list", _meta=meta),
        request(3, "tools/call", _meta=meta, name="unity_topic", arguments={"query": "348"}),
        request(4, "ping", _meta={"io.modelcontextprotocol/protocolVersion": "unknown"}),
    ])
    check(modern[1]["result"]["supportedVersions"][0] == "2026-07-28", "Modern discovery")
    check(len(modern[2]["result"]["tools"]) == len(calls), "Stateless listing")
    check(not modern[3]["result"]["isError"] and modern[4]["error"]["code"] == -32022, "Version handling")
    messages = [
        request(1, "initialize", protocolVersion="2025-11-25", capabilities={}, clientInfo={"name":"test","version":"1"}),
        {"jsonrpc": "2.0", "method": "notifications/initialized"},
        request(2, "tools/list"),
        request(3, "tools/call", name="unity_context", arguments={"project": ".."}),
        request(4, "tools/call", name="unity_dependencies", arguments={"asset": "../outside.unity"}),
        request(5, "tools/call", name="unity_performance", arguments={"fps": 0}),
        request(6, "tools/call", name="unity_topic", arguments={}),
        request(7, "tools/call", name="unity_unknown"),
        request(8, "ping"),
    ]
    messages.extend(request(name, "tools/call", name=name, arguments=args) for name, args in calls.items())
    replies = send(binary, project, messages)
    check(replies[1]["result"]["protocolVersion"] == "2025-11-25", "Handshake")
    check({tool["name"] for tool in replies[2]["result"]["tools"]} == set(calls), "Tools advertised")
    for idx in (3, 5, 6, 7):
        check(replies[idx]["error"]["code"] == -32602, f"Bad argument handling at {idx}")
    check(replies[4]["result"]["isError"] and replies[8]["result"] == {}, "Path rejection and recovery")
    for name in calls:
        answer = replies[name]["result"]
        check(not answer["isError"] and answer["content"][0]["type"] == "text", name)
    check("file:../local" not in str(replies["unity_context"]), "Dependency redaction")
    review = json.loads(replies["unity_design"]["result"]["content"][0]["text"])
    case = review["matches"][0]
    check(case["id"] == "cooperation" and [c["game"] for c in case["examples"]] == ["Overcooked! 2"],
          "Design diagnosis or project exclusions")
    excerpt = replies["unity_lookup"]["result"]["content"][0]["text"]
    check("The dial uses meters." in excerpt and "Read in meters." in excerpt
          and "Other section." not in excerpt and "Next" not in excerpt, "Manual section boundary")
    profile = json.loads(replies["unity_profile"]["result"]["content"][0]["text"])
    inputs = profile["project_inventory"]["input_assets"][0]["declared"]
    check(inputs["binding_sample"]["UI/Choose"] == "<Gamepad>/buttonSouth"
          and inputs["binding_alternatives"]["UI/Choose"] == ["<Keyboard>/enter"], "Multiple controls")
    check(inputs["binding_sample"]["UI/Move"] == "<Gamepad>/leftStick"
          and "UI/Move" not in inputs["binding_alternatives"]
          and [part["part"] for part in inputs["composite_part_sample"]] == ["up", "down"], "Composite controls")
    stats = json.loads(replies["unity_performance"]["result"]["content"][0]["text"])
    check(stats["over_budget"] == 1 and stats["gc_alloc"] is None, "Frame threshold")
    print(f"{len(calls)} MCP tools passed. Verified discovery, handshake, errors and project scope.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--binary", type=Path, default=BINARY)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="UnityExpertMCP-") as temp:
        root = Path(temp)
        create_fixture(root, 10)
        verify(args.binary.resolve(), root)
