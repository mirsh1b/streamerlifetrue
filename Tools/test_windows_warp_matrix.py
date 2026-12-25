"""Isolated synthetic fixtures exercise transport/provenance; never create a real native result."""
import copy
import hashlib
import io
import json
import re
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch
import zipfile
import zlib
import shutil

import windows_warp_evidence as w
import windows_warp_matrix as m
import verify_qualified_game_tree as g

SOURCE="a"*40;HEAD="b"*40;TREE="c"*40;DIGEST="d"*64
VERSION="0.1.3-rc.4"


def snapshot(kind="development"):
    return dict(schemaVersion=1,repo=w.REPO,workflowPath=w.WORKFLOW,workflowRunId=500,workflowRunAttempt=2,workflowSource=HEAD,
                route="development-matrix" if kind=="development" else "release-boot",buildRunId=400,buildRunAttempt=1,
                sourceCommit=SOURCE,sourceTreeSha=TREE,candidateArtifactId=600,candidateArtifactSha256="sha256:"+"e"*64,
                archiveSha256=DIGEST,archiveSizeBytes=130000000,version=VERSION if kind=="development" else "0.1.3",
                buildKind=kind,requireBootstrap=True)


def png(width=64,height=64):
    def chunk(k,data):
        raw=k+data;return struct.pack(">I",len(data))+raw+struct.pack(">I",zlib.crc32(raw)&0xffffffff)
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",width,height,8,2,0,0,0))+chunk(b"IDAT",zlib.compress((b"\0"+b"\x22\x44\x66"*width)*height))+chunk(b"IEND",b"")


def step(name):return dict(name=name,status="completed",conclusion="success")
def job(name,id,steps):return dict(name=name,id=id,status="completed",conclusion="success",steps=[step(n) for n in steps])
def job_rows():
    return [job("prepare",700,w.PREP_STEPS),job("consolidate-development",701,(w.CONSOLIDATE_STEP,w.CONSOLIDATE_UPLOAD)),
            *(job(w.phase_job(p),702+i,(w.PHASE_STEP,w.PHASE_STAMP,w.PHASE_UPLOAD)) for i,p in enumerate(w.PHASES)),
            dict(name="smoke",id=799,status="completed",conclusion="skipped",steps=[])]
def boot_jobs():
    return [job("prepare",700,w.PREP_STEPS),job("smoke",701,(w.SHIPPING_STEP,w.SHIPPING_STAMP,w.SHIPPING_UPLOAD))]
def artifact(id,name):
    return dict(id=id,name=name,digest="sha256:"+hashlib.sha256(name.encode()).hexdigest(),size_in_bytes=1024,expired=False,
                workflow_run=dict(id=500,head_sha=HEAD,head_branch="main"))
def wanted(phase):
    if phase=="apartment":return ["01-start-menu.png","02-career-entrance.png"]
    if phase=="desktop":
        core=["arena-probe.png","public-program-test-chart.png","team-practice.png","studio-glass-1280x720.png",
                "journal-glass-1280x720.png","match-hud-glass-1280x720.png"]
        direct=[f"layout-request-{resolution}-actual-1024x720-{scale}-{app}.png" for resolution in ("1280x720","1920x1080")
                 for scale in (100,115,130) for app in ("messenger","store")]
        glass=[f"layout-{app}-{scale}pct-glass-{resolution}.png" for app in ("messenger","store")
               for scale in (100,130) for resolution in ("1280x720","1920x1080")]
        return core+direct+glass
    return [n+"-actual-1024x720.png" for n in ("dorm-entry","comfort-entry","physical-1280x720","focus-1280x720")]+[
            "presenter-webcam-"+part+"-256x144.png" for part in ("primary","side","free")]


def bind(root,i):
    root.mkdir(parents=True,exist_ok=True)
    w.write_json(root/w.INPUT_NAME,i);w.write_json(root/w.RUNTIME_NAME,w.runtime_receipt(i))
    return w.sha(root/w.INPUT_NAME)

