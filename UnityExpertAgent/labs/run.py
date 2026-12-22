"""Run the Unity Expert experiments in a new disposable Unity project."""

import argparse
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import time


def remove_scratch(directory):
    # A Unity helper can hold a directory handle briefly after the Editor exits.
    directory = directory.resolve()
    if directory.parent != Path(tempfile.gettempdir()).resolve() or not directory.name.startswith("UnityExpertLab-"):
        raise ValueError("Unexpected scratch location.")
    # UPM's package paths can exceed MAX_PATH, even below a short temp directory.
    target = str(directory)
    if os.name == "nt" and not target.startswith("\\\\"):
        target = "\\\\?\\" + target
    for delay in (0, 0.5, 1, 2, 4):
        time.sleep(delay)
        try:
            shutil.rmtree(target)
            return
        except PermissionError:
            continue
        except OSError as error:
            print(error, file=sys.stderr)
            break
    print(f"Cleanup incomplete. Remaining scratch files: {directory}", file=sys.stderr)


def prepare_save_test(source, project, version):
    editor = project / "Assets/Editor"
    editor.mkdir(parents=True)
    shutil.copyfile(source / "Assets/Editor/SaveLab.cs", editor / "SaveLab.cs")
    (project / "Packages").mkdir()
    packages = {"com.unity.modules.jsonserialize": "1.0.0", "com.unity.modules.physics": "1.0.0"}
    (project / "Packages/manifest.json").write_text(json.dumps({"dependencies": packages}))
    (project / "ProjectSettings").mkdir()
    (project / "ProjectSettings/ProjectVersion.txt").write_text(f"m_EditorVersion: {version}\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--keep", action="store_true", help="Keep the scratch project and Editor log.")
    parser.add_argument("--save-only", metavar="EDITOR", help="Check save compatibility with another installed Editor patch.")
    args = parser.parse_args()
    if args.save_only and not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+[abfp][0-9]+", args.save_only):
        parser.error("Use a full Editor version such as 2022.3.47f1.")
    cli = shutil.which("unity")
    if not cli:
        parser.error("Unity CLI is required on PATH.")
    source = Path(__file__).resolve().parent / "archetypes"
    scratch = Path(tempfile.mkdtemp(prefix="UnityExpertLab-"))
    project = scratch / "Project"
    log = scratch / "editor.log"
    success = False
    try:
        if args.save_only:
            prepare_save_test(source, project, args.save_only)
            method = "UnityExpertLab.SaveLab.Run"
            marker_prefix = f"UNITY_EXPERT_SAVE_PASS editor={args.save_only} "
        else:
            for folder in ("Assets", "Packages", "ProjectSettings"):
                shutil.copytree(source / folder, project / folder)
            method = "UnityExpertLab.EngineLab.Run"
            marker_prefix = "UNITY_EXPERT_SUITE_PASS "
        (project / "UnityExpertScratch.flag").touch()
        command = [
            cli, "run", str(project), "--timeout", "480", "--log-file", str(log),
            "--no-tail", "--", "-nographics", "-executeMethod", method,
        ]
        result = subprocess.run(command)
        lines = log.read_text(encoding="utf-8", errors="replace").splitlines() if log.exists() else []
        markers = [line for line in lines if line.startswith("UNITY_EXPERT_")]
        for marker in markers:
            print(marker)
        success = result.returncode == 0 and any(line.startswith(marker_prefix) for line in markers)
        if not success:
            print("Experiment failed. See the Editor log in the retained directory.", file=sys.stderr)
            return 1
    except OSError as error:
        print(error, file=sys.stderr)
        return 1
    finally:
        if args.keep or not success:
            print(f"Scratch directory: {scratch}")
        else:
            remove_scratch(scratch)
    return 0


if __name__ == "__main__":
    sys.exit(main())
