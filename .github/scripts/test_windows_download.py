"""Exercise release changes without publishing a tag or using a GitHub token."""

from hashlib import sha256
from io import BytesIO
from pathlib import Path
import re
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import windows_download as download


def package(windows=True):
    data = BytesIO()
    with ZipFile(data, "w") as archive:
        archive.writestr("unity-expert/SKILL.md", "Example")
        archive.writestr("unity-expert/LICENSE", "Example")
        if windows:
            archive.writestr("unity-expert/bin/unity-expert.exe", b"fixture")
    return data.getvalue()


def asset(name, data):
    return {"name": name, "state": "uploaded", "digest": "sha256:" + sha256(data).hexdigest()}


class ReadmeTests(unittest.TestCase):
    def test_windows_buttons_follow_latest_release(self):
        root = Path(__file__).resolve().parents[2]
        url = f"https://github.com/{download.REPO}/releases/latest/download/{download.ALIAS}"
        for path in ("README.md", "docs/README.de.md"):
            with self.subTest(path=path):
                text = (root / path).read_text(encoding="utf-8")
                buttons = re.findall(r'<a href="([^"]+)">\s*<img src="[^"]*/windows\.svg"', text)
                self.assertEqual(buttons, [url])


class WindowsDownloadTests(unittest.TestCase):
    def setUp(self):
        self.data = package()
        self.source = "unity-expert-0.4.0-windows-x64.zip"
        self.release = {
            "id": 123, "tag_name": "v0.4.0", "prerelease": False, "draft": False,
            "assets": [asset("unity-expert-0.3.1-windows-x64.zip", b"old"),
                       asset("unity-expert-0.4.0-windows-arm64.zip", b"arm"),
                       asset("unity-expert-0.4.0-linux-x64.zip", b"linux"),
                       asset(self.source, self.data)],
        }
        run = patch.object(download.subprocess, "run", side_effect=self.fake_gh)
        self.run_gh = run.start()
        self.addCleanup(run.stop)
        info = patch.object(download, "release_info", return_value=self.release)
        self.get_info = info.start()
        self.addCleanup(info.stop)

    def fake_gh(self, command, **kwargs):
        self.assertEqual(command[:2], ["gh", "release"])
        self.assertEqual(command[3], "v0.4.0")
        self.assertNotIn("--clobber", command)
        if command[2] == "download":
            self.assertEqual(command[command.index("--pattern") + 1], self.source)
            Path(command[command.index("--output") + 1]).write_bytes(self.data)
        else:
            self.assertEqual(command[2], "upload")
            path = Path(command[4])
            self.assertEqual(path.name, "unity-expert-windows-x64.zip")
            self.assertEqual(path.read_bytes(), self.data)
            self.release["assets"].append(asset(path.name, path.read_bytes()))

    def test_next_version_and_repeat(self):
        download.publish(self.release)
        self.get_info.assert_called_once_with(123)
        download.publish(self.release)
        self.assertEqual(self.run_gh.call_count, 2)

    def test_conflicting_download_is_never_replaced(self):
        self.release["assets"].append(asset(download.ALIAS, b"different"))
        with self.assertRaisesRegex(ValueError, "differs"):
            download.publish(self.release)
        self.run_gh.assert_not_called()

    def test_missing_current_windows_package(self):
        self.release["assets"].pop()
        with self.assertRaisesRegex(ValueError, "Upload"):
            download.publish(self.release)
        self.run_gh.assert_not_called()

    def test_drafts_and_previews_are_excluded(self):
        for flag in ("draft", "prerelease"):
            with self.subTest(flag=flag), self.assertRaisesRegex(ValueError, "stable"):
                download.publish(dict(self.release, **{flag: True}))
        self.run_gh.assert_not_called()

    def test_changed_bytes_stop_before_upload(self):
        self.data += b"corrupted"
        with self.assertRaisesRegex(ValueError, "SHA-256 mismatch"):
            download.publish(self.release)
        self.run_gh.assert_called_once()

    def test_missing_executable_stops_before_upload(self):
        self.data = package(windows=False)
        self.release["assets"][-1] = asset(self.source, self.data)
        with self.assertRaisesRegex(ValueError, "Windows executable"):
            download.publish(self.release)
        self.run_gh.assert_called_once()


if __name__ == "__main__":
    unittest.main()
