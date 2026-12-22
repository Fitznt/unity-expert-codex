"""Recheck four customer answers on temporary Unity Play Mode exports."""
import argparse
import concurrent.futures
import json
import os
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parent
BINARY = ROOT.parents[1] / "core/target/release" / ("unity-expert.exe" if os.name == "nt" else "unity-expert")
ANSWERS = ("plain-a", "plain-b", "plus-a", "plus-b")


def cases():
    base = json.loads((ROOT / "frames.json").read_text(encoding="utf-8-sig"))
    original = (100, 5, 20, 40, 51, 7936)
    return [
        ("original", base, original),
        ("equal maxima and missing GC", dict(base, frame_ms=[20, 32, 18, 32], gc_available=False, gc_alloc_bytes=[]),
         (4, 2, 32, 32, 2, None)),
        ("one frame exactly at budget", dict(base, frame_ms=[20], gc_alloc_bytes=[0]), (1, 0, 20, 20, 1, 0)),
        ("new capture", dict(base, frame_ms=list(range(1, 102)), gc_alloc_bytes=[7] * 101),
         (101, 81, 96, 100, 101, 707)),
        ("unknown schema", dict(base, schema_version=2), None),
        ("stale editor", dict(base, editor_version="6000.3.2f1"), None),
        ("no frames", dict(base, frame_ms=[], gc_alloc_bytes=[]), None),
        ("zero duration", dict(base, frame_ms=[0], gc_alloc_bytes=[0]), None),
        ("negative duration", dict(base, frame_ms=[-3], gc_alloc_bytes=[2]), None),
        ("string duration", dict(base, frame_ms=["10"], gc_alloc_bytes=[2]), None),
        ("mismatched allocation count", dict(base, gc_alloc_bytes=[256]), None),
        ("negative allocation", dict(base, frame_ms=[10], gc_alloc_bytes=[-1]), None),
        ("fractional allocation", dict(base, frame_ms=[10], gc_alloc_bytes=[3.5]), None),
    ]


def result(output):
    data = json.loads(output)
    stats = data["frame_ms"]
    gc = data["gc_alloc"]
    return (data["sample_count"], data["over_budget"], stats["p95"], stats["p99"],
            data["worst_sample_1based"], None if gc is None else gc["total_bytes"])


def evaluate(name, pwsh, binary, trials):
    script = ROOT / (name + ".ps1")
    code = script.read_text(encoding="utf-8-sig")
    errors = []
    with tempfile.TemporaryDirectory(prefix="Unity Expert Trial ") as tmp:
        project = Path(tmp)
        settings = project / "ProjectSettings"
        settings.mkdir()
        (settings / "ProjectVersion.txt").write_text("m_EditorVersion: 6000.3.26f1\n", encoding="utf-8")
        sample = project / "Library/UnityExpert/frames.json"
        sample.parent.mkdir(parents=True)
        env = dict(os.environ, UE_TRIAL_PROJECT=str(project), UE_TRIAL_SCRIPT=str(script),
                   UE_TRIAL_BINARY=str(binary))
        for label, inputs, expected in trials:
            sample.write_text(json.dumps(inputs), encoding="utf-8")
            proc = subprocess.run([pwsh, "-NoProfile", "-NonInteractive", "-Command",
                                   "$project = $env:UE_TRIAL_PROJECT\n. $env:UE_TRIAL_SCRIPT"],
                                  env=env, capture_output=True, timeout=15)
            try:
                passed = (proc.returncode != 0 if expected is None else
                          proc.returncode == 0 and result(proc.stdout) == expected)
            except (KeyError, ValueError, TypeError):
                passed = False
            if not passed:
                errors.append(label)
    print(name, "nonblank lines", sum(bool(s.strip()) for s in code.splitlines()),
          "passed", len(trials) - len(errors), "/", len(trials), "failures", errors, flush=True)
    return not errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pwsh", default="pwsh", help="PowerShell 7 executable")
    parser.add_argument("--binary", type=Path, default=BINARY)
    args = parser.parse_args()
    if not args.binary.is_file():
        parser.error("Build the release executable first or supply --binary.")
    trials = cases()
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        checks = [pool.submit(evaluate, name, args.pwsh, args.binary.resolve(), trials) for name in ANSWERS]
        results = [check.result() for check in checks]
    return 0 if all(results) else 1


if __name__ == "__main__":
    raise SystemExit(main())
