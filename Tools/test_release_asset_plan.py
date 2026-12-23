#!/usr/bin/env python3
"""Test safe missing-only release asset planning, no network."""
import hashlib
from pathlib import Path
import tempfile
import unittest
from release_asset_plan import plan, EXPECTED


class ReleasePlanTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        for n in EXPECTED:(self.root/n).write_bytes(n.encode())
        self.base=dict(tag_name="game-0.1.0",draft=False,prerelease=False,immutable=False,assets=[])
    def receipt(self,name):
        b=(self.root/name).read_bytes()
        return dict(name=name,state="uploaded",size=len(b),digest="sha256:"+hashlib.sha256(b).hexdigest())
    def test_empty_and_partial(self):
        self.assertEqual(set(plan(self.root,self.base,"game-0.1.0")),EXPECTED)
        name=sorted(EXPECTED)[0]
        self.base["assets"]=[self.receipt(name)]
        self.assertEqual(set(plan(self.root,self.base,"game-0.1.0")),EXPECTED-{name})
        self.base["assets"]=[self.receipt(n) for n in EXPECTED]
        self.assertEqual(plan(self.root,self.base,"game-0.1.0"),[])
    def test_reject_mismatch_draft_immutable(self):
        for patch in (dict(draft=True),dict(prerelease=True),dict(immutable=True),dict(tag_name="game-other"),
                      dict(assets=[dict(name="unknown.zip",state="uploaded",size=1,digest="sha256:wrong")]),
                      dict(assets=[dict(self.receipt(sorted(EXPECTED)[0]),digest="sha256:"+"0"*64)])):
            with self.subTest(patch=patch),self.assertRaises(ValueError):
                plan(self.root,dict(self.base,**patch),"game-0.1.0")


if __name__ == "__main__":unittest.main()
