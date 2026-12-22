"""Run a real Edit Mode export and Play Mode capture in a fresh disposable project."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

from compare_core import BINARY
from run import remove_scratch

LABS = Path(__file__).resolve().parent


def probe(editor, binary, folder):
    project = folder / "Project"
    scripts = project / "Assets/Editor"
    scripts.mkdir(parents=True)
    (project / "UnityExpertScratch.flag").touch()
    shutil.copyfile(LABS / "editor/ReportLab.cs", scripts / "ReportLab.cs")
    shutil.copytree(LABS / "archetypes/ProjectSettings", project / "ProjectSettings")
    packages = project / "Packages"
    shutil.copytree(LABS.parent / "editor-package", packages / "com.unityexpert.editor")
    (packages / "manifest.json").write_text('{"dependencies":{}}', encoding="utf-8")
    log = folder / "editor.log"
    subprocess.run([editor, "-batchmode", "-nographics", "-projectPath", project,
                    "-logFile", log, "-executeMethod", "UnityExpertLab.ReportLab.Run"],
                   timeout=240, check=True)
    report = json.loads(subprocess.check_output([binary, "editor", project]))
    if (report["objects"], report["active_objects"], report["components"], report["missing_scripts"]) != (2, 1, 2, 0):
        raise RuntimeError("Unexpected object and component counts.")
    if report["play_mode"] or report["scene"] != "Assets/Survey.unity" or "Hidden" not in report["selection"][0]["path"]:
        raise RuntimeError("Incorrect scene or selection.")
    print("Edit Mode export, object counts, selection and replacement passed.")
    frames = json.loads(subprocess.check_output([binary, "performance", project, "--fps", "60"]))
    if frames["sample_count"] < 10 or frames["scene"] != "Assets/Survey.unity":
        raise RuntimeError("Too few Play Mode samples or unexpected scene.")
    print(f"Captured {frames['sample_count']} Play Mode intervals. Allocations recorded: {frames['gc_alloc'] is not None}.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--editor", type=Path, required=True, help="Unity 6000.3.26f1 executable.")
    parser.add_argument("--binary", type=Path, default=BINARY)
    parser.add_argument("--keep", action="store_true")
    args = parser.parse_args()
    if not args.editor.is_file() or not args.binary.is_file():
        parser.error("Supply the Unity executable and build the native CLI first.")
    folder = Path(tempfile.mkdtemp(prefix="UnityExpertLab-"))
    try:
        probe(args.editor.resolve(), args.binary.resolve(), folder)
    except Exception:
        print(f"Diagnostics retained at {folder}", file=sys.stderr)
        raise
    if args.keep:
        print(f"Scratch directory: {folder}")
    else:
        remove_scratch(folder)


if __name__ == "__main__":
    main()
