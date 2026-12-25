"""Synthetic unit/regression fixtures ONLY: no network, marker authorization, native execution or real saves."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import qualified_portable_game as p
import package_game_release as pack
import test_package_game_release as base_tests
import windows_game_identity as wi
from verify_release_pair import verify


SOURCE="a"*40
SHIP="b"*40
STORAGE_SOURCE="c"*40
ROOT_TREE="d"*40
BASE_QUAL={"schemaVersion":1,"gameVersion":"0.1.3","devSource":SOURCE,"buildRun":100,"warpRun":101}
def sha(data):return hashlib.sha256(data).hexdigest()
def as_bytes(value):return json.dumps(value,sort_keys=True).encode("utf-8")
def step(name):return {"name":name,"status":"completed","conclusion":"success"}
def job(name,ident,names):return {"name":name,"id":ident,"status":"completed","conclusion":"success","steps":[step(x) for x in names]}
def run(ident,attempt,path,source):
    return {"id":ident,"run_attempt":attempt,"path":path,"event":"workflow_dispatch","status":"completed","conclusion":"success",
            "head_branch":"main","head_repository":{"full_name":p.REPO},"head_sha":source}
def artifact(ident,run_id,source,name,digest):
    return {"id":ident,"name":name,"digest":digest,"expired":False,"size_in_bytes":1000000,"workflow_run":{"id":run_id,"head_sha":source,"head_branch":"main"}}
def paged(key,items):return {key:items,"total_count":len(items)}


class FakeProof:
    def __init__(self):
        self.record={"schemaVersion":1,"gameVersion":"0.1.3","developmentVersion":"0.1.3-rc.3","devSource":SOURCE,"sourceTreeSha":ROOT_TREE,
                     "buildRunId":100,"buildRunAttempt":2,"workflowRunId":102,"workflowRunAttempt":3,
                     "archiveSha256":"e"*64,"archiveSizeBytes":10000000,"candidateArtifactId":200,"candidateArtifactSha256":"sha256:"+"1"*64,"evidence":{}}
        paths=tuple(dict.fromkeys((*p.native.source_lock("0.1.3"),*p.STORAGE_LOCK)))
        hashes={x:hashlib.sha1(x.encode()).hexdigest() for x in paths}
        self.hashes={s:dict(hashes) for s in (SOURCE,SHIP,STORAGE_SOURCE)}
        self.view={}
        self.downloads=[]
        r=self.record
        self.build=run(100,2,p.native.NATIVE,SOURCE);self.storage=run(102,3,p.WORKFLOW,STORAGE_SOURCE)
        self.build_jobs=[job("build",1,("Build Windows Mono x64 with official Unity 6000.7.1f1 image",
            "Validate and package candidate build (not a release)","Verify the exact candidate ZIP against the shipping contract","Store candidate for manual Windows playtest"))]
        self.storage_jobs=[]
        self.candidate=artifact(200,100,SOURCE,p.CANDIDATE,r["candidateArtifactSha256"])
        self.storage_artifacts=[]
        for ix,(name,(native_step,prefix,marker,phases)) in enumerate(p.JOBS.items()):
            label="branded" if name=="brand" else "adjacent"
            self.storage_jobs.append(job(name,ix+2,(native_step,f"Create exact {label} native storage receipt",f"Retain {label} native storage receipt and actual phase evidence")))
            asset_name=f"portable-game-{name}-evidence"
            content={};rows=[];summary=[]
            for phase in phases:
                expected=marker+" "+phase
                report=prefix+"-"+phase+".txt";log=prefix+"-"+phase+"-Player.log"
                details=("actual company/product Streamer Life; version "+r["developmentVersion"] if name=="brand" else
                    "exact adjacent career, encoder, home, backup and mixer values. Ordinary career absent; legacy settings unchanged.")
                content[report]=(expected+" — "+details+"\n").encode()
                identity_line=("STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier=<empty>; configuredIdentifier=com.streamerlifetrue.game; "
                   "company=Streamer Life; product=Streamer Life; executable=StreamerLifeTrue.exe; data=StreamerLifeTrue_Data; version="+r["developmentVersion"])
                # Actual ordinary brand source calls Verify before world and
                # after bootstrap. Portable calls once before world.
                bootstrap="STL_BOOTSTRAP_READY: real apartment, workstation, camera and game flow initialized."
                content[log]=(identity_line+"\n"+bootstrap+"\n"+(identity_line+"\n" if name=="brand" else "")+expected+"\nSynthetic clean test log only\n").encode()
                summary.append(phase+(" actual Windows Player PASS" if name=="brand" else " native process: PASS"))
                rows.append({"name":phase,"marker":expected,"reportFile":report,"reportSha256":sha(content[report]),"logFile":log,"logSha256":sha(content[log])})
            summary_name=prefix+"-native-result.txt"
            final=("PASS: exact actual renamed Company/Product, candidate version and stable configured identifier/actual native Win32 layout; legacy and current career slots never mixed; verified 0.1.2 source-written v5 career upgraded in place with retained wallet and backup; recognized old settings retained. SHA "+SOURCE+". No GPU benchmark or automatic NVIDIA recognition." if name=="brand" else
                "PASS: two separate actual Unity Development Player processes used one adjacent Save; SHA "+SOURCE+". No shipping marker or GPU benchmark.")
            content[summary_name]=("\n".join([*summary,final])+"\n").encode()
            receipt={"schemaVersion":1,"repo":p.REPO,"workflowPath":p.WORKFLOW,"validationJob":name,"buildKind":"development",
                     "version":r["developmentVersion"],"sourceCommit":SOURCE,"probeBlobShas":{k:hashes[k] for k in p.probe_paths(r["developmentVersion"])},
                     "historicalFixture":p.HISTORICAL if name=="brand" else None,"shippingMarkerPresent":False,"passed":True,
                     "summaryFile":summary_name,"summarySha256":sha(content[summary_name]),"phases":rows}
            receipt.update({k:r[k] for k in ("workflowRunId","workflowRunAttempt","buildRunId","buildRunAttempt","sourceTreeSha",
                "archiveSha256","archiveSizeBytes","candidateArtifactId","candidateArtifactSha256")})
            content["NativeStorageReceipt.json"]=as_bytes(receipt)
            digest="sha256:"+str(ix+2)*64
            r["evidence"][name]={"artifactId":201+ix,"artifactSha256":digest,"receiptSha256":sha(content["NativeStorageReceipt.json"])}
            self.view[asset_name]=content
            self.storage_artifacts.append(artifact(201+ix,102,STORAGE_SOURCE,asset_name,digest))
        self.routes={"actions/runs/100":self.build,"actions/runs/102":self.storage,
            "actions/runs/100/attempts/2/jobs?per_page=100":paged("jobs",self.build_jobs),
            "actions/runs/102/attempts/3/jobs?per_page=100":paged("jobs",self.storage_jobs),
            "actions/runs/100/artifacts?per_page=100":paged("artifacts",[self.candidate]),
            "actions/runs/102/artifacts?per_page=100":paged("artifacts",self.storage_artifacts),
            "git/commits/"+SOURCE:{"sha":SOURCE,"tree":{"sha":ROOT_TREE}},
            **{f"actions/artifacts/{a['id']}":a for a in [self.candidate,*self.storage_artifacts]}}
    def api(self,route):return copy.deepcopy(self.routes[route])
    def trees(self,source,paths):return {path:self.hashes[source][path] for path in paths}
    def download(self,run_id,name,root,info):
        assert run_id==102
        self.downloads.append(name)
        root.mkdir()
        for k,v in self.view[name].items():(root/k).write_bytes(v)
    def alter_receipt(self,name,key,value):
        content=self.view["portable-game-"+name+"-evidence"]
        r=json.loads(content["NativeStorageReceipt.json"]);r[key]=value
        data=as_bytes(r);content["NativeStorageReceipt.json"]=data
        self.record["evidence"][name]["receiptSha256"]=sha(data)
    def check(self):p.prove(self.record,BASE_QUAL,SHIP,"0.1.3",self)


class GateTests(unittest.TestCase):
    def test_two_exact_native_fixtures(self):
        f=FakeProof();f.check()
        self.assertEqual(f.downloads,["portable-game-brand-evidence","portable-game-adjacent-evidence"])
    def test_no_candidate_unrelated_version_or_shared_artifact(self):
        for edit in ({"developmentVersion":"0.1.2-rc.2"},{"developmentVersion":"0.1.3-rc.2"},{"gameVersion":"0.1.2"},{"schemaVersion":True},{"buildRunAttempt":True},
                     {"evidence":{"brand":{"artifactId":201,"artifactSha256":"sha256:"+"2"*64,"receiptSha256":"a"*64}}}):
            f=FakeProof();f.record.update(edit)
            with self.assertRaises(ValueError):f.check()
            self.assertEqual(f.downloads,[])
        f=FakeProof();f.record["evidence"]["brand"]["artifactId"]=202
        with self.assertRaises(ValueError):f.check()
    def test_mismatched_normal_gameplay_qualification(self):
        f=FakeProof()
        for qual in (dict(BASE_QUAL,devSource=SHIP),dict(BASE_QUAL,buildRun=999)):
            with self.assertRaises(ValueError):p.prove(f.record,qual,SHIP,"0.1.3",f)
    def test_reject_untrusted_or_stale_native_runner(self):
        for attr,ed in (("build",{"run_attempt":1}),("storage",{"head_branch":"feature"}),("storage",{"conclusion":"failure"}),
                        ("storage",{"head_repository":{"full_name":"other/repo"}}),("build",{"head_sha":SHIP}),("storage",{"event":"pull_request"})):
            f=FakeProof();getattr(f,attr).update(ed)
            with self.assertRaises(ValueError):f.check()
    def test_reject_incomplete_actual_phase_step_or_same_job(self):
        f=FakeProof();f.storage_jobs[0]["steps"][0]["conclusion"]="skipped"
        with self.assertRaises(ValueError):f.check()
        f=FakeProof();f.storage_jobs[1]["id"]=f.storage_jobs[0]["id"]
        with self.assertRaises(ValueError):f.check()
        f=FakeProof();f.storage_jobs[0]["steps"][-1]["conclusion"]="failure"
        with self.assertRaises(ValueError):f.check()
    def test_changed_tree_or_probe_blobs_fails_before_download(self):
        for source,path in ((SHIP,"Assets"),(SHIP,p.native.NATIVE),(STORAGE_SOURCE,p.WORKFLOW),(STORAGE_SOURCE,p.PROBE_PATHS[0])):
            f=FakeProof();f.hashes[source][path]="0"*40
            with self.assertRaises(ValueError):f.check()
            self.assertEqual(f.downloads,[])
        f=FakeProof();f.routes["git/commits/"+SOURCE]["tree"]["sha"]="0"*40
        with self.assertRaises(ValueError):f.check()
    def test_reject_changed_artifact_or_ambiguous_name(self):
        for key,value in (("expired",True),("digest","sha256:"+"z"*64),("workflow_run",{"id":999})):
            f=FakeProof();f.candidate[key]=value
            with self.assertRaises(ValueError):f.check()
        f=FakeProof();f.routes["actions/runs/102/artifacts?per_page=100"]["artifacts"].append(copy.deepcopy(f.storage_artifacts[0]))
        f.routes["actions/runs/102/artifacts?per_page=100"]["total_count"]+=1
        with self.assertRaises(ValueError):f.check()
    def test_reject_mutated_receipt_even_with_new_pinned_receipt_digest(self):
        for key,value in (("sourceCommit",SHIP),("buildKind","release"),("archiveSha256","0"*64),("shippingMarkerPresent",True),
                          ("passed",False),("probeBlobShas",{}),("historicalFixture",None),("validationJob","adjacent"),("schemaVersion",True)):
            f=FakeProof();f.alter_receipt("brand",key,value)
            with self.assertRaises(ValueError):f.check()
        f=FakeProof();f.alter_receipt("adjacent","historicalFixture",p.HISTORICAL)
        with self.assertRaises(ValueError):f.check()
    def test_reject_malformed_file_set_or_edited_log(self):
        for extra in ("career.json","../outside.txt"):
            f=FakeProof()
            if extra=="../outside.txt":
                content=f.view["portable-game-brand-evidence"];r=json.loads(content["NativeStorageReceipt.json"]);r["phases"][0]["logFile"]=extra
                f.alter_receipt("brand","phases",r["phases"])
            else:
                f.view["portable-game-brand-evidence"][extra]=b"synthetic only"
            with self.assertRaises(ValueError):f.check()
        f=FakeProof();f.view["portable-game-adjacent-evidence"]["portable-read-Player.log"]+=b"changed"
        with self.assertRaises(ValueError):f.check()
    def test_exception_after_pass_with_updated_hash_still_fails(self):
        f=FakeProof();content=f.view["portable-game-adjacent-evidence"];r=json.loads(content["NativeStorageReceipt.json"])
        content["portable-read-Player.log"]+=b"\nNullReferenceException: synthetic exception\n";r["phases"][1]["logSha256"]=sha(content["portable-read-Player.log"])
        f.alter_receipt("adjacent","phases",r["phases"])
        with self.assertRaises(ValueError):f.check()
    def test_version_specific_identity_marker_must_be_real_and_before_pass(self):
        for transform in (
            lambda text:text.replace(b"<empty>",b"com.streamerlifetrue.game"),
            lambda text:text.replace(b"configuredIdentifier=com.streamerlifetrue.game",b"configuredIdentifier=com.other.game"),
            lambda text:text.replace(b"version=0.1.3-rc.3",b"version=0.1.3-rc.2"),
            lambda text:b"\n".join(text.split(b"\n")[1:]),
            lambda text:b"\n".join([text.split(b"\n")[1],text.split(b"\n")[0],*text.split(b"\n")[2:]]),
            lambda text:text+text.split(b"\n")[0]+b"\n"):
            f=FakeProof();content=f.view["portable-game-brand-evidence"];r=json.loads(content["NativeStorageReceipt.json"])
            path="brand-legacy-Player.log";content[path]=transform(content[path])
            r["phases"][0]["logSha256"]=sha(content[path]);f.alter_receipt("brand","phases",r["phases"])
            with self.assertRaisesRegex(ValueError,"Win32 identity"):f.check()
        f=FakeProof();content=f.view["portable-game-adjacent-evidence"];r=json.loads(content["NativeStorageReceipt.json"])
        path="portable-read-Player.log";content[path]=content[path].replace(b"<empty>",b"<null>")
        r["phases"][1]["logSha256"]=sha(content[path]);f.alter_receipt("adjacent","phases",r["phases"]);f.check()
    def test_exact_source_order_and_route_marker_counts(self):
        # The second ordinary identity check is necessary, not just allowed.
        # The independently verified adjacent route must still have exactly one.
        mutations=(
            ("brand",lambda x:x.replace(x.splitlines()[0]+b"\n",b"",1)),
            ("brand",lambda x:x.replace(b"<empty>",b"<null>",1)),
            ("brand",lambda x:x.replace(x.splitlines()[1]+b"\n",b"",1)),
            ("brand",lambda x:x.replace(x.splitlines()[1]+b"\n",b"",1)+x.splitlines()[1]+b"\n"),
            ("brand",lambda x:x.replace(x.splitlines()[1]+b"\n",x.splitlines()[1]+b"\n"+x.splitlines()[1]+b"\n",1)),
            ("brand",lambda x:x+x.splitlines()[0]+b"\n"),
            ("brand",lambda x:x+b"STL_WIN32_IDENTITY_OBSERVED: effectiveApplicationIdentifier='other'\n"),
            ("brand",lambda x:x+b"STL_PORTABLE_CAREER_PASS write\n"),
            ("brand",lambda x:x+x.splitlines()[3]+b"\n"),
            ("adjacent",lambda x:x.replace(x.splitlines()[1]+b"\n",x.splitlines()[1]+b"\n"+x.splitlines()[0]+b"\n",1)),
            ("adjacent",lambda x:x.replace(x.splitlines()[0]+b"\n",b"",1)),
            ("adjacent",lambda x:x.replace(x.splitlines()[1]+b"\n",b"",1)),
            ("adjacent",lambda x:x+b"STL_BRAND_STORAGE_PASS legacy\n"),
        )
        for kind,change in mutations:
            with self.subTest(kind=kind,mutator=mutations.index((kind,change))):
                f=FakeProof();content=f.view["portable-game-"+kind+"-evidence"];r=json.loads(content["NativeStorageReceipt.json"])
                path=r["phases"][0]["logFile"];content[path]=change(content[path]);r["phases"][0]["logSha256"]=sha(content[path])
                f.alter_receipt(kind,"phases",r["phases"])
                with self.assertRaises(ValueError):f.check()
    def test_actual_outer_zip_reader_binds_service_digest_and_paths(self):
        f=FakeProof();name="portable-game-brand-evidence"
        def run_with(entries,wrong_digest=False):
            import io
            data=io.BytesIO()
            with zipfile.ZipFile(data,"w") as z:
                for n,v in entries.items():z.writestr(n,v)
            payload=data.getvalue()
            info=dict(f.storage_artifacts[0],size_in_bytes=len(payload),digest="sha256:"+("0"*64 if wrong_digest else sha(payload)))
            def actual_endpoint(args, stdout, **kwargs):
                # GitHub Actions rejected octet-stream negotiation, even though
                # a successful endpoint redirects to actual binary ZIP bytes.
                self.assertEqual(args,["gh","api","-H","Accept: application/vnd.github+json",
                    f"repos/{p.REPO}/actions/artifacts/{info['id']}/zip"])
                self.assertTrue(kwargs.get("check"))
                stdout.write(payload)
            with tempfile.TemporaryDirectory() as td,patch.object(p.subprocess,"run",side_effect=actual_endpoint):
                root=Path(td)/"evidence"
                p.GithubProof().download(102,name,root,info)
                self.assertEqual({x.name:x.read_bytes() for x in root.iterdir()},entries)
        run_with(f.view[name])
        with self.assertRaises(ValueError):run_with(f.view[name],wrong_digest=True)
        entries=dict(f.view[name]);entries["../outside.txt"]=entries.pop("brand-legacy.txt")
        with self.assertRaises(ValueError):run_with(entries)
    def test_ordinary_warp_must_bind_same_exact_development_zip(self):
        f=FakeProof()
        expected={"archiveSha256":f.record["archiveSha256"],"version":f.record["developmentVersion"],
                  "sourceCommit":SOURCE,"buildRunId":"100"}
        with patch.object(p,"record_at",side_effect=lambda source,path: f.record if path.startswith(p.RECORD) else BASE_QUAL), \
             patch.object(p,"GithubProof",return_value=f),patch.dict(p.os.environ,{"GITHUB_ACTIONS":"true","GITHUB_REPOSITORY":p.REPO,"GITHUB_REF":"refs/heads/main"},clear=True):
            with patch.object(p.native,"verify_source",return_value=expected),patch("builtins.print"):
                self.assertTrue(p.authorized("0.1.3",SHIP,required=True))
            with patch.object(p.native,"verify_source",return_value=dict(expected,archiveSha256="0"*64)):
                with self.assertRaises(ValueError):p.authorized("0.1.3",SHIP,required=True)
    def test_explicit_null_record_is_not_absence(self):
        relative=p.RECORD+"0.1.3.json"
        with patch.object(p.subprocess,"check_output",side_effect=[SHIP+"\n","100644 blob "+"f"*40+"\t"+relative+"\n",b"null"]):
            with self.assertRaises(ValueError):p.record_at(SHIP,relative)
        with patch.object(p.subprocess,"check_output",side_effect=[SHIP+"\n",""]):
            self.assertIsNone(p.record_at(SHIP,relative))
    def test_default_and_development_never_claim_marker(self):
        with patch.object(p,"record_at",return_value=None) as rec:
            self.assertFalse(p.authorized("0.1.2",SHIP));self.assertFalse(p.authorized("0.1.3-rc.2",SHIP,True))
            rec.assert_not_called()
            self.assertFalse(p.authorized("0.1.3",SHIP));rec.assert_called_once()
            with self.assertRaises(ValueError):p.authorized("0.1.3",SHIP,required=True)
        with patch.object(p,"record_at",return_value=FakeProof().record),patch.dict(p.os.environ,{},clear=True):
            with self.assertRaises(ValueError):p.authorized("0.1.3",SHIP,required=True)


class MarkerPackaging(base_tests.PackagingChecks):
    def fake_generated_identity(self,version,dev=False):
        record=self.source/wi.RECORD
        app_info=self.source/wi.APP_INFO
        for q in (record,app_info):
            if q.exists():q.unlink()
        if wi.required(version):
            record.write_bytes(wi.expected_bytes(version,"development" if dev else "release"))
            app_info.write_bytes(wi.APP_BYTES)
    def test_ordinary_and_dev_outputs_unmarked(self):
        for i,(version,dev) in enumerate((("0.1.2",False),("0.1.3",False),("0.1.3-rc.2",True),("0.1.3-rc.3",True))):
            dest=self.root/f"no-marker-{i}"
            self.fake_generated_identity(version,dev)
            manifest=pack.make_release(self.source,dest,version,SHIP,dev)
            self.assertNotIn("portableSave",manifest)
            with zipfile.ZipFile(dest/pack.ARCHIVE) as z:self.assertNotIn(p.MARKER,z.namelist())
            verify("game",dest,SHIP,allow_development=dev,expect_portable=False)
    def test_new_dev_and_ordinary_require_actual_generated_identity(self):
        for i,(version,dev) in enumerate((("0.1.3",False),("0.1.3-rc.3",True),("0.1.4-rc.1",True))):
            with self.assertRaisesRegex(ValueError,"Missing actual Unity-generated"):
                pack.make_release(self.source,self.root/f"absent-{i}",version,SHIP,dev)
            self.assertFalse((self.source/wi.RECORD).exists())
        self.assertFalse(wi.required("0.1.2"));self.assertFalse(wi.required("0.1.3-rc.2"))
    def test_new_identity_exact_record_and_app_info_binding(self):
        self.fake_generated_identity("0.1.3")
        record=self.source/wi.RECORD;app_info=self.source/wi.APP_INFO
        original=record.read_bytes()
        for i,changed in enumerate([original.replace(b"version=0.1.3",b"version=0.1.2"),
            original.replace(b"buildKind=Release",b"buildKind=Development"),
            original.replace(b"configuredIdentifier=com.streamerlifetrue.game",b"configuredIdentifier=com.other.game"),
            original.replace(b"executable=StreamerLifeTrue.exe",b"executable=other.exe"),
            original.replace(b"platform=StandaloneWindows64",b"platform=StandaloneLinux64"),
            original.replace(b"company=Streamer Life",b"company=Other"),
            original+b"extra=invalid\n",original.replace(b"\n",b"\r\n")]):
            record.write_bytes(changed)
            with self.assertRaises(ValueError):pack.make_release(self.source,self.root/f"wrong-record-{i}","0.1.3",SHIP)
        record.write_bytes(original);app_info.write_bytes(b"Streamer Life True\nStreamer Life True")
        with self.assertRaisesRegex(ValueError,"app.info"):pack.make_release(self.source,self.root/"wrong-app","0.1.3",SHIP)
        app_info.write_bytes(wi.APP_BYTES.replace(b"\n",b"\r\n"))
        good=self.root/"normalized-crlf-app"
        pack.make_release(self.source,good,"0.1.3",SHIP)
        verify("game",good,SHIP)
    def test_new_archive_rejects_mismatched_identity_even_with_rehashed_manifest(self):
        self.fake_generated_identity("0.1.3-rc.3",True)
        source_pair=self.root/"new-dev"
        pack.make_release(self.source,source_pair,"0.1.3-rc.3",SHIP,True)
        verify("game",source_pair,SHIP,allow_development=True,expect_portable=False)
        with zipfile.ZipFile(source_pair/pack.ARCHIVE) as z: files={n:z.read(n) for n in z.namelist()}
        manifest=json.loads((source_pair/pack.MANIFEST).read_bytes())
        wrongs=[{k:v for k,v in files.items() if k!=wi.RECORD},
                {**files,wi.RECORD:wi.expected_bytes("0.1.3-rc.2","development")},
                {**files,wi.RECORD:wi.expected_bytes("0.1.3-rc.3","release")},
                {**files,wi.APP_INFO:b"Other company\nOther product"},
                {**files,"bad/streamer-windows-identity-v1.txt":files[wi.RECORD]},
                {**{k:v for k,v in files.items() if k!=wi.RECORD},wi.RECORD.upper():files[wi.RECORD]}]
        for i,data in enumerate(wrongs):
            root=self.root/f"bad-identity-zip-{i}";root.mkdir()
            with zipfile.ZipFile(root/pack.ARCHIVE,"w") as z:
                for k,v in data.items():z.writestr(k,v)
            raw=(root/pack.ARCHIVE).read_bytes()
            (root/pack.MANIFEST).write_bytes(as_bytes({**manifest,"sizeBytes":len(raw),"sha256":sha(raw)}))
            with self.assertRaises(ValueError):verify("game",root,SHIP,allow_development=True)
    def test_marker_option_requires_read_only_native_authority(self):
        with patch.object(p,"record_at",return_value=None):
            for version,dev in (("0.1.2",False),("0.1.3",False),("0.1.3-rc.2",True)):
                with self.assertRaises(ValueError):pack.make_release(self.source,self.root/"not-made",version,SHIP,dev,portable_save=True)
            self.assertFalse((self.root/"not-made").exists())
    def test_accidental_marker_in_raw_build_never_copied(self):
        self.fake_generated_identity("0.1.3")
        (self.source/p.MARKER.upper()).write_bytes(p.MARKER_BYTES)
        with self.assertRaises(ValueError):pack.make_release(self.source,self.root/"not-made","0.1.3",SHIP)
        with patch.object(p,"authorized",return_value=True):
            with self.assertRaises(ValueError):pack.make_release(self.source,self.root/"also-not-made","0.1.3",SHIP,portable_save=True)
    def test_personal_portable_files_never_pack_even_with_test_authorization(self):
        self.fake_generated_identity("0.1.3")
        with patch.object(p,"authorized",return_value=True):
            for name in ("Presenter.studioactor","arthas.zip","settings.json"):
                path=self.source/name;path.write_bytes(b"synthetic only")
                with self.assertRaises(ValueError):pack.make_release(self.source,self.root/"not-made","0.1.3",SHIP,portable_save=True)
                path.unlink()
    def test_verified_marker_only_in_zip_fixture(self):
        dest=self.root/"marked-fixture"
        self.fake_generated_identity("0.1.3")
        # Only a test double proving package byte layout. This cannot authorize
        # any real build; the actual gate's tested use depends on immutable remote evidence.
        with patch.object(p,"authorized",return_value=True) as approved:
            manifest=pack.make_release(self.source,dest,"0.1.3",SHIP,portable_save=True)
            approved.assert_called_once_with("0.1.3",SHIP,False,required=True)
        self.assertIs(manifest.get("portableSave"),True)
        self.assertFalse((self.source/p.MARKER).exists())
        with zipfile.ZipFile(dest/pack.ARCHIVE) as z:self.assertEqual(z.read(p.MARKER),p.MARKER_BYTES)
        verify("game",dest,SHIP,expect_portable=True)
        with self.assertRaises(ValueError):verify("game",dest,SHIP,expect_portable=False)
    def test_marker_bytes_and_claim_must_both_match_version_and_root(self):
        original=self.root/"original"
        self.fake_generated_identity("0.1.3")
        pack.make_release(self.source,original,"0.1.3",SHIP)
        manifest=json.loads((original/pack.MANIFEST).read_bytes())
        with zipfile.ZipFile(original/pack.ARCHIVE) as z:files={n:z.read(n) for n in z.namelist()}
        improper=[(p.MARKER,p.MARKER_BYTES,{}),(p.MARKER,b"wrong",{"portableSave":True}),
          ("some/"+p.MARKER,p.MARKER_BYTES,{"portableSave":True}),(p.MARKER.upper(),p.MARKER_BYTES,{"portableSave":True}),
          (p.MARKER,p.MARKER_BYTES,{"portableSave":True,"version":"0.1.2"}),
          (p.MARKER,p.MARKER_BYTES,{"portableSave":True,"buildKind":"development"}),
          (p.MARKER,p.MARKER_BYTES,{"portableSave":False}),(None,None,{"portableSave":True})]
        for i,(name,data,edit) in enumerate(improper):
            root=self.root/f"bad-{i}";root.mkdir()
            with zipfile.ZipFile(root/pack.ARCHIVE,"w") as z:
                for n,v in files.items():z.writestr(n,v)
                if name:z.writestr(name,data)
            raw=(root/pack.ARCHIVE).read_bytes()
            (root/pack.MANIFEST).write_bytes(as_bytes({**manifest,**edit,"sizeBytes":len(raw),"sha256":sha(raw)}))
            with self.assertRaises(ValueError):verify("game",root,SHIP,allow_development=True)


if __name__=="__main__":unittest.main()
