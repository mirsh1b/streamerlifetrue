"""Synthetic receipt/marker tests only; no Unity, private asset, real profile or GitHub writes."""
import contextlib,io,json,os,tempfile,unittest
from pathlib import Path
from unittest.mock import patch
import native_storage_evidence as n
import optional_local_actor_evidence as o

SRC="a"*40
ZIP="b"*64
TREE="c"*40
RUN=20
STORAGE=30

def env(version=n.VERSION):
    return {"GITHUB_ACTIONS":"true","GITHUB_REPOSITORY":n.REPO,"GITHUB_REF":"refs/heads/main",
            "GITHUB_RUN_ID":str(RUN),"GITHUB_RUN_ATTEMPT":"1","GITHUB_JOB":"optional",
            "RUNNER_OS":"Windows","VERIFIED_BUILD_SHA":SRC,"VERIFIED_VERSION":version}

def mandatory():
    return dict(schemaVersion=1,repo=n.REPO,workflowPath=n.WORKFLOW,workflowRunId=STORAGE,workflowRunAttempt=1,
                buildRunId=10,buildRunAttempt=1,sourceCommit=SRC,sourceTreeSha=TREE,archiveSha256=ZIP,archiveSizeBytes=42,
                version=n.VERSION,buildKind="development",candidateArtifactId=9,candidateArtifactSha256="sha256:"+"d"*64,
                probeBlobShas=n.PROBE_PINS,shippingMarkerPresent=False)

def snapshot():
    return dict(schemaVersion=1,repo=n.REPO,workflowPath=o.WORKFLOW,workflowRunId=RUN,workflowRunAttempt=1,
                storageWorkflowRunId=STORAGE,storageWorkflowRunAttempt=1,sharedInputArtifactId=8,
                sharedInputArtifactSha256="sha256:"+"d"*64,requiredStorageEvidence={"brand":{},"adjacent":{}},
                buildRunId=10,buildRunAttempt=1,sourceCommit=SRC,sourceTreeSha=TREE,archiveSha256=ZIP,archiveSizeBytes=42,
                version=n.VERSION,buildKind="development",candidateArtifactId=9,candidateArtifactSha256="sha256:"+"d"*64,
                shippingMarkerPresent=False,reviewedFixtureBlobShas=o.PINS,fixtureKind="generated-neutral-source-only")

