"""Offline checks for reviewed 0.1.3 RC2–RC5 and 0.1.4 RC1 native storage evidence authentication.
Only inert strings, synthetic archive wrappers and temporary file fixtures; no Unity or real save.
"""
import contextlib
import hashlib
import io
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import native_storage_evidence as n

SRC="a"*40
TREE="b"*40
DIGEST="c"*64
RUN=1234
ATTEMPT=2
NATIVE=5678
ARTIFACT_ID=9012


def input_record():
    return dict(schemaVersion=1,repo=n.REPO,workflowPath=n.WORKFLOW,workflowRunId=NATIVE,
                workflowRunAttempt=ATTEMPT,buildRunId=RUN,buildRunAttempt=1,sourceCommit=SRC,sourceTreeSha=TREE,
                archiveSha256=DIGEST,archiveSizeBytes=42,version=n.VERSION,buildKind="development",
                candidateArtifactId=ARTIFACT_ID,candidateArtifactSha256="sha256:"+"d"*64,
                probeBlobShas=dict(n.PROBE_PINS),shippingMarkerPresent=False)


def env(kind="adjacent",version=n.VERSION):
    return {"GITHUB_ACTIONS":"true","GITHUB_REPOSITORY":n.REPO,"GITHUB_REF":"refs/heads/main",
            "GITHUB_RUN_ID":str(NATIVE),"GITHUB_RUN_ATTEMPT":str(ATTEMPT),"GITHUB_JOB":kind,
            "RUNNER_OS":"Windows","VERIFIED_BUILD_SHA":SRC,"VERIFIED_VERSION":version}