RENDER="Synthetic fixture only!\nInitialize engine version: 6000.7.1f1\nVersion: Direct3D 11.0 [level 11.1]\nRenderer: Microsoft Basic Render Driver\n"
def phase_fixture(root,phase,i,passed=True):
    h=bind(root,i);out=root/"RuntimeSmoke";d=out/(phase+"-evidence");d.mkdir(parents=True)
    names=wanted(phase)
    for n in names:
        actual=re.search(r"-actual-(\d+)x(\d+)",n)
        glass=re.search(r"-glass-(\d+)x(\d+)\.png$",n)
        size=tuple(map(int,(actual or glass).groups())) if actual or glass else (64,64)
        (d/n).write_bytes(png(*size))
    marker="STL_"+phase.upper()+"_PROBE_"+("PASS" if passed else "FAIL")
    (out/(phase+"-Player.log")).write_text(RENDER+marker+" synthetic\n")
    (out/"smoke.txt").write_text((f"{phase} PASS, {len(names)} actual Unity WARP PNG(s)." if passed else f"FAIL: {phase} synthetic negative")+"\n")
    if phase=="apartment":
        w.write_json(d/"capture.json",dict(status="captured",playerVersion=i["version"],unity="6000.7.1f1",softwareRendererReported=True,frames=names))
    elif phase=="desktop":(d/"desktop-probe.txt").write_text("PASS 1400 checks.\n" if passed else "FAIL after 1358: synthetic messenger failure\n")
    else:(d/"player-probe.txt").write_text("STL_PLAYER_PROBE_"+("PASS" if passed else "FAIL")+" checks=404\n")
    proof=w.phase_record(i,h,phase,"success" if passed else "failure",root);w.write_json(root/w.PHASE_NAME,proof)
    return proof


class MatrixFixture:
    def __init__(self,root,fail_phase=None,missing_phase=None,matrix_result="success"):
        self.root=root;self.i=snapshot();self.original=root/"original";self.original.mkdir()
        self.jobs=job_rows();self.artifacts={p:artifact(800+idx,w.PHASE_ARTIFACT+p) for idx,p in enumerate(w.PHASES)}
        self.witness=artifact(899,w.WITNESS);bind(self.original/"witness",self.i)
        self.phase_roots={}
        for p in w.PHASES:
            if p==missing_phase:del self.artifacts[p];continue
            self.phase_roots[p]=self.original/p
            phase_fixture(self.phase_roots[p],p,self.i,passed=(p!=fail_phase))
        if fail_phase:
            next(j for j in self.jobs if j["name"]==w.phase_job(fail_phase))["conclusion"]="failure"
        self.aggregate=root/"aggregate";self.result=matrix_result
    def consolidate(self):
        def selected(rows,name,run,source):
            assert run==500 and source==HEAD
            hits=[a for a in rows if a["name"]==name]
            if len(hits)!=1:raise ValueError("Missing synthetic artifact")
            return hits[0]
        def extracted(a,dest,allowed,max_bytes):
            source=self.original/"witness" if a["name"]==w.WITNESS else self.phase_roots[a["name"].removeprefix(w.PHASE_ARTIFACT)]
            shutil.copytree(source,dest)
            assert all(allowed(p.relative_to(dest).as_posix()) for p in dest.rglob("*") if p.is_file())
        with patch.object(m,"context",return_value=(500,2,HEAD)),patch.object(m,"jobs",return_value=self.jobs),patch.object(m,"artifacts",return_value=[self.witness,*self.artifacts.values()]),patch.object(m,"select_artifact",side_effect=selected),patch.object(m,"extract_outer",side_effect=extracted),patch.dict(m.os.environ,{"GITHUB_JOB":"consolidate-development"}),patch("builtins.print"):
            passed=m.consolidate(self.aggregate,self.result)
        self.input,self.runtime,self.h=w.read_binding(self.aggregate);self.proof=w.read_json(self.aggregate/w.MATRIX_NAME,1024*1024)
        return passed
    def check(self):w.checked_matrix(self.aggregate,self.input,self.h,self.proof,self.jobs,self.artifacts)


