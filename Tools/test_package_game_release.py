#!/usr/bin/env python3
"""Packaging tests with synthetic temporary PE headers; NOT a real Unity build."""
from pathlib import Path
import hashlib
import struct
import tempfile
import unittest
import zipfile

from package_game_release import ARCHIVE, EXE, MANIFEST, make_release


def fake_pe() -> bytes:
    data = bytearray(256)
    data[:2] = b"MZ"
    struct.pack_into("<I", data, 0x3C, 0x80)
    data[0x80:0x84] = b"PE\0\0"
    struct.pack_into("<H", data, 0x84, 0x8664)
    struct.pack_into("<H", data, 0x98, 0x20B)
    return bytes(data)


class PackagingChecks(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="streamer-packaging-test-")
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = self.root / "build"
        self.source.mkdir()
        (self.source / EXE).write_bytes(fake_pe())
        (self.source / "UnityPlayer.dll").write_bytes(fake_pe())
        data = self.source / "StreamerLifeTrue_Data"
        (data / "Managed").mkdir(parents=True)
        (data / "globalgamemanagers").write_bytes(b"synthetic test marker")
        (data / "Managed" / "StreamerLifeTrue.Runtime.dll").write_bytes(b"synthetic test marker")
        (self.source / "ThirdPartyNotices.txt").write_text("synthetic notice for isolated packaging tests")
        runtime = self.source / "MonoBleedingEdge"
        runtime.mkdir()
        (runtime / "runtime.marker").write_bytes(b"synthetic test marker")

    def pack(self, dest=None):
        return make_release(self.source, dest or self.root / "out", "0.1.0", "a" * 40)

    def test_digest_and_root_layout(self):
        info = self.pack()
        archive = self.root / "out" / ARCHIVE
        self.assertEqual(info["sha256"], hashlib.sha256(archive.read_bytes()).hexdigest())
        self.assertEqual(info["sizeBytes"], archive.stat().st_size)
        self.assertTrue((self.root / "out" / MANIFEST).is_file())
        with zipfile.ZipFile(archive) as check:
            self.assertIn(EXE, check.namelist())
            self.assertIn("StreamerLifeTrue_Data/globalgamemanagers", check.namelist())
        with self.assertRaises(FileExistsError):
            self.pack()

    def test_development_manifest_marked(self):
        info = make_release(self.source, self.root / "probe", "0.1.1-dev", "a" * 40, development=True)
        self.assertEqual(info["buildKind"], "development")
        self.assertEqual(self.pack()["buildKind"], "release")

    def test_omit_unity_nonship_backups(self):
        junk = self.source / "StreamerLifeTrue_BackUpThisFolder_ButDontShipItWithYourGame" / "debug.txt"
        junk.parent.mkdir(); junk.write_text("nonship fixture")
        self.pack()
        with zipfile.ZipFile(self.root / "out" / ARCHIVE) as z:
            self.assertNotIn(str(junk.relative_to(self.source)), z.namelist())

    def test_reject_compressed_layout_for_current_launcher(self):
        (self.source / "StreamerLifeTrue_Data/globalgamemanagers").unlink()
        (self.source / "StreamerLifeTrue_Data/data.unity3d").write_bytes(b"compressed fixture only")
        with self.assertRaisesRegex(ValueError, "Current launcher"):
            self.pack()

    def test_refuse_missing_unity_data(self):
        (self.source / "StreamerLifeTrue_Data/globalgamemanagers").unlink()
        with self.assertRaises(ValueError):
            self.pack()

    def test_refuse_wrong_arch(self):
        fake = bytearray(fake_pe())
        struct.pack_into("<H", fake, 0x84, 0x14C)
        (self.source / EXE).write_bytes(fake)
        with self.assertRaises(ValueError):
            self.pack()

    def test_refuse_personal_save(self):
        (self.source / "career.json").write_text("{}")
        with self.assertRaises(ValueError):
            self.pack()

    def test_refuse_inside_source(self):
        with self.assertRaises(ValueError):
            self.pack(self.source / "out")


if __name__ == "__main__":
    unittest.main()
