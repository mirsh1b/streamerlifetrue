"""Synthetic route and immutable full shipping pair consumer checks; no real Player or release."""
from pathlib import Path
import hashlib
import io
import tempfile
import unittest
from unittest.mock import patch
import zipfile
import shipping_native_evidence as s

SOURCE="a"*40
DIGEST="b"*64
WORKFLOW_SOURCE="c"*40
BUILD=100
WARP=200
ATTEMPT=2
ARTIFACT=300
VERSION="0.1.3"


class ShippingPairGuards(unittest.TestCase):
    def setUp(self):
        tmp=tempfile.TemporaryDirectory();self.addCleanup(tmp.cleanup);self.root=Path(tmp.name)
        self.pair=self.root/"pair"
        stream=io.BytesIO()
        with zipfile.ZipFile(stream,"w") as z:
            z.writestr(s.native.ZIP,b"inert synthetic ZIP wrapper")
            z.writestr(s.native.MAN,b"synthetic manifest")
        self.outer=stream.getvalue()
        self.build=dict(id=BUILD,status="completed",conclusion="success",path=s.native.UNITY_WORKFLOW,
                        head_branch="main",head_sha=SOURCE,head_repository={"full_name":s.native.REPO},
                        event="push",run_attempt=ATTEMPT)
        self.warp=dict(id=WARP,status="completed",conclusion="success",path=s.gate.SMOKE,head_sha=WORKFLOW_SOURCE,
                       head_branch="main",head_repository={"full_name":s.native.REPO},event="workflow_run",run_attempt=1)
        self.artifact=dict(id=ARTIFACT,name=s.native.ARTIFACT,expired=False,size_in_bytes=len(self.outer),
                           digest="sha256:"+hashlib.sha256(self.outer).hexdigest(),
                           workflow_run={"id":BUILD,"head_sha":SOURCE,"head_branch":"main"})
        self.jobs=dict(total_count=1,jobs=[dict(conclusion="success",steps=[
          dict(name=x,conclusion="success") for x in (
            "Build Windows Mono x64 with official Unity 6000.7.1f1 image",
            "Validate and package candidate build (not a release)",
            "Verify the exact candidate ZIP against the shipping contract",
            "Store candidate for manual Windows playtest")])])
        self.page=dict(total_count=1,artifacts=[self.artifact])
        self.direct=dict(self.artifact)
        self.runtime=dict(schemaVersion=1,buildKind="release",version=VERSION,sourceCommit=SOURCE,
                          archiveSha256=DIGEST,buildRunId=str(BUILD))
        self.binding=dict(route="release-boot",buildKind="release",version=VERSION,sourceCommit=SOURCE,
             archiveSha256=DIGEST,buildRunId=BUILD,buildRunAttempt=ATTEMPT,workflowRunId=WARP,workflowRunAttempt=1,
             candidateArtifactId=ARTIFACT,candidateArtifactSha256=self.artifact["digest"],archiveSizeBytes=6543)
        self.manifest=dict(version=VERSION,buildKind="release",sha256=DIGEST,sizeBytes=6543,portableSave=True)
        self.calls=[]
    def github(self,key):
        return {f"actions/runs/{BUILD}":self.build,f"actions/runs/{WARP}":self.warp,
                f"actions/runs/{BUILD}/attempts/{ATTEMPT}/jobs?per_page=100":self.jobs,
                f"actions/runs/{BUILD}/artifacts?per_page=100":self.page,
                f"actions/artifacts/{ARTIFACT}":self.direct}[key]
    def download(self,cmd,stdout,**kw):
        self.calls.append(cmd);stdout.write(self.outer)
    def invoke(self,version=VERSION,portable=True):
        with patch.object(s.gate,"verify_shipping_warp",return_value=(self.runtime,self.binding),create=True) as gate, \
             patch.object(s.native,"github",side_effect=self.github),patch.object(s.subprocess,"run",side_effect=self.download), \
             patch.object(s,"verify",return_value=self.manifest) as verify:
            result=s.prepare_shipping_pair(SOURCE,version,DIGEST,BUILD,WARP,self.pair,expect_portable=portable)
        gate.assert_called_once_with(SOURCE,version,DIGEST,BUILD,WARP)
        verify.assert_called_once_with("game",self.pair,SOURCE,expect_portable=portable)
        return result
    def test_exact_modern_ordinary_pair(self):
        m,a,b=self.invoke()
        self.assertEqual((m,a,b),(self.manifest,self.artifact,self.binding))
        self.assertEqual(self.calls,[s.native.actions_zip_command(ARTIFACT)])
        self.assertEqual({p.name for p in self.pair.iterdir()},{s.native.ZIP,s.native.MAN})
    def test_complete_development_matrix_is_not_shipping(self):
        for changes in (dict(route="development-matrix"),dict(buildKind="development"),dict(version=VERSION+"-rc.4"),
                        dict(workflowRunAttempt=2),dict(buildRunAttempt=1),dict(archiveSha256="d"*64),
                        dict(candidateArtifactId=ARTIFACT+1),dict(candidateArtifactSha256="sha256:"+"d"*64),
                        dict(sourceCommit="d"*40),dict(workflowRunId=WARP+1),dict(archiveSizeBytes=True)):
            prior=self.binding
            self.binding={**prior,**changes}
            with self.subTest(changes=changes),self.assertRaises(ValueError):self.invoke()
            self.binding=prior
        self.assertFalse(self.pair.exists());self.assertEqual(self.calls,[])
    def test_missing_ordinary_route_or_development_runtime(self):
        self.binding=None
        with self.assertRaises(ValueError):self.invoke()
        self.runtime["buildKind"]="development"
        with self.assertRaises(ValueError):self.invoke()
        self.assertEqual(self.calls,[])
    def test_failed_runtime_gate_never_fetches_pair(self):
        with patch.object(s.gate,"verify_shipping_warp",side_effect=ValueError("skipped/missing WARP job"),create=True), \
             patch.object(s.native,"github") as github,patch.object(s.subprocess,"run") as extract:
            with self.assertRaises(ValueError):s.prepare_shipping_pair(SOURCE,VERSION,DIGEST,BUILD,WARP,self.pair,expect_portable=True)
        github.assert_not_called();extract.assert_not_called()
        self.assertFalse(self.pair.exists())
    def test_duplicate_artifact_or_unverified_actual_build(self):
        self.page=dict(total_count=2,artifacts=[self.artifact,self.artifact])
        with self.assertRaises(ValueError):self.invoke()
        self.page=dict(total_count=1,artifacts=[self.artifact])
        self.jobs["jobs"][0]["steps"][-1]["conclusion"]="skipped"
        with self.assertRaises(ValueError):self.invoke()
        self.assertEqual(self.calls,[])
    def test_direct_metadata_changed(self):
        self.direct={**self.artifact,"digest":"sha256:"+"f"*64}
        with self.assertRaises(ValueError):self.invoke()
        self.assertEqual(self.calls,[])
    def test_bad_outer_hash_fails_before_manifest_trust(self):
        self.outer=b"not the actual authenticated archive"
        with self.assertRaises(ValueError):self.invoke()
        self.assertFalse(self.pair.exists())
    def test_full_inner_archive_size_version_and_kind_bound(self):
        for changes in (dict(version="0.1.2"),dict(buildKind="development"),dict(sha256="f"*64),dict(sizeBytes=6544)):
            prior=self.manifest
            self.manifest={**prior,**changes}
            with self.subTest(changes=changes),self.assertRaises(ValueError):self.invoke()
            for p in self.pair.iterdir():p.unlink()
            self.pair.rmdir();self.manifest=prior
    def test_rerun_during_full_download_is_not_accepted(self):
        original=self.download
        def rerun(cmd,stdout,**kw):
            original(cmd,stdout,**kw)
            self.warp["run_attempt"]=2
        self.download=rerun
        with self.assertRaises(ValueError):self.invoke()
    def test_historical_012_exact_ordinary_pair_does_not_require_new_matrix_files(self):
        self.binding=None
        self.runtime["version"]="0.1.2"
        self.manifest=dict(version="0.1.2",buildKind="release",sha256=DIGEST,sizeBytes=6543)
        self.assertIsNone(self.invoke("0.1.2",False)[2])

if __name__=="__main__":
    print("Synthetic ordinary shipping consumer guards only; no Unity or release execution.",flush=True)
    unittest.main()