class MatrixChecks(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(prefix="stl-warp-synthetic-");self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
    def matrix(self,**kw):
        f=MatrixFixture(self.root,**kw);f.consolidate();return f
    def test_actual_protocol_three_distinct_synthetic_passes(self):
        f=self.matrix();self.assertTrue(f.proof["passed"]);f.check()
        self.assertIn("Development Player actual WARP scene/UI/world probes passed;",(f.aggregate/"RuntimeSmoke/smoke.txt").read_text())
    def test_native_desktop_failure_retains_successful_apartment_and_player(self):
        f=self.matrix(fail_phase="desktop",matrix_result="failure")
        self.assertFalse(f.proof["passed"])
        self.assertEqual([p["status"] for p in f.proof["phases"]],["PASS","FAIL","PASS"])
        self.assertTrue((f.aggregate/"RuntimeSmoke/desktop-Player.log").is_file())
        self.assertEqual(w.read_json(f.aggregate/w.phase_input_path("desktop")),f.i)
        self.assertTrue((f.aggregate/"RuntimeSmoke/player-evidence"/wanted("player")[0]).is_file())
        self.assertNotIn("scene/UI/world probes passed",(f.aggregate/"RuntimeSmoke/smoke.txt").read_text())
        with self.assertRaises(ValueError):f.check()
    def test_missing_phase_and_failed_dependency_never_green(self):
        f=self.matrix(missing_phase="player",matrix_result="failure")
        self.assertFalse(f.proof["passed"]);self.assertNotEqual(f.proof["phases"][-1]["status"],"PASS")
        self.assertTrue((f.aggregate/"RuntimeSmoke/apartment-Player.log").is_file())
        with self.assertRaises(ValueError):f.check()
    def test_even_all_files_pass_cannot_mask_failed_matrix_dependency(self):
        f=self.matrix(matrix_result="failure");self.assertTrue(all(p["status"]=="PASS" for p in f.proof["phases"]))
        self.assertFalse(f.proof["passed"]);self.assertNotIn("scene/UI/world probes passed",(f.aggregate/"RuntimeSmoke/smoke.txt").read_text())
    def test_mixed_source_archive_attempt_route_cannot_qualify(self):
        f=self.matrix()
        for key,value in (("sourceCommit","e"*40),("archiveSha256","0"*64),("workflowRunAttempt",9),("buildRunAttempt",2),
                          ("route","release-boot"),("buildKind","release")):
            original=f.input.copy();f.input[key]=value
            if key in ("buildRunAttempt","buildKind"):
                # Original run/input receipt association is also independently checked.
                b={"id":400,"run_attempt":1,"head_sha":SOURCE};r={"id":500,"run_attempt":2,"head_sha":HEAD}
                with self.assertRaises(ValueError):w.expect_binding(f.input,b,r,SOURCE,VERSION,DIGEST)
            else:
                with self.assertRaises(ValueError):f.check()
            f.input=original
        f.check()
    def test_duplicate_or_failed_job_cannot_mask_pass_receipt(self):
        f=self.matrix()
        for kind in ("same-phase","same-prepare","failed","step","missing","shipping"):
            original=copy.deepcopy(f.jobs)
            if kind=="same-phase":f.jobs[3]["id"]=f.jobs[2]["id"]
            elif kind=="same-prepare":f.jobs[1]["id"]=f.jobs[0]["id"]
            elif kind=="failed":f.jobs[3]["conclusion"]="failure"
            elif kind=="step":f.jobs[3]["steps"][0]["conclusion"]="skipped"
            elif kind=="missing":f.jobs.pop(3)
            else:f.jobs[-1]["conclusion"]="success"
            with self.assertRaises(ValueError):f.check()
            f.jobs=original
        f.check()
    def test_consolidated_phase_source_stamp_must_match_even_if_rehashed(self):
        f=self.matrix();name=w.phase_input_path("player");path=f.aggregate/name
        forged=dict(f.i,sourceCommit="f"*40)
        path.write_bytes(w.json_bytes(forged));f.proof["files"][name]=[path.stat().st_size,w.sha(path)]
        with self.assertRaisesRegex(ValueError,"phase stamp"):f.check()
    def test_modified_png_or_receipt_blocks_aggregate(self):
        f=self.matrix();pic=f.aggregate/"RuntimeSmoke/apartment-evidence/01-start-menu.png"
        pic.write_bytes(pic.read_bytes()+b"changed")
        with self.assertRaises(ValueError):f.check()
        pic.write_bytes(png());f.check()
        r=f.aggregate/w.phase_receipt_path("desktop");r.write_bytes(r.read_bytes()+b" ")
        with self.assertRaises(ValueError):f.check()
    def test_rehashed_fail_after_native_pass_is_not_pass(self):
        f=self.matrix();phase="player";log=f.aggregate/"RuntimeSmoke/player-Player.log"
        log.write_text(log.read_text()+"\nMissingReferenceException: late teardown\n")
        proof_path=f.aggregate/w.phase_receipt_path(phase)
        p=w.read_json(proof_path)
        p["files"]["RuntimeSmoke/player-Player.log"]=[log.stat().st_size,w.sha(log)]
        proof_path.write_bytes(w.json_bytes(p))
        f.proof["files"]["RuntimeSmoke/player-Player.log"]=[log.stat().st_size,w.sha(log)]
        f.proof["files"][w.phase_receipt_path(phase)]=[proof_path.stat().st_size,w.sha(proof_path)]
        f.proof["phases"][2]["phaseReceiptSha256"]=w.sha(proof_path)
        with self.assertRaises(ValueError):f.check()
    def test_skipped_and_missing_phase_even_when_receipt_claims_pass(self):
        f=self.matrix();f.proof["phases"][1]["status"]="MISSING"
        with self.assertRaises(ValueError):f.check()
        f.proof["phases"][1]["status"]="PASS";f.proof["phases"][1]["artifactId"]=f.proof["phases"][0]["artifactId"]
        f.proof["phases"][1]["artifactSha256"]=f.proof["phases"][0]["artifactSha256"]
        with self.assertRaises(ValueError):f.check()
    def test_old_version_requires_no_new_source_lock(self):
        self.assertEqual(g.source_lock("0.1.2"),g.LOCK)
        self.assertTrue(set(w.NEW_PATHS)<=set(g.source_lock("0.1.3")))
    def test_shipping_boot_separate_route_and_missing_bootstrap(self):
        i=snapshot("release");bound=self.root/"boot";h=bind(bound,i);out=bound/"RuntimeSmoke";out.mkdir()
        (out/"Player.log").write_text(RENDER+"STL_BOOTSTRAP_READY\n")
        (out/"smoke.txt").write_text("Runtime stayed alive after Unity 6000.7.1 actual D3D11 renderer and scene-load initialization on Windows WARP.\nSource: "+SOURCE+"\n")
        proof=w.boot_record(i,h,"success",bound)
        self.assertTrue(proof["passed"]);w.checked_boot(bound,i,h,proof);w.checked_shipping_jobs(boot_jobs())
        with self.assertRaises(ValueError):w.checked_shipping_jobs(job_rows())
        i["requireBootstrap"]=False
        with self.assertRaises(ValueError):w.validate_input(i)
        i["requireBootstrap"]=True;i["route"]="development-matrix"
        with self.assertRaises(ValueError):w.checked_boot(bound,i,h,proof)
        i["route"]="release-boot";(out/"Player.log").write_text(RENDER)
        self.assertFalse(w.boot_record(i,h,"success",bound)["passed"])
    def test_complete_png_crc_and_missing_required_capture(self):
        i=snapshot();root=self.root/"phase";phase_fixture(root,"apartment",i)
        h=w.sha(root/w.INPUT_NAME);pic=root/"RuntimeSmoke/apartment-evidence/02-career-entrance.png";pic.unlink()
        self.assertEqual(w.phase_record(i,h,"apartment","success",root)["status"],"FAIL")
        raw=bytearray(png());raw[-5]^=1;pic.write_bytes(raw)
        with self.assertRaises(ValueError):w.valid_png(pic)
    def test_real_prepare_entry_authenticates_build_attempt_and_outer_zip(self):
        from test_verify_release_pair import fixture
        pair=self.root/"build-pair";pair.mkdir()
        fixture(pair,"game",version=VERSION,buildKind="development",commit=SOURCE)
        mf=json.loads((pair/m.MAN).read_bytes());outer=io.BytesIO()
        with zipfile.ZipFile(outer,"w") as z:
            for n in (m.ZIP,m.MAN):z.writestr(n,(pair/n).read_bytes())
        binary=outer.getvalue();a=dict(id=600,name=w.CANDIDATE,digest="sha256:"+hashlib.sha256(binary).hexdigest(),size_in_bytes=len(binary),
            expired=False,workflow_run=dict(id=400,head_sha=SOURCE,head_branch="main"))
        build=dict(id=400,status="completed",conclusion="success",path=w.NATIVE,head_branch="main",head_repository={"full_name":w.REPO},
                   event="push",run_attempt=1,head_sha=SOURCE)
        def api(route):
            return {"actions/runs/400":build,"actions/artifacts/600":a}[route]
        def git(*args):
            return TREE if args[-1].endswith("^{tree}") else "f"*40
        def command(args,**kw):
            if args[:2]==["gh","api"]:
                self.assertEqual(args[2:5],["-H","Accept: application/vnd.github+json",f"repos/{w.REPO}/actions/artifacts/600/zip"])
                kw["stdout"].write(binary)
            else:self.assertEqual(args,["git","merge-base","--is-ancestor",SOURCE,HEAD])
        output=self.root/"outputs";output.touch()
        with patch.object(m,"context",return_value=(500,2,HEAD)),patch.object(m,"api",side_effect=api),patch.object(m,"jobs",return_value=[job("build",1,m.STEP_BUILD)]),patch.object(m,"artifacts",return_value=[a]),patch.object(m,"git",side_effect=git),patch.object(m.subprocess,"run",side_effect=command),patch.dict(m.os.environ,{"GITHUB_OUTPUT":str(output)}),patch("builtins.print"):
            out=self.root/"prepared";m.prepare(400,out)
            i,r,h=w.read_binding(out)
            self.assertEqual(i["archiveSha256"],mf["sha256"]);self.assertEqual(i["candidateArtifactSha256"],a["digest"])
            self.assertEqual(i["buildRunAttempt"],1);self.assertEqual(i["route"],"development-matrix")
            self.assertEqual((out/"RuntimePair"/m.ZIP).read_bytes(),(pair/m.ZIP).read_bytes())
            a["digest"]="sha256:"+"0"*64
            with self.assertRaisesRegex(ValueError,"outer artifact"):m.prepare(400,self.root/"wrong")
            self.assertFalse((self.root/"wrong"/w.INPUT_NAME).exists())
    def test_real_worker_entry_reverifies_inner_archive_and_kind(self):
        # Actual pack verifier over inert x64 headers, never executes a Player.
        from test_verify_release_pair import fixture
        root=self.root/"input";pair=root/"RuntimePair";pair.mkdir(parents=True)
        fixture(pair,"game",version=VERSION,buildKind="development",commit=SOURCE)
        manifest=json.loads((pair/m.MAN).read_bytes());i=snapshot()
        i["archiveSha256"]=manifest["sha256"];i["archiveSizeBytes"]=manifest["sizeBytes"];bind(root,i)
        env_file=self.root/"runner.env";env_file.touch()
        with patch.object(m,"context",return_value=(500,2,HEAD)),patch.dict(m.os.environ,{"RUNNER_OS":"Windows","GITHUB_JOB":"development","WARP_PHASE":"desktop","GITHUB_ENV":str(env_file)},clear=True),patch("builtins.print"):
            m.worker(root,self.root/"player",self.root/"phase","desktop")
            self.assertTrue((self.root/"player/StreamerLifeTrue.exe").is_file())
            self.assertEqual(w.read_binding(self.root/"phase")[0],i)
            self.assertIn("VERIFIED_BUILD_KIND=development",env_file.read_text())
            i["archiveSha256"]="0"*64
            (root/w.INPUT_NAME).write_bytes(w.json_bytes(i));(root/w.RUNTIME_NAME).write_bytes(w.json_bytes(w.runtime_receipt(i)))
            with self.assertRaises(ValueError):m.worker(root,self.root/"badplayer",self.root/"badphase","desktop")
            self.assertFalse((self.root/"badplayer").exists())
            with self.assertRaises(ValueError):m.worker(root,self.root/"wrongmode",self.root/"wrongphase","release")
    def test_release_gate_reads_each_actual_original_phase_again(self):
        f=self.matrix()
        build=dict(id=400,run_attempt=1,head_sha=SOURCE)
        smoke=dict(id=500,run_attempt=2,head_sha=HEAD)
        candidate=dict(id=600,name=w.CANDIDATE,digest=f.i["candidateArtifactSha256"],workflow_run=dict(id=400,head_sha=SOURCE,head_branch="main"))
        aggregate=artifact(900,w.ARTIFACT)
        rows=[aggregate,f.witness,*f.artifacts.values()]
        def select(items,name,run,source):
            matches=[a for a in items if a["name"]==name];assert len(matches)==1
            return matches[0]
        def extract(a,dest,allowed,max_bytes):
            if a["name"]==w.ARTIFACT:root=f.aggregate
            elif a["name"]==w.WITNESS:root=f.original/"witness"
            else:root=f.phase_roots[a["name"].removeprefix(w.PHASE_ARTIFACT)]
            shutil.copytree(root,dest)
        q=dict(schemaVersion=1,gameVersion="0.1.3",devSource=SOURCE,buildRun=400,warpRun=500)
        with patch.object(g,"api",return_value={"sha":SOURCE,"tree":{"sha":TREE}}),patch.object(m,"artifacts",side_effect=lambda run:[candidate] if run==400 else rows),patch.object(m,"jobs",side_effect=lambda run,attempt:[job("build",1,m.STEP_BUILD)] if run==400 else f.jobs),patch.object(m,"select_artifact",side_effect=select),patch.object(m,"extract_outer",side_effect=extract):
            r,i=g._new_evidence(build,smoke,SOURCE,"0.1.3","development",qual=q)
            self.assertEqual(r["archiveSha256"],DIGEST);self.assertEqual(i,f.i)
            # Keep the passing consolidated envelope intact, but mutate the
            # independently retrieved original phase. It must no longer qualify.
            other=f.phase_roots["desktop"]/w.PHASE_NAME
            other.write_bytes(other.read_bytes()+b" ")
            with self.assertRaisesRegex(ValueError,"actual original phase"):g._new_evidence(build,smoke,SOURCE,"0.1.3","development",qual=q)
    def test_layout_direct_wrong_actual_dimensions_or_missing_physical_capture(self):
        i=snapshot();root=self.root/"desktop";phase_fixture(root,"desktop",i)
        h=w.sha(root/w.INPUT_NAME);d=root/"RuntimeSmoke/desktop-evidence"
        direct=d/"layout-request-1280x720-actual-1024x720-100-messenger.png"
        direct.write_bytes(png(64,64))
        self.assertEqual(w.phase_record(i,h,"desktop","success",root)["status"],"FAIL")
        direct.write_bytes(png(1024,720));self.assertEqual(w.phase_record(i,h,"desktop","success",root)["status"],"PASS")
        (d/"layout-store-130pct-glass-1920x1080.png").unlink()
        self.assertEqual(w.phase_record(i,h,"desktop","success",root)["status"],"FAIL")
    def test_post013_requires_actual_installed_graphics_route_and_pngs(self):
        i=dict(snapshot(),version="0.1.4-rc.1");root=self.root/"desktop"
        # The same 0.1.3 fixture alone must not qualify a different future version.
        self.assertEqual(phase_fixture(root,"desktop",i)["status"],"FAIL")
        h=w.sha(root/w.INPUT_NAME);d=root/"RuntimeSmoke/desktop-evidence"
        report=d/"desktop-probe.txt";progress=d/"desktop-progress.txt";base=report.read_text()
        begin="PHASE BEGIN installed game graphics at frame 314\n";marker="PHASE PASS installed game graphics; 83 actual passed assertions.\n"
        rows=["GAME QUALITY starter: pc_starter, actual primary direct=true, actual desktop=1024x720, host reported VRAM=128, chosen=432, texture=768x432, cadence cap=30, successful allocations=1; not measured GPU performance.\n",
              "GAME QUALITY performance: pc_performance, actual primary direct=true, actual desktop=1024x720, host reported VRAM=128, chosen=720, texture=960x540, cadence cap=60, successful allocations=2; not measured GPU performance.\n",
              "GAME QUALITY downgraded: pc_starter, actual primary direct=true, actual desktop=1024x720, host reported VRAM=128, chosen=0, texture=768x432, cadence cap=30, successful allocations=3; not measured GPU performance.\n"]
        phase=begin+"PASS subphase synthetic actual route assertion\n"+"".join(rows)+marker
        def both(body):report.write_text(body+base);progress.write_text(body)
        both(phase)
        starter=d/"game-quality-starter.png";upgraded=d/"game-quality-upgraded.png"
        starter.write_bytes(png(768,432));upgraded.write_bytes(png(960,540))
        (root/"RuntimeSmoke/smoke.txt").write_text(f"desktop PASS, {len(wanted('desktop'))+2} actual Unity WARP PNG(s).\n")
        def result():return w.phase_record(i,h,"desktop","success",root)["status"]
        self.assertEqual(result(),"PASS")
        # Both durable and final logs can agree and still be invalid. In particular,
        # neither a sound-looking measurement outside the actual phase nor a filled
        # set of reversed metrics is evidence of the real ordered game route.
        for bad in (phase.replace(marker,""),phase.replace(begin,""),phase+begin,phase+marker,
                    phase.replace(rows[1],""),phase+rows[0],phase.replace("chosen=720","chosen=540"),
                    phase.replace("cadence cap=60","cadence cap=30"),phase.replace("allocations=2","allocations=1"),
                    phase.replace("texture=960x540","texture=1280x720"),phase.replace("pc_performance","pc_starter"),
                    phase.replace("actual primary direct=true","actual primary direct=false"),
                    phase.replace("actual primary direct=true, ",""),
                    begin+rows[1]+rows[0]+rows[2]+marker,begin+rows[0]+rows[2]+rows[1]+marker,
                    rows[0]+begin+rows[1]+rows[2]+marker,begin+rows[0]+rows[1]+marker+rows[2],
                    phase+"PHASE FAIL installed game graphics; 83 actual passed assertions.\n",
                    phase+"PHASE FAILURE installed game graphics after 83 passed assertions: synthetic\n"):
            both(bad);self.assertEqual(result(),"FAIL")
        both(phase);progress.write_text(phase.replace("frame 314","frame 315"));self.assertEqual(result(),"FAIL")
        both(phase);progress.write_text(phase.replace("subphase synthetic actual route assertion","mismatched actual assertion"));self.assertEqual(result(),"FAIL")
        both(phase);progress.unlink();self.assertEqual(result(),"FAIL")
        both(phase);upgraded.write_bytes(png(1280,720));self.assertEqual(result(),"FAIL")
        both(phase.replace(rows[1],rows[1].replace("VRAM=128","VRAM=2048").replace("texture=960x540","texture=1280x720")))
        self.assertEqual(result(),"PASS")
        starter.unlink();self.assertEqual(result(),"FAIL")

    def test_post013_requires_ordered_actual_premium_encoder_and_mount_journey(self):
        # This is only an inert synthetic fixture of the reviewed C# probe's
        # report contract, not a fabricated native success or measured FPS.
        i=dict(snapshot(),version="0.1.4-rc.1");root=self.root/"player"
        self.assertEqual(phase_fixture(root,"player",i)["status"],"FAIL")
        h=w.sha(root/w.INPUT_NAME);d=root/"RuntimeSmoke/player-evidence"
        report=d/"player-probe.txt";log=root/"RuntimeSmoke/player-Player.log"
        ultra=d/"presenter-webcam-premium-ultra-448x252.png";flagship=d/"presenter-webcam-premium-flagship-512x288.png"
        ultra.write_bytes(png(448,252));flagship.write_bytes(png(512,288))
        (root/"RuntimeSmoke/smoke.txt").write_text(f"player PASS, {len(wanted('player'))+2} actual Unity WARP PNG(s).\n")
        ray_names=("Анатомическая ось взгляда","StudioCrown","Neck","LeftArm","RightArm","LeftForeArm","RightForeArm","LeftHand","RightHand")
        def mount(support):return ["OK Cinema standing device follows real desk support: "+support,
            "OK fixed premium lens remains aimed at the same real seated framing after physical support registration",
            "OK actual imported monitor geometry available for Cinema ray checks",
            "OK Cinema centre ray does not cross any actual monitor triangle",
            *["OK Cinema physical sight reaches real "+key+" without the monitor shell" for key in ray_names],
            "OK Cinema evaluates actual seated anatomical landmarks"]
        def frame(label,dim,rate):return ["OK premium real fresh program texture and requested rate: "+label+" "+dim+" / "+str(rate),
            "OK visible Director reports the actual constrained output, not a claimed hardware FPS: "+label,
            "PREMIUM FRAME "+label+" actual="+dim+" requestedCap="+str(rate)]
        before=["OK both physical screens share the on-air room image: primary","OK both physical screens share the on-air room image: side",
                "OK both physical screens share the on-air room image: free","OK premium encoder uses only the disposable career",
                "OK premium encoder isolated balanced seed, not gameplay income","OK premium encoder actual paid and installed: camera_cinema",
                "OK premium encoder actual paid and installed: pc_studio_ultra","OK premium encoder actual paid and installed: pc_flagship",
                "OK select owned Ultra hardware before opening studio","OK installed Cinema has an actual fixed scene lens and seated public presenter"]
        end="PREMIUM ENCODER actual Texture and requested cap proved; WARP is not an achieved 27/30 FPS benchmark."
        first=frame("ultra","448x252",27);repeat=frame("ultra with requested 30","448x252",27)
        live=frame("flagship live","512x288",30);reduced=frame("flagship live reduced bitrate","362x204",30)
        correct=[*before,*mount("bare ash"),"OK wide desk mat is bought, carried and actually installed before premium lens inspection",
                 "OK changing physical support retains the installed Cinema device",*mount("wide cloth"),
                 "OK actual Director selects the new 27 preset",*first,"OK true program frame has a nonblank central subject area: premium-ultra",
                 "OK actual Director selects 30 and persisted selection is independent of device cap",*repeat,
                 "OK requested 30 does not rebuild unchanged Ultra camera output","OK owned Flagship reselect is free",
                 "OK upgraded PC does not move the physical Cinema lens","OK premium on-air host remains a real free broadcast",*live,
                 "OK true program frame has a nonblank central subject area: premium-flagship","OK real live bitrate control computes a smaller bounded texture",*reduced,
                 "OK both premium presets and bitrate changes preserve one live session and one settlement",end]
        def render(lines,count_delta=0):
            check_count=sum(x.startswith("OK ") for x in lines)
            report.write_text("\n".join([*lines,f"STL_PLAYER_PROBE_PASS checks={check_count}"])+"\n")
            log.write_text(RENDER+f"STL_PLAYER_PROBE_PASS checks={check_count+count_delta} output=synthetic-test-only\n")
        def result():return w.phase_record(i,h,"player","success",root)["status"]
        render(correct);self.assertEqual(result(),"PASS")
        # A failed scope, wrong cap/texture, absent genuine fresh frame, missing
        # settlement or duplicate marker cannot pass even with recomputed hashes.
        for missing in (before[0],before[3],before[5],before[-1],mount("bare ash")[0],mount("wide cloth")[0],
                        "OK changing physical support retains the installed Cinema device",first[0],first[1],repeat[-1],live[-1],reduced[-1],
                        "OK requested 30 does not rebuild unchanged Ultra camera output","OK premium on-air host remains a real free broadcast",
                        "OK true program frame has a nonblank central subject area: premium-flagship",
                        "OK both premium presets and bitrate changes preserve one live session and one settlement",end):
            with self.subTest(missing=missing):
                changed=correct.copy();changed.remove(missing);render(changed);self.assertEqual(result(),"FAIL")
        for old,new in ((first[-1],first[-1].replace("requestedCap=27","requestedCap=30")),(live[-1],live[-1].replace("512x288","448x252")),
                        (reduced[-1],reduced[-1].replace("362x204","512x288")),(end,end.replace("not an achieved","an achieved")),
                        (mount("bare ash")[3],"OK Cinema centre ray blocked")):
            changed=correct.copy();changed[changed.index(old)]=new;render(changed);self.assertEqual(result(),"FAIL")
        for extra in (first[-1],end,"POSE FAIL synthetic blocked anatomy",mount("bare ash")[4]):
            render([*correct,extra]);self.assertEqual(result(),"FAIL")
        # Wrong order, incomplete/anatomically inconsistent mount rays, source
        # mismatch at the actual final native assertion count, or mislabeled PNG.
        for a,b in ((first[-1],repeat[-1]),(before[5],before[7]),(mount("bare ash")[0],mount("wide cloth")[0])):
            changed=correct.copy();ia,ib=changed.index(a),changed.index(b);changed[ia],changed[ib]=changed[ib],changed[ia]
            render(changed);self.assertEqual(result(),"FAIL")
        changed=correct.copy();changed.remove(mount("bare ash")[4]);changed.remove(mount("bare ash")[5]);render(changed);self.assertEqual(result(),"FAIL")
        changed=correct.copy();changed.remove(mount("bare ash")[4]);render(changed);self.assertEqual(result(),"FAIL")
        render(correct,1);self.assertEqual(result(),"FAIL")
        render(correct);flagship.write_bytes(png(448,252));self.assertEqual(result(),"FAIL")
        flagship.write_bytes(png(512,288));ultra.unlink();self.assertEqual(result(),"FAIL")
        ultra.write_bytes(png(448,252));self.assertEqual(result(),"PASS")
        # Historical 0.1.3 still requires only its unchanged prior gameplay schema.
        historical=self.root/"historical";self.assertEqual(phase_fixture(historical,"player",snapshot())["status"],"PASS")

    def test_raw_outer_artifact_endpoint_negotiation_hash_and_paths(self):
        def run(entries,wrong=False):
            data=io.BytesIO()
            with zipfile.ZipFile(data,"w") as z:
                for n,v in entries.items():z.writestr(n,v)
            raw=data.getvalue();a={"id":999,"digest":"sha256:"+("0"*64 if wrong else hashlib.sha256(raw).hexdigest()),"size_in_bytes":len(raw)}
            def endpoint(args,stdout,**kw):
                self.assertEqual(args,["gh","api","-H","Accept: application/vnd.github+json",f"repos/{w.REPO}/actions/artifacts/999/zip"])
                stdout.write(raw)
            with tempfile.TemporaryDirectory(dir=self.root) as td,patch.object(m.subprocess,"run",side_effect=endpoint):
                m.extract_outer(a,Path(td)/"exact",lambda n:n==w.INPUT_NAME,131072)
        run({w.INPUT_NAME:b"synthetic"})
        with self.assertRaises(ValueError):run({w.INPUT_NAME:b"synthetic"},True)
        with self.assertRaises(ValueError):run({"../private.txt":b"synthetic"})
    def test_artifact_identity_wrong_run_source_or_duplicate(self):
        a=artifact(800,w.PHASE_ARTIFACT+"apartment")
        with patch.object(m,"api",return_value=a):
            self.assertEqual(m.select_artifact([a],a["name"],500,HEAD)["id"],800)
            for rows in ([a,a],[dict(a,workflow_run=dict(id=501,head_sha=HEAD,head_branch="main"))]):
                with self.assertRaises(ValueError):m.select_artifact(rows,a["name"],500,HEAD)


if __name__=="__main__":unittest.main()
