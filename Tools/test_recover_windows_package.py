#!/usr/bin/env python3
"""Synthetic recovery fixtures, never distributable game executables."""
import json
from pathlib import Path
import tempfile
import unittest

from test_package_game_release import fake_pe
from recover_windows_package import FIRST_LOOSE_SOURCE, recover


class RecoveryTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.raw=self.root/"raw"
        self.player=self.raw/"StandaloneWindows64"
        data=self.player/"StreamerLifeTrue_Data"
        (data/"Managed").mkdir(parents=True)
        for f in ("StreamerLifeTrue.exe","UnityPlayer.dll"):
            (self.player/f).write_bytes(fake_pe())
        (data/"globalgamemanagers").write_bytes(b"fixture")
        (data/"Managed/StreamerLifeTrue.Runtime.dll").write_bytes(b"fixture")
        (self.player/"ThirdPartyNotices.txt").write_text("fixture")
        (self.player/"MonoBleedingEdge").mkdir()
        (self.player/"MonoBleedingEdge/mono-2.0-bdwgc.dll").write_bytes(b"fixture")
    def test_pre_receipt_first_native_run_only(self):
        self.assertEqual(recover(self.raw,self.root/"out",FIRST_LOOSE_SOURCE,"51411164223")["version"],"0.1.0")
        with self.assertRaises(ValueError):recover(self.raw,self.root/"bad",FIRST_LOOSE_SOURCE,"1")
    def test_future_actual_receipt_preserves_source_kind_version(self):
        receipt=self.raw/"RawPlayerProvenance.json"
        receipt.write_text(json.dumps(dict(schemaVersion=1,nativeRunId="94",sourceCommit="a"*40,version="0.1.1-dev",buildKind="development")))
        info=recover(self.raw,self.root/"dev","a"*40,"94")
        self.assertEqual(info["buildKind"],"development")
        self.assertEqual(info["commit"],"a"*40)
        with self.assertRaises(ValueError):recover(self.raw,self.root/"bad","b"*40,"94")


if __name__=="__main__":unittest.main()
