"""Synthetic ordinary promotion integration contracts; no actual release or runtimes."""
from pathlib import Path
import json
import contextlib
import io
import os
import tempfile
import unittest
from unittest.mock import patch
import verify_game_promotion_request as p

SOURCE="a"*40
DIGEST="b"*64

class PromotionGuards(unittest.TestCase):
    def setUp(self):
        t=tempfile.TemporaryDirectory();self.addCleanup(t.cleanup);self.root=Path(t.name)
        self.req=self.root/"request.json";self.pair=self.root/"pair";self.scope=self.root/"scope.json";self.out=self.root/"output"
        self.record=dict(schemaVersion=1,scope={"targetVersion":"0.1.3"},sourceCommit=SOURCE,archiveSha256=DIGEST,
                         shippingBuildRun=100,shippingWarpRun=200,action="publish-qualified-ordinary-game")
        self.env=dict(GITHUB_ACTIONS="true",GITHUB_REPOSITORY=p.REPO,GITHUB_REF="refs/heads/main",GITHUB_OUTPUT=str(self.out))
    def run_gate(self,native_error=None,portable=True):
        self.req.write_text(json.dumps(self.record),encoding="utf-8")
        with contextlib.redirect_stdout(io.StringIO()),patch.dict(os.environ,self.env,clear=True),patch.object(p.atomic,"configure_scope"), \
             patch.object(p.subprocess,"run"),patch.object(p.gate,"verify_source") as dev, \
             patch.object(p.portable,"authorized",return_value=portable) as storage, \
             patch.object(p.shipping,"prepare_shipping_pair",return_value=({"portableSave":portable},{},{}),
                          side_effect=native_error) as shared:
            p.prepare(self.req,self.pair,self.scope)
        dev.assert_called_once_with(SOURCE,self.record["scope"]["targetVersion"])
        storage.assert_called_once_with(self.record["scope"]["targetVersion"],SOURCE)
        shared.assert_called_once_with(SOURCE,self.record["scope"]["targetVersion"],DIGEST,100,200,self.pair,expect_portable=portable)
    def test_uses_route_aware_shared_proof_and_exact_pair_before_output(self):
        self.run_gate()
        self.assertEqual(json.loads(self.scope.read_text()),self.record["scope"])
        self.assertIn("version=0.1.3",self.out.read_text())
    def test_wrong_or_missing_actual_shipping_route_stops_before_any_release_plan(self):
        with self.assertRaises(ValueError):self.run_gate(ValueError("missing exact release boot"))
        self.assertFalse(self.scope.exists());self.assertFalse(self.out.exists())
    def test_historical_ordinary_scope_still_uses_exact_shared_pair_guard(self):
        self.record["scope"]["targetVersion"]="0.1.2"
        self.run_gate(portable=False)
        self.assertIn("version=0.1.2",self.out.read_text())

if __name__=="__main__":
    print("Synthetic promotion call-site guards only; no release or Windows Player executed.",flush=True)
    unittest.main()
