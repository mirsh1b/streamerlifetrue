#!/usr/bin/env python3
"""Synthetic release verifier regressions. These are never distributable executables."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import zipfile
import struct

from verify_release_pair import NAMES, verify
import windows_game_identity as wi

COMMIT="a"*40


def pe(i=2):
    # Minimum test-only PE header; intentionally not a runnable application.
    data=bytearray(512)
    data[:2]=b"MZ"
    struct.pack_into("<I",data,0x3c,0x80)
    data[0x80:0x86]=b"PE\0\0\x64\x86"
    data[0x98:0x9a]=b"\x0b\x02"
    struct.pack_into("<H",data,0x98+68,i)
    return bytes(data)


def fixture(root, kind, extra=None, **changes):
    archive, manifest, exe, *_=NAMES[kind]
    with zipfile.ZipFile(root/archive,"w") as z:
        z.writestr(exe,pe())
        if kind=="game":
            z.writestr("UnityPlayer.dll",pe())
            for p in ["StreamerLifeTrue_Data/globalgamemanagers","StreamerLifeTrue_Data/Managed/StreamerLifeTrue.Runtime.dll","MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll","ThirdPartyNotices.txt"]:
                z.writestr(p,b"fixture-only")
            version=changes.get("version","1.1.2")
            if wi.required(version):
                z.writestr(wi.RECORD,wi.expected_bytes(version,changes.get("buildKind","release")))
                z.writestr(wi.APP_INFO,wi.APP_BYTES)
        if extra:
            z.writestr(extra,b"fixture-only")
    info=dict(schemaVersion=1,repo="mirsh1b/streamerlifetrue",commit=COMMIT,version="1.1.2",builtUtc="2026-12-23T12:00:00Z",archive=archive,entryPoint=exe,sha256=hashlib.sha256((root/archive).read_bytes()).hexdigest(),sizeBytes=(root/archive).stat().st_size)
    info.update(changes)
    (root/manifest).write_text(json.dumps(info),encoding="utf-8")


class VerifyPairTests(unittest.TestCase):
    def test_valid_synthetic_contracts(self):
        for kind in NAMES:
            with self.subTest(kind=kind), tempfile.TemporaryDirectory() as d:
                p=Path(d);fixture(p,kind)
                self.assertEqual(verify(kind,p,COMMIT)["version"],"1.1.2")
    def test_bad_source_digest_and_wrong_name(self):
        for patch in ({"commit":"b"*40},{"repo":"unrelated/project"},{"sha256":"0"*64},{"archive":"bad.zip"},{"sizeBytes":1},{"version":"../../bad"},{"schemaVersion":True}):
            with self.subTest(patch=patch), tempfile.TemporaryDirectory() as d:
                p=Path(d); fixture(p,"launcher",**patch)
                with self.assertRaises(ValueError):verify("launcher",p,COMMIT)
    def test_development_never_verified_for_publication(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d);fixture(p,"game",buildKind="development")
            with self.assertRaises(ValueError):verify("game",p,COMMIT)
            self.assertEqual(verify("game",p,COMMIT,allow_development=True)["buildKind"],"development")
    def test_launcher_extra_path(self):
        for path in ("../escape","a/b.exe","UD.DLL","NUL.dll","aa:stream","CON","StreamerLifeTrue.launcher.exe"):
            with self.subTest(path=path), tempfile.TemporaryDirectory() as d:
                p=Path(d);fixture(p,"launcher",extra=path)
                with self.assertRaises(ValueError):verify("launcher",p,COMMIT)
    def test_personal_save_and_windows_path(self):
        for path in ("career.json","some/../file","dir\\exe","a/COM2.dll","space. /sample"):
            with self.subTest(path=path), tempfile.TemporaryDirectory() as d:
                p=Path(d);fixture(p,"game",extra=path)
                with self.assertRaises(ValueError):verify("game",p,COMMIT)

if __name__=="__main__":unittest.main()