class OptionalNativeTests(unittest.TestCase):
    def setUp(self):
        temp=tempfile.TemporaryDirectory(prefix="stl-opt-evidence-test-");self.addCleanup(temp.cleanup)
        self.root=Path(temp.name);self.snap=self.root/o.SNAPSHOT;n.write_json(self.snap,snapshot())
        self.evidence=self.root/"evidence";self.evidence.mkdir()
        self.log=self.evidence/o.LOG;self.summary=self.evidence/o.SUMMARY
        self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+n.VERSION+"\n",encoding="utf-8")
        self.summary.write_text("PASS: actual ordinary native Development Player accepted anonymous self-authored local STAC4 mesh and exited 0; exact verified build SHA "+SRC+".\n",encoding="utf-8")
    def test_original_mandatory_snapshot_cannot_mix_run_or_release(self):
        r=mandatory();self.assertEqual(o.storage_input(r,STORAGE,1),r)
        for changed in (dict(workflowRunId=STORAGE+1),dict(workflowRunAttempt=2),dict(version="0.1.3"),dict(buildKind="release"),
                        dict(probeBlobShas={}),dict(shippingMarkerPresent=True),dict(archiveSha256="wrong")):
            with self.assertRaises(ValueError):o.storage_input({**r,**changed},STORAGE,1)
    def test_exact_optional_log_and_summary(self):
        with patch.dict(os.environ,env(),clear=True), contextlib.redirect_stdout(io.StringIO()):
            o.complete(self.snap,self.evidence)
        r=n.read_json(self.evidence/"OptionalLocalActorReceipt.json")
        self.assertTrue(r["passed"]);self.assertEqual(r["storageWorkflowRunId"],STORAGE)
        self.assertEqual(r["logSha256"],n.sha(self.log))
    def test_no_actual_log_or_clean_exit_report_means_no_success(self):
        orig=self.log.read_text(encoding="utf-8");summary=self.summary.read_text(encoding="utf-8")
        with patch.dict(os.environ,env(),clear=True):
            for text in ("STL_BOOTSTRAP_READY:\n","STL_OPTIONAL_STUDIOACTOR_READY "+n.VERSION+"\n",
                         orig+"NullReferenceException: bad\n",orig.replace(n.VERSION,"0.1.3")):
                self.log.write_text(text,encoding="utf-8")
                with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
            self.log.write_text(orig,encoding="utf-8")
            for text in ("FAIL: bad",summary.replace(SRC,"f"*40)):
                self.summary.write_text(text,encoding="utf-8")
                with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
        self.assertFalse((self.evidence/"OptionalLocalActorReceipt.json").exists())
    def test_extra_fixture_file_refused(self):
        (self.evidence/"fixture-extra.bin").write_bytes(b"synthetic inert")
        with patch.dict(os.environ,env(),clear=True):
            with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
    def test_stale_optional_workflow_or_different_job_rejected(self):
        for altered in ({"GITHUB_RUN_ID":str(RUN+1)},{"GITHUB_JOB":"brand"},{"VERIFIED_BUILD_SHA":"f"*40}):
            with patch.dict(os.environ,{**env(),**altered},clear=True):
                with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)

    def test_exact_rc3_optional_marker_not_confused_with_rc2(self):
        rc3="0.1.3-rc.3";r=snapshot();r["version"]=rc3
        self.snap.write_text(json.dumps(r),encoding="utf-8")
        with patch.dict(os.environ,env(rc3),clear=True):
            with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
            self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+rc3+"\n",encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):o.complete(self.snap,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"OptionalLocalActorReceipt.json")["version"],rc3)

    def test_guarded_historical_push_does_not_claim_optional_qualification(self):
        req=dict(schemaVersion=1,action="verify-only",buildRunId=10,expectedSource=SRC,
                 expectedArchiveSha256=ZIP,expectedVersion=n.VERSION)
        sr=dict(run_attempt=1,head_sha=SRC,event="push",name="Portable game storage native evidence")
        output=self.root/"output.txt"
        from unittest.mock import Mock
        client=Mock();client.api.return_value=sr
        with patch.dict(os.environ,{**env(),"GITHUB_EVENT_NAME":"workflow_run","GITHUB_OUTPUT":str(output)},clear=True), \
             patch.object(o.q,"GithubProof",return_value=client), patch.object(o.q,"run_metadata"), \
             patch.object(n,"command",return_value=json.dumps(req)), patch.object(o,"fetch_shared_input") as fetch, \
             contextlib.redirect_stdout(io.StringIO()):
            o.prepare(STORAGE,self.root/"unused")
            fetch.assert_not_called()
        self.assertEqual(output.read_text(),"eligible=false\n")

    def test_coherent_rc3_storage_snapshot_uses_new_exact_pin_map(self):
        rc3="0.1.3-rc.3";r=mandatory();r["version"]=rc3;r["probeBlobShas"]=n.probe_pins(rc3)
        self.assertEqual(o.storage_input(r,STORAGE,1),r)
        with self.assertRaises(ValueError):o.storage_input({**r,"probeBlobShas":n.PROBE_PINS},STORAGE,1)

    def test_rc4_storage_snapshot_requires_corrected_fixture_and_exact_optional_marker(self):
        rc3="0.1.3-rc.3";rc4="0.1.3-rc.4"
        r={**mandatory(),"version":rc4,"probeBlobShas":n.probe_pins(rc4)}
        self.assertEqual(o.storage_input(r,STORAGE,1),r)
        with self.assertRaises(ValueError):o.storage_input({**r,"probeBlobShas":n.probe_pins(rc3)},STORAGE,1)
        self.snap.write_text(json.dumps({**snapshot(),"version":rc4}),encoding="utf-8")
        self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+rc3+"\n",encoding="utf-8")
        with patch.dict(os.environ,env(rc4),clear=True):
            with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
            self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+rc4+"\n",encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):o.complete(self.snap,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"OptionalLocalActorReceipt.json")["version"],rc4)

    def test_rc5_exact_same_optional_fixture_pins_and_versioned_marker(self):
        rc4="0.1.3-rc.4";rc5="0.1.3-rc.5"
        self.assertEqual(n.probe_pins(rc5),n.probe_pins(rc4))
        self.assertEqual(len(o.PINS),7)
        r={**mandatory(),"version":rc5,"probeBlobShas":n.probe_pins(rc5)}
        self.assertEqual(o.storage_input(r,STORAGE,1),r)
        with self.assertRaises(ValueError):o.storage_input({**r,"probeBlobShas":n.probe_pins(n.VERSION)},STORAGE,1)
        snap={**snapshot(),"version":rc5}
        self.snap.write_text(json.dumps(snap),encoding="utf-8")
        with patch.dict(os.environ,env(rc5),clear=True):
            self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+rc4+"\n",encoding="utf-8")
            with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
            self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+rc5+"\n",encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):o.complete(self.snap,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"OptionalLocalActorReceipt.json")["version"],rc5)

    def test_current_optional_verifier_cannot_relabel_old_candidate_after_validator_change(self):
        from unittest.mock import Mock
        client=Mock();head="d"*40
        with patch.dict(os.environ,{"GITHUB_SHA":head},clear=True),patch.object(n,"command",return_value=head):
            client.trees.side_effect=[{"lock":"same"},{"lock":"same"}]
            o.require_current_verifier(client,SRC)
            client.trees.side_effect=[{"lock":"old"},{"lock":"new"}]
            with self.assertRaises(ValueError):o.require_current_verifier(client,SRC)
        with patch.dict(os.environ,{"GITHUB_SHA":head},clear=True),patch.object(n,"command",return_value="e"*40):
            with self.assertRaises(ValueError):o.require_current_verifier(client,SRC)

    def test_v14_optional_record_targets_ordinary_v14_not_v13(self):
        old="0.1.3-rc.5";new="0.1.4-rc.1"
        old_record=o.mandatory_record({**mandatory(),"version":old,"probeBlobShas":n.probe_pins(old)})
        r={**mandatory(),"version":new,"probeBlobShas":n.probe_pins(new)}
        self.assertEqual(o.storage_input(r,STORAGE,1),r)
        got=o.mandatory_record(r)
        self.assertEqual(old_record["gameVersion"],"0.1.3");self.assertEqual(got["gameVersion"],"0.1.4")
        self.assertEqual(got["developmentVersion"],new);self.assertEqual(got["devSource"],SRC)
        self.assertEqual(len(o.PINS),7)
        with self.assertRaises(ValueError):o.mandatory_record({**r,"version":"0.1.4-rc.2"})
        self.snap.write_text(json.dumps({**snapshot(),"version":new}),encoding="utf-8")
        self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+old+"\n",encoding="utf-8")
        with patch.dict(os.environ,env(new),clear=True):
            with self.assertRaises(ValueError):o.complete(self.snap,self.evidence)
            self.log.write_text("STL_BOOTSTRAP_READY: synthetic fixture\nSTL_OPTIONAL_STUDIOACTOR_READY "+new+"\n",encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):o.complete(self.snap,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"OptionalLocalActorReceipt.json")["version"],new)

if __name__=="__main__":
    print("Synthetic optional receipt guards only; no actual Player was started.",flush=True)
    unittest.main()