class NativeEvidence(unittest.TestCase):
    def setUp(self):
        tmp=tempfile.TemporaryDirectory(prefix="stl-storage-evidence-test-")
        self.addCleanup(tmp.cleanup);self.root=Path(tmp.name)
        self.receipt=self.root/"NativeStorageRun.json";n.write_json(self.receipt,input_record())
        self.evidence=self.root/"Evidence";self.evidence.mkdir()

    def write_phase_fixture(self,kind,version=n.VERSION):
        prefix="brand" if kind=="brand" else "portable"
        for phase in n.PHASES[kind]:
            marker=("STL_BRAND_STORAGE_PASS " if kind=="brand" else "STL_PORTABLE_CAREER_PASS ")+phase
            report=(marker+"; actual company/product Streamer Life; version "+version if kind=="brand" else
                    marker+" — exact adjacent career, encoder, home, backup and mixer values. Ordinary career absent; legacy settings unchanged.")
            (self.evidence/(prefix+"-"+phase+".txt")).write_text(report,encoding="utf-8")
            identity=("STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier=<empty>; configuredIdentifier=com.streamerlifetrue.game; company=Streamer Life; product=Streamer Life; executable=StreamerLifeTrue.exe; data=StreamerLifeTrue_Data; version="+version+"\n" if version!=n.VERSION else "")
            bootstrap="STL_BOOTSTRAP_READY: real apartment, workstation, camera and game flow initialized.\n" if version!=n.VERSION else ""
            second_identity=identity if kind=="brand" and version!=n.VERSION else ""
            (self.evidence/(prefix+"-"+phase+"-Player.log")).write_text("Unity log\n"+identity+bootstrap+second_identity+marker+"\nEnd of synthetic text.\n",encoding="utf-8")
        if kind=="brand":
            summary=("legacy actual Windows Player PASS\ncurrent actual Windows Player PASS\n"
                     "PASS: exact actual renamed Company/Product, candidate version and stable Application.identifier; legacy and current career slots never mixed; verified 0.1.2 source-written v5 career upgraded in place with retained wallet and backup; recognized old settings retained. SHA "+SRC+". No GPU benchmark or automatic NVIDIA recognition.\n")
        else:
            summary=("write native process: PASS\nread native process: PASS\n"
                     "PASS: two separate actual Unity Development Player processes used one adjacent Save; SHA "+SRC+". No shipping marker or GPU benchmark.\n")
        if kind=="brand" and version!=n.VERSION:summary=summary.replace("stable Application.identifier","stable configured identifier/actual native Win32 layout")
        (self.evidence/(prefix+"-native-result.txt")).write_text(summary,encoding="utf-8")

    def test_distinct_good_brand(self):
        self.write_phase_fixture("brand")
        with patch.dict(os.environ,env("brand"),clear=True), contextlib.redirect_stdout(io.StringIO()):
            n.complete("brand",self.receipt,self.evidence)
        r=n.read_json(self.evidence/"NativeStorageReceipt.json")
        self.assertEqual(r["sourceCommit"],SRC);self.assertEqual(r["archiveSha256"],DIGEST)
        self.assertEqual(r["historicalFixture"],dict(tag=n.OLD_TAG,sourceCommit=n.OLD_SOURCE,schemaVersion=5))
        self.assertEqual([p["name"] for p in r["phases"]],["legacy","current"])

    def test_distinct_good_adjacent(self):
        self.write_phase_fixture("adjacent")
        with patch.dict(os.environ,env(),clear=True), contextlib.redirect_stdout(io.StringIO()):
            n.complete("adjacent",self.receipt,self.evidence)
        r=n.read_json(self.evidence/"NativeStorageReceipt.json")
        self.assertIsNone(r["historicalFixture"]);self.assertTrue(r["passed"])
        self.assertEqual([p["name"] for p in r["phases"]],["write","read"])
        for p in r["phases"]:
            self.assertEqual(p["reportSha256"],n.sha(self.evidence/p["reportFile"]))
            self.assertEqual(p["logSha256"],n.sha(self.evidence/p["logFile"]))

    def test_missing_or_wrong_native_markers(self):
        self.write_phase_fixture("adjacent")
        report=self.evidence/"portable-read.txt";old=report.read_text(encoding="utf-8")
        log=self.evidence/"portable-read-Player.log";prior=log.read_text(encoding="utf-8")
        with patch.dict(os.environ,env(),clear=True):
            for changed in ("STL_PORTABLE_CAREER_PASS write","STL_PORTABLE_CAREER_PASS read; wrong data"):
                report.write_text(changed,encoding="utf-8")
                with self.assertRaises(ValueError):n.complete("adjacent",self.receipt,self.evidence)
            report.write_text(old,encoding="utf-8")
            for changed in ("STL_PORTABLE_CAREER_PASS write\n","prefix STL_PORTABLE_CAREER_PASS read\n",
                            prior+"STL_PORTABLE_CAREER_FAIL\n"):
                log.write_text(changed,encoding="utf-8")
                with self.assertRaises(ValueError):n.complete("adjacent",self.receipt,self.evidence)
        self.assertFalse((self.evidence/"NativeStorageReceipt.json").exists())

    def test_wrong_job_and_fixture_extra_not_accepted(self):
        self.write_phase_fixture("adjacent")
        with patch.dict(os.environ,env("brand"),clear=True):
            with self.assertRaises(ValueError):n.complete("adjacent",self.receipt,self.evidence)
        (self.evidence/"unexpected-profile.json").write_text("synthetic extra")
        with patch.dict(os.environ,env(),clear=True):
            with self.assertRaises(ValueError):n.complete("adjacent",self.receipt,self.evidence)

    def test_failed_summary_no_receipt(self):
        self.write_phase_fixture("brand")
        p=self.evidence/"brand-native-result.txt";s=p.read_text(encoding="utf-8")
        with patch.dict(os.environ,env("brand"),clear=True):
            for changed in (s.replace(SRC,"f"*40),s+"FAIL: fake\n",s.replace("current actual Windows Player PASS","")):
                p.write_text(changed,encoding="utf-8")
                with self.assertRaises(ValueError):n.complete("brand",self.receipt,self.evidence)

    def test_run_receipt_exact_source_scope(self):
        r=input_record()
        with patch.dict(os.environ,env(),clear=True):
            self.assertEqual(n.validate_run(r),r)
            for changed in (dict(workflowRunId=NATIVE+1),dict(workflowRunAttempt=1),dict(version="0.1.3"),
                            dict(buildKind="release"),dict(shippingMarkerPresent=True),dict(probeBlobShas={}),
                            dict(archiveSha256="invalid"),dict(candidateArtifactSha256="invalid")):
                with self.assertRaises(ValueError):n.validate_run({**r,**changed})
        for changed in ({"GITHUB_REF":"refs/heads/other"}, {"GITHUB_REPOSITORY":"other/repo"}):
            with patch.dict(os.environ,{**env(),**changed},clear=True):
                with self.assertRaises(ValueError):n.validate_run(r)

    def test_unrelated_versions_never_eligible(self):
        self.assertTrue(n.eligible_request({"version":n.VERSION,"kind":"development"}))
        self.assertTrue(n.eligible_request({"version":"0.1.3-rc.3","kind":"development"}))
        self.assertTrue(n.eligible_request({"version":"0.1.3-rc.4","kind":"development"}))
        self.assertTrue(n.eligible_request({"version":"0.1.3-rc.5","kind":"development"}))
        self.assertTrue(n.eligible_request({"version":"0.1.4-rc.1","kind":"development"}))
        for v,k in (("0.1.4","shipping"),("0.1.4-rc.2","development"),("0.1.5-rc.1","development"),("0.1.3","shipping"),("0.1.3-rc.1","development"),("0.1.3-rc.6","development"),("0.1.2","development"),(n.VERSION,"shipping")):
            self.assertFalse(n.eligible_request(dict(version=v,kind=k)))
        self.assertFalse(n.eligible_request(dict(version=n.VERSION,kind="development",other=True)))

    def test_trusted_completed_build_identity(self):
        run=dict(id=RUN,status="completed",conclusion="success",head_sha=SRC,path=n.UNITY_WORKFLOW,
                 head_branch="main",head_repository={"full_name":n.REPO},event="push",run_attempt=1)
        self.assertEqual(n.build_source(run,RUN),SRC)
        for changed in (dict(status="in_progress"),dict(conclusion="failure"),dict(head_sha="invalid"),
                        dict(head_branch="feature"),dict(head_repository={"full_name":"fork/game"}),dict(event="pull_request"),
                        dict(path=".github/workflows/another.yml")):
            with self.assertRaises(ValueError):n.build_source({**run,**changed},RUN)

    def test_same_exact_artifact_identity_and_outer_hash(self):
        outer=self.root/"artifact.zip"
        with zipfile.ZipFile(outer,"w") as z:
            z.writestr(n.ZIP,b"synthetic archived candidate, not a real player")
            z.writestr(n.MAN,b"{}")
        a=dict(id=ARTIFACT_ID,name=n.ARTIFACT,expired=False,size_in_bytes=outer.stat().st_size,
               digest="sha256:"+n.sha(outer),workflow_run={"id":RUN})
        self.assertEqual(n.select_artifact([a],RUN),a)
        for invalid in ([a,a],[{**a,"digest":"unknown"}],[{**a,"workflow_run":{"id":RUN+1}}],[{**a,"expired":True}]):
            with self.assertRaises(ValueError):n.select_artifact(invalid,RUN)
        pair=self.root/"pair"
        n.materialize_outer(outer,a,pair)
        self.assertEqual({p.name for p in pair.iterdir()},{n.ZIP,n.MAN})
        with self.assertRaises(ValueError):n.materialize_outer(outer,{**a,"digest":"sha256:"+"f"*64},self.root/"wrong")

    def test_unqualified_archive_member_prohibited(self):
        pair=self.root/"pair";pair.mkdir()
        for name in ("streamer-portable-save-v1.txt","Save/Avatar/Presenter.studioactor","career.json","settings.json"):
            with zipfile.ZipFile(pair/n.ZIP,"w") as z:z.writestr(name,b"synthetic")
            with patch.object(n,"verify",return_value=dict(version=n.VERSION,buildKind="development")):
                with self.assertRaises(ValueError):n.verify_development_pair(pair,SRC,n.VERSION)
        with zipfile.ZipFile(pair/n.ZIP,"w") as z:z.writestr("StreamerLifeTrue.exe",b"inert")
        with patch.object(n,"verify",return_value=dict(version=n.VERSION,buildKind="release")):
            with self.assertRaises(ValueError):n.verify_development_pair(pair,SRC,n.VERSION)


    def test_exact_rc3_native_identity_and_no_version_relabel(self):
        rc3="0.1.3-rc.3"; r=input_record();r["version"]=rc3;r["probeBlobShas"]=n.probe_pins(rc3)
        self.receipt.write_text(json.dumps(r),encoding="utf-8")
        self.write_phase_fixture("brand",rc3)
        with patch.dict(os.environ,env("brand",n.VERSION),clear=True):
            with self.assertRaises(ValueError):n.complete("brand",self.receipt,self.evidence)
        with patch.dict(os.environ,env("brand",rc3),clear=True), contextlib.redirect_stdout(io.StringIO()):
            n.complete("brand",self.receipt,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"NativeStorageReceipt.json")["version"],rc3)

    def test_artifact_zip_is_documented_rest_json_request(self):
        args=n.actions_zip_command(ARTIFACT_ID)
        self.assertEqual(args,["gh","api","-H","Accept: application/vnd.github+json",
                               f"repos/{n.REPO}/actions/artifacts/{ARTIFACT_ID}/zip"])
        with self.assertRaises(ValueError):n.actions_zip_command(True)

    def test_guarded_read_only_request_binds_exact_allowed_version(self):
        r=dict(schemaVersion=1,action="verify-only",buildRunId=RUN,expectedSource=SRC,
               expectedArchiveSha256=DIGEST,expectedVersion="0.1.3-rc.3")
        self.assertEqual(n.guarded_request(r),r)
        for changed in (dict(action="publish"),dict(expectedVersion="0.1.3"),dict(expectedVersion="0.1.3-rc.6"),dict(expectedVersion="0.1.4-rc.2"),
                        dict(expectedSource="latest"),dict(expectedArchiveSha256="wrong"),dict(buildRunId=True),dict(other=True)):
            with self.assertRaises(ValueError):n.guarded_request({**r,**changed})

    def test_actual_manifest_version_must_match_the_deliberate_request(self):
        pair=self.root/"pair";pair.mkdir()
        with zipfile.ZipFile(pair/n.ZIP,"w") as z:z.writestr("StreamerLifeTrue.exe",b"inert")
        rc3="0.1.3-rc.3"
        with patch.object(n,"verify",return_value=dict(version=rc3,buildKind="development")):
            self.assertEqual(n.verify_development_pair(pair,SRC,rc3)["version"],rc3)
            with self.assertRaises(ValueError):n.verify_development_pair(pair,SRC,n.VERSION)

    def test_version_scoped_pins_and_actual_win32_identity_marker(self):
        version="0.1.3-rc.3";r=input_record();r["version"]=version
        r["probeBlobShas"]=n.probe_pins(version)
        self.assertEqual(len(n.probe_pins(n.VERSION)),8)
        self.assertEqual(len(n.probe_pins(version)),11)
        self.receipt.write_text(json.dumps(r),encoding="utf-8")
        self.write_phase_fixture("adjacent",version)
        log=self.evidence/"portable-read-Player.log";original=log.read_text(encoding="utf-8")
        with patch.dict(os.environ,env("adjacent",version),clear=True):
            with self.assertRaises(ValueError):n.validate_run({**r,"probeBlobShas":n.PROBE_PINS})
            for changed in (original.replace("<empty>","'com.streamerlifetrue.game'"),
                            original.replace("configuredIdentifier=com.streamerlifetrue.game","configuredIdentifier=other"),
                            original.replace("data=StreamerLifeTrue_Data","data=other_Data"),
                            original.replace("version=0.1.3-rc.3","version=0.1.3-rc.2"),
                            "\n".join(reversed(original.splitlines()))):
                log.write_text(changed,encoding="utf-8")
                with self.assertRaises(ValueError):n.complete("adjacent",self.receipt,self.evidence)
            log.write_text(original.replace("<empty>","<null>"),encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):n.complete("adjacent",self.receipt,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"NativeStorageReceipt.json")["probeBlobShas"],n.probe_pins(version))

    def test_rc4_corrected_exact_fixture_pins_and_version_marker_not_relabelled(self):
        rc3="0.1.3-rc.3";rc4="0.1.3-rc.4"
        v3=n.probe_pins(rc3);v4=n.probe_pins(rc4)
        self.assertEqual(set(v3),set(v4))
        self.assertEqual({p for p in v3 if v3[p]!=v4[p]},{
            "Tools/Invoke-BrandStorageSmoke.ps1", "Tools/prepare_native_brand_fixture.py"})
        self.assertEqual(v4["Tools/Invoke-BrandStorageSmoke.ps1"],"be758bdea3099022ca4b6a3478930794dd13e501")
        self.assertEqual(v4["Tools/prepare_native_brand_fixture.py"],"9397cfb13240f6bb5571b5e94006ab53ffc4ed9a")
        r={**input_record(),"version":rc4,"probeBlobShas":v4}
        self.receipt.write_text(json.dumps(r), encoding="utf-8")
        self.write_phase_fixture("brand",rc4)
        with patch.dict(os.environ,env("brand",rc4),clear=True):
            with self.assertRaises(ValueError):n.validate_run({**r,"probeBlobShas":v3})
            path=self.evidence/"brand-current-Player.log"
            original=path.read_text(encoding="utf-8")
            path.write_text(original.replace("version="+rc4,"version="+rc3),encoding="utf-8")
            with self.assertRaises(ValueError):n.complete("brand",self.receipt,self.evidence)
            path.write_text(original,encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):n.complete("brand",self.receipt,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"NativeStorageReceipt.json")["version"],rc4)

    def test_rc5_same_reviewed_pins_but_exact_rc5_manifest_and_native_phase_order(self):
        rc4="0.1.3-rc.4";rc5="0.1.3-rc.5"
        self.assertEqual(n.probe_pins(rc5),n.probe_pins(rc4));self.assertEqual(len(n.probe_pins(rc5)),11)
        with self.assertRaises(ValueError):n.probe_pins("0.1.3-rc.6")
        pair=self.root/"pair";pair.mkdir()
        with zipfile.ZipFile(pair/n.ZIP,"w") as z:z.writestr("StreamerLifeTrue.exe",b"inert")
        with patch.object(n,"verify",return_value=dict(version=rc4,buildKind="development")):
            with self.assertRaises(ValueError):n.verify_development_pair(pair,SRC,rc5)
        with patch.object(n,"verify",return_value=dict(version=rc5,buildKind="development")):
            self.assertEqual(n.verify_development_pair(pair,SRC,rc5)["version"],rc5)
        self.receipt.write_text(json.dumps({**input_record(),"version":rc5,"probeBlobShas":n.probe_pins(rc5)}),encoding="utf-8")
        self.write_phase_fixture("brand",rc5)
        log=self.evidence/"brand-current-Player.log";good=log.read_text(encoding="utf-8")
        ready=next(line for line in good.splitlines() if line.startswith("STL_WIN32_IDENTITY_READY:"))
        with patch.dict(os.environ,env("brand",rc5),clear=True):
            for bad in (good.replace("version="+rc5,"version="+rc4),good.replace(ready+"\n","",1),
                        good.replace("<empty>","<null>",1),good.replace(ready,ready+"\n"+ready,1),
                        good.replace("STL_BOOTSTRAP_READY: real apartment, workstation, camera and game flow initialized.\n","")):
                log.write_text(bad,encoding="utf-8")
                with self.assertRaises(ValueError):n.complete("brand",self.receipt,self.evidence)
            log.write_text(good,encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):n.complete("brand",self.receipt,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"NativeStorageReceipt.json")["version"],rc5)

    def test_v14_finite_reviewed_target_exact_source_and_actual_marker(self):
        old="0.1.3-rc.5";new="0.1.4-rc.1"
        self.assertEqual(n.ordinary_game_version(old),"0.1.3")
        self.assertEqual(n.ordinary_game_version(new),"0.1.4")
        self.assertEqual(n.probe_pins(new),n.probe_pins(old))
        self.assertEqual(len(n.probe_pins(new)),11)
        for unknown in ("0.1.4","0.1.4-rc.2","0.1.5-rc.1",old.replace("rc.5","rc.6")):
            with self.assertRaises(ValueError):n.ordinary_game_version(unknown)
            with self.assertRaises(ValueError):n.probe_pins(unknown)
        pair=self.root/"pair";pair.mkdir()
        with zipfile.ZipFile(pair/n.ZIP,"w") as z:z.writestr("StreamerLifeTrue.exe",b"inert")
        with patch.object(n,"verify",return_value=dict(version=old,buildKind="development")):
            with self.assertRaises(ValueError):n.verify_development_pair(pair,SRC,new)
        with patch.object(n,"verify",return_value=dict(version=new,buildKind="development")):
            self.assertEqual(n.verify_development_pair(pair,SRC,new)["version"],new)
        self.receipt.write_text(json.dumps({**input_record(),"version":new,"probeBlobShas":n.probe_pins(new)}),encoding="utf-8")
        self.write_phase_fixture("brand",new)
        log=self.evidence/"brand-current-Player.log";correct=log.read_text(encoding="utf-8")
        with patch.dict(os.environ,env("brand",new),clear=True):
            log.write_text(correct.replace("version="+new,"version="+old),encoding="utf-8")
            with self.assertRaises(ValueError):n.complete("brand",self.receipt,self.evidence)
            log.write_text(correct,encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()):n.complete("brand",self.receipt,self.evidence)
        self.assertEqual(n.read_json(self.evidence/"NativeStorageReceipt.json")["version"],new)

if __name__=="__main__":
    print("Synthetic storage-evidence tests only; no actual Unity or Windows process is used here.", flush=True)
    unittest.main()
