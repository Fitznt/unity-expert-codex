"""Add a stable Windows download to a published GitHub release. Never replace assets."""

from hashlib import sha256
import json
import os
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile


REPO = "Fitznt/unity-expert-codex"
ALIAS = "unity-expert-windows-x64.zip"
REQUIRED = {"unity-expert/SKILL.md", "unity-expert/LICENSE", "unity-expert/bin/unity-expert.exe"}


def release_info(release_id):
    return json.loads(subprocess.check_output(
        ["gh", "api", f"repos/{REPO}/releases/{release_id}"], timeout=30
    ))


def asset(release, name):
    matches = [item for item in release["assets"] if item["name"] == name]
    if not matches:
        return None
    if len(matches) != 1 or matches[0]["state"] != "uploaded":
        raise ValueError(f"Expected one complete asset named {name}")
    digest = matches[0].get("digest") or ""
    if not re.fullmatch(r"sha256:[0-9a-f]{64}", digest):
        raise ValueError(f"Missing SHA-256 for {name}")
    return digest


def publish(release):
    tag = release["tag_name"]
    if release["draft"] or release["prerelease"] or not re.fullmatch(r"v[0-9]+\.[0-9]+\.[0-9]+", tag):
        raise ValueError(f"Expected a published stable vX.Y.Z release, got {tag}")

    source = f"unity-expert-{tag[1:]}-windows-x64.zip"
    expected = asset(release, source)
    if not expected:
        raise ValueError(f"Upload {source} before running this workflow")
    existing = asset(release, ALIAS)
    if existing is not None:
        if existing != expected:
            raise ValueError(f"{ALIAS} differs from {source}. No files were replaced.")
        print(f"{tag}: both download names already match {expected}")
        return
    if release.get("immutable"):
        raise ValueError(f"Include {ALIAS} in the draft before publishing an immutable release")

    with TemporaryDirectory() as folder:
        path = Path(folder) / ALIAS
        subprocess.run(["gh", "release", "download", tag, "--repo", REPO,
                        "--pattern", source, "--output", str(path)], check=True, timeout=90)
        if "sha256:" + sha256(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f"SHA-256 mismatch for {source}")
        with ZipFile(path) as archive:
            if not REQUIRED.issubset(archive.namelist()):
                raise ValueError(f"Missing skill, license or Windows executable in {source}")

        # Omit --clobber so a concurrent upload cannot overwrite an existing file.
        subprocess.run(["gh", "release", "upload", tag, str(path), "--repo", REPO],
                       check=True, timeout=90)

    updated = release_info(release["id"])
    if asset(updated, source) != expected or asset(updated, ALIAS) != expected:
        raise ValueError(f"Could not verify both downloads for {tag}")
    print(f"{tag}: verified both download names against {expected}")


if __name__ == "__main__":
    publish(release_info(os.environ["RELEASE_ID"]))
