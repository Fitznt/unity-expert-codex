"""Check the Camera Lab download against the Git index without extracting it."""

from pathlib import Path
import subprocess
from zipfile import ZipFile


ROOT = Path(__file__).resolve().parents[2]


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def main():
    # Match the staged files used by the packaging command, including LF endings.
    paths = git("ls-files", "-z", "--", "examples/CameraLab/").decode("utf-8").split("\0")
    expected = {path[len("examples/"):]: path for path in paths if path}
    expected["CameraLab/LICENSE"] = "LICENSE"
    with ZipFile(ROOT / "examples/CameraLab.zip") as archive:
        names = [entry.filename for entry in archive.infolist() if not entry.is_dir()]
        if len(set(names)) != len(names):
            raise SystemExit("CameraLab.zip contains duplicate files")
        missing = sorted(expected.keys() - set(names))
        extra = sorted(set(names) - expected.keys())
        if missing or extra:
            raise SystemExit(f"CameraLab.zip has missing files {missing} or extra files {extra}")
        for name, source in expected.items():
            if archive.read(name) != git("show", ":" + source):
                raise SystemExit(f"CameraLab.zip differs from {source}. Rebuild it using docs/guide.md.")
    print(f"CameraLab.zip matches all {len(expected)} project and license files.")


if __name__ == "__main__":
    main()
