import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from tools.prepare_release import prepare


class PrepareReleaseTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        (self.root / "Directory.Build.props").write_text(
            "<Project><PropertyGroup><Version>1.2.3</Version></PropertyGroup></Project>", encoding="utf-8")
        self.fixture = self.root / "Bibliotecaria-Setup-1.2.3.exe"
        self.fixture.write_bytes(b"MZsynthetic test fixture, not an executable")

    def prepare(self):
        return prepare(self.root, "1.2.3", self.fixture, lambda _: "1.2.3.0")

    def test_prepares_and_is_idempotent(self):
        release = self.prepare()
        package = release / self.fixture.name
        modified = package.stat().st_mtime_ns
        self.assertEqual(package.read_bytes(), self.fixture.read_bytes())
        self.assertEqual(self.prepare(), release)
        self.assertEqual(package.stat().st_mtime_ns, modified)
        info = json.loads((release / "release.json").read_text(encoding="utf-8"))
        self.assertIsNone(info["source_commit"])
        self.assertEqual(info["size_bytes"], self.fixture.stat().st_size)
        self.assertEqual((release / f"{package.name}.sha256").read_text(encoding="utf-8"),
                         f'{info["sha256"]}  {package.name}\n')

    def test_refuses_incompatible_archive(self):
        release = self.prepare()
        self.fixture.write_bytes(b"MZchanged")
        with self.assertRaises(ValueError):
            self.prepare()
        self.assertNotEqual((release / self.fixture.name).read_bytes(), self.fixture.read_bytes())

    def test_refuses_mismatched_executable_version(self):
        with self.assertRaises(ValueError):
            prepare(self.root, "1.2.3", self.fixture, lambda _: "1.2.4.0")
        self.assertFalse((self.root / "dist").exists())
