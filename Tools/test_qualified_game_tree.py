"""Synthetic regression of the real Windows source-equivalence gate. No network/release writes."""
import unittest
from unittest.mock import patch
import verify_qualified_game_tree as g
S="a"*40
Q={"schemaVersion":1,"gameVersion":"0.1.2","devSource":S,"buildRun":901,"warpRun":902}
R={"schemaVersion":1,"buildKind":"development","version":"0.1.2-rc.2","sourceCommit":S,"archiveSha256":"d"*64,"buildRunId":"901"}
PASS="\n".join(n+" PASS, 2 actual Unity WARP PNG(s)." for n in ("apartment","desktop","player"))+"\nDevelopment Player actual WARP scene/UI/world probes passed; source "+S+". Not physical user's GPU or FPS.\n"
class WindowsProof(unittest.TestCase):
    def test_success_receipt(self):
        for version in ("0.1.2","0.1.2-rc.2"):
            g.check_evidence(Q,dict(R,version=version),PASS)
    def test_rejects_known_failures(self):
        for edit in (PASS.replace("desktop PASS","desktop SKIP"),PASS+"FAIL: player NullReferenceException",PASS.replace("player PASS","apartment PASS"),PASS.replace("2 actual","0 actual"),PASS.replace(S,"f"*40)):
            with self.subTest(edit=edit):
                with self.assertRaises(ValueError):g.check_evidence(Q,R,edit)
    def test_cannot_substitute_source_or_edition(self):
        for alt in ({"buildKind":"release"},{"version":"1.0.2-rc.2"},{"version":"0.1.2-other"},{"sourceCommit":"b"*40},{"buildRunId":902},{"archiveSha256":""}):
            with self.assertRaises(ValueError):g.check_evidence(Q,dict(R,**alt),PASS)
    def test_refuses_unrelated_run(self):
        r={"id":901,"status":"completed","conclusion":"success","path":g.NATIVE,"event":"push","head_branch":"main","head_repository":{"full_name":g.REPO}}
        g.check_run(r,901,g.NATIVE,{"push"})
        for keys in ({"id":902},{"conclusion":"failure"},{"head_branch":"feature"},{"head_repository":{"full_name":"outside/fork"}},{"path":g.SMOKE},{"event":"pull_request"}):
            with self.assertRaises(ValueError):g.check_run(dict(r,**keys),901,g.NATIVE,{"push"})
    def test_fails_closed_on_missing_or_truncated_tree(self):
        for row in ({"sha":"b"*40,"truncated":False,"tree":[]},{"sha":"b"*40,"truncated":True,"tree":[]}):
            with patch.object(g,"api",side_effect=[{"sha":S,"tree":{"sha":"b"*40}},row]):
                with self.assertRaises(ValueError):g.get_tree(S)
    def test_malformed_qualification(self):
        for alt in ({"warpRun":True},{"buildRun":902},{"devSource":"partial"},{"schemaVersion":True},{"unknown":1},{"gameVersion":"0.1.1"}):
            with self.assertRaises(ValueError):g.validate_record(dict(Q,**alt))
if __name__=="__main__":unittest.main()
