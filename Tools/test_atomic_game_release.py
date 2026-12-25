"""Offline regression for the exact draft-only release lifecycle.

All bytes are synthetic inert fixtures, all remote operations are in an injected
in-memory gateway, and all filesystem operations are in a TemporaryDirectory.
No GH token, real release, network, git tag, or Unity license is accessed.
"""
import base64
import copy
import hashlib
import io
from datetime import datetime, timezone
from email.message import Message
from email.utils import format_datetime
from pathlib import Path
import struct
import tempfile
from types import SimpleNamespace
import unittest
import urllib.error
from unittest.mock import patch
import zipfile

import atomic_game_release as a
import windows_game_identity as wi

SOURCE = "1"*40
OTHER_SOURCE = "2"*40
def inert_pe():
    """Only header bytes to exercise package validation; never executed."""
    b=bytearray(256);b[:2]=b"MZ";struct.pack_into("<I",b,0x3c,64)
    # Python literals: PE + NULs + little endian AMD64 machine.
    b[64:70]=bytes([80,69,0,0,0x64,0x86])
    b[88:90]=bytes([0x0b,0x02]);return bytes(b)

def sha_bytes(data):return hashlib.sha256(data).hexdigest()

def make_pair(path,version,source,items):
    path.mkdir()
    with zipfile.ZipFile(path/a.ZIP,"w",compression=zipfile.ZIP_STORED) as z:
        for n,v in sorted(items.items()):z.writestr(n,v)
    z=path/a.ZIP;digest=a.sha(z)
    manifest={"schemaVersion":1,"repo":a.REPO,"version":version,"commit":source,
        "buildKind":"release","archive":a.ZIP,"entryPoint":"StreamerLifeTrue.exe",
        "builtUtc":"2026-12-24T00:00:00Z","sizeBytes":z.stat().st_size,"sha256":digest}
    (path/a.MAN).write_bytes(a.json_bytes(manifest))
    return digest

class FakeGateway:
    def __init__(self,base):
        self.base_path=base;self.base={"tag":a.BASE_TAG,"commit":a.BASE_COMMIT,"id":7,
            "assets":{n:[10+i,*a.file_binding(base/n)] for i,n in enumerate(a.MANDATORY)}}
        self.current_tag=None;self.release=None;self.remote_data={};self.events=[]
        self.signal={"schemaVersion":1,"repo":a.REPO,"launcherTag":"launcher-1.2.0","gameTag":a.BASE_TAG}
        self.fail_upload=None;self.corrupt_download=None;self.leak_draft=False;self.leak_list=False
        self.cas_races=0;self.tag_ensure_error=None;self.base_change=False
        self.tag_lag=0;self.list_lag=0;self.tag_conflict=None;self.list_conflict=None
        self.anonymous_error=None;self.visibility_waits=[]
    def e(self,*parts):self.events.append(parts)
    def obtain_base(self,path):
        self.e("obtain_base");path.mkdir()
        for n in a.MANDATORY:(path/n).write_bytes((self.base_path/n).read_bytes())
        return copy.deepcopy(self.base)
    def base_snapshot(self):
        self.e("snapshot_base");d=copy.deepcopy(self.base)
        if self.base_change:d["id"]=999
        return d
    def tag_commit(self,tag):
        assert tag==a.TARGET_TAG;self.e("tag_read");return self.current_tag
    def ensure_tag(self,source):
        self.e("ensure_tag")
        if self.tag_ensure_error:raise self.tag_ensure_error
        if self.current_tag not in (None,source):raise AssertionError("would overwrite an unrelated tag")
        self.current_tag=source
    def find_release(self,tag):
        assert tag==a.TARGET_TAG;self.e("find_release");return copy.deepcopy(self.release)
    def create_draft(self,source,marker):
        self.e("create_draft")
        if self.release is not None:raise AssertionError("attempted second release")
        self.release={"tag_name":a.TARGET_TAG,"id":101,"draft":True,"prerelease":False,
            "target_commitish":source,"body":marker,"assets":[]}
        return copy.deepcopy(self.release)
    def release_by_id(self,i):
        assert self.release["id"]==i;self.e("release_read",i);return copy.deepcopy(self.release)
    def upload(self,i,path):
        assert i==self.release["id"] and self.release["draft"], "attempt to populate a public release"
        n=path.name;self.e("upload_attempt",n)
        if self.fail_upload==n:raise OSError("synthetic upload interruption")
        assert n not in self.remote_data,"existing remote asset clobbered"
        data=path.read_bytes();self.remote_data[n]=data
        asset={"name":n,"id":200+len(self.remote_data),"state":"uploaded","size":len(data),"digest":"sha256:"+sha_bytes(data)}
        self.release["assets"].append(asset);self.e("upload_ok",n);return copy.deepcopy(asset)
    def promote(self,i):
        assert i==self.release["id"] and self.release["draft"]
        self.e("promote",tuple(x["name"] for x in self.release["assets"]))
        self.release["draft"]=False;return copy.deepcopy(self.release)
    def anonymous_tag(self,tag):
        assert tag==a.TARGET_TAG;self.e("anonymous_tag")
        if self.anonymous_error:raise self.anonymous_error
        if self.release and not self.release["draft"]:
            if self.tag_lag:
                self.tag_lag-=1
                return None
            published=copy.deepcopy(self.release)
            return self.tag_conflict(published) if self.tag_conflict else published
        if self.release and self.leak_draft:return copy.deepcopy(self.release)
        return None
    def anonymous_list(self):
        self.e("anonymous_list");lst=[{"id":7,"tag_name":a.BASE_TAG}]
        if self.release and not self.release["draft"]:
            if self.list_lag:
                self.list_lag-=1
            else:
                published=copy.deepcopy(self.release)
                lst.append(self.list_conflict(published) if self.list_conflict else published)
        elif self.release and (self.leak_draft or self.leak_list):
            lst.append(copy.deepcopy(self.release))
        return lst
    def visibility_sleep(self,delay):self.visibility_waits.append(delay);self.e("visibility_wait",delay)
    def public_asset_hash(self,tag,name,expected):
        assert tag==a.TARGET_TAG and not self.release["draft"],"reading draft as public"
        self.e("public_bytes",name);v=self.remote_data[name]
        if self.corrupt_download==name:v+=b"unexpected"
        return [len(v),"sha256:"+sha_bytes(v)]
    def read_signal(self):
        self.e("read_signal");raw=a.json_bytes(self.signal)
        return {"type":"file","encoding":"base64","sha":hashlib.sha1(raw).hexdigest(),
                "content":base64.b64encode(raw).decode("ascii")}
    def cas_signal(self,old_sha,document):
        self.e("cas_signal",copy.deepcopy(document))
        assert self.release and not self.release["draft"],"signal before public release"
        if self.cas_races:
            self.cas_races-=1;self.signal["launcherTag"]="launcher-1.2.1";return False
        if hashlib.sha1(a.json_bytes(self.signal)).hexdigest()!=old_sha:return False
        self.signal=copy.deepcopy(document);return True

class AtomicReleaseTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(prefix="stl-mock-release-")
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name);self.base=self.root/"base";self.pair=self.root/"pair";self.out=self.root/"plan"
        common={"StreamerLifeTrue.exe":inert_pe(),"UnityPlayer.dll":inert_pe(),
            "StreamerLifeTrue_Data/Managed/StreamerLifeTrue.Runtime.dll":b"NOT AN EXECUTABLE",
            "ThirdPartyNotices.txt":b"inert fixture","MonoBleedingEdge/stub.dat":b"inert fixture",
            "StreamerLifeTrue_Data/large.dat":bytes(range(256))*512}
        self.base_items={**common,"StreamerLifeTrue_Data/globalgamemanagers":b"first",
                         "obsolete.dat":b"removed"}
        self.target_items={**common,"StreamerLifeTrue_Data/globalgamemanagers":b"second",
                           "new.dat":b"add this file"}
        for tag,items in ((a.BASE_TAG,self.base_items),(a.TARGET_TAG,self.target_items)):
            version=tag.removeprefix("game-")
            if wi.required(version):
                items[wi.RECORD]=wi.expected_bytes(version,"release")
                items[wi.APP_INFO]=wi.APP_BYTES
        base_sha=make_pair(self.base,a.BASE_TAG.removeprefix("game-"),a.BASE_COMMIT,self.base_items)
        self.digest=make_pair(self.pair,a.TARGET_TAG.removeprefix("game-"),SOURCE,self.target_items)
        # Pin to actual synthetic offline bytes; production constants/remote contents are untouched.
        self.addCleanup(patch.stopall)
        patch.object(a,"BASE_SHA",base_sha).start();patch.object(a,"BASE_SIZE",(self.base/a.ZIP).stat().st_size).start()
        self.g=FakeGateway(self.base)
    def pack(self,kind="beneficial",omit=False,incomplete=False):
        def fake(project,base,pair,out):
            self.assertEqual(a.sha(base/a.ZIP),a.BASE_SHA)
            out.mkdir()
            index={"schemaVersion":1,"repo":a.REPO,"version":a.TARGET_TAG.removeprefix("game-"),"commit":SOURCE,
                "archiveSha256":self.digest,"files":[{"path":n,"sizeBytes":len(v),"sha256":sha_bytes(v)}
                    for n,v in sorted(self.target_items.items())]}
            (out/a.INDEX).write_bytes(a.json_bytes(index))
            if kind=="no-savings":return
            changes={n:v for n,v in self.target_items.items() if self.base_items.get(n)!=v}
            if omit:changes.pop("new.dat")
            with zipfile.ZipFile(out/a.PATCH,"w") as z:
                for n,v in sorted(changes.items()):z.writestr(n,v)
            if incomplete:return
            meta={"schemaVersion":1,"repo":a.REPO,"targetVersion":a.TARGET_TAG.removeprefix("game-"),"targetCommit":SOURCE,"targetArchiveSha256":self.digest,
                  "targetFilesManifest":a.INDEX,"targetFilesManifestSha256":a.sha(out/a.INDEX),
                  "baseVersion":a.BASE_TAG.removeprefix("game-"),"baseCommit":a.BASE_COMMIT,"baseArchiveSha256":a.BASE_SHA,
                  "archive":a.PATCH,"sha256":a.sha(out/a.PATCH),"sizeBytes":(out/a.PATCH).stat().st_size}
            (out/a.META).write_bytes(a.json_bytes(meta))
        return fake
    def prep(self,**kwargs):
        value=a.prepare(self.pair,self.out,SOURCE,self.digest,self.root/"unused-packer.csproj",
                        gateway=self.g,packer=self.pack(**kwargs))
        self.assertIsNone(self.g.release);self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        self.assertFalse(any(e[0] in ("ensure_tag","create_draft","promote","cas_signal","upload_ok") for e in self.g.events))
        return value
    def pub(self,plan):
        return a.publish(self.pair,self.out,SOURCE,self.digest,plan,gateway=self.g,visibility_sleep=self.g.visibility_sleep)
    def successful_order(self,names):
        self.assertEqual({x["name"] for x in self.g.release["assets"]},set(names))
        self.assertFalse(self.g.release["draft"]);self.assertEqual(self.g.signal["gameTag"],a.TARGET_TAG)
        promote=next(i for i,e in enumerate(self.g.events) if e[0]=="promote")
        signal=next(i for i,e in enumerate(self.g.events) if e[0]=="cas_signal")
        public_checks={e[1] for e in self.g.events[promote+1:signal] if e[0]=="public_bytes"}
        self.assertEqual(public_checks,set(names))
        self.assertTrue(all(n in self.g.events[promote][1] for n in names))
    def marker(self,plan):return "STL_ATOMIC_PLAN_V1 "+SOURCE+" "+self.digest+" "+plan
    def test_complete_patch_pair_then_signal(self):
        plan=self.prep();self.pub(plan);self.successful_order(a.MANDATORY+a.OPTIONAL)
        assets=copy.deepcopy(self.g.release["assets"]);writes=sum(e[0]=="cas_signal" for e in self.g.events)
        self.pub(plan)
        self.assertEqual(self.g.release["assets"],assets)
        self.assertEqual(sum(e[0]=="promote" for e in self.g.events),1)
        self.assertEqual(sum(e[0]=="cas_signal" for e in self.g.events),writes)
        self.assertEqual(sum(e[0]=="public_bytes" for e in self.g.events),10)
    def test_interrupted_upload_stays_private_and_safe_resume(self):
        plan=self.prep();self.g.fail_upload=a.PATCH
        with self.assertRaises(OSError):self.pub(plan)
        self.assertTrue(self.g.release["draft"]);ids=copy.deepcopy(self.g.release["assets"])
        self.assertEqual({x["name"] for x in ids},set(a.MANDATORY))
        self.assertIsNone(self.g.anonymous_tag(a.TARGET_TAG));self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        self.assertFalse(any(e[0] in ("promote","cas_signal") for e in self.g.events))
        self.g.fail_upload=None;self.pub(plan)
        self.successful_order(a.MANDATORY+a.OPTIONAL)
        self.assertEqual(self.g.release["assets"][:len(ids)],ids)
        self.assertEqual(sum(e[0]=="upload_ok" for e in self.g.events),5)
    def test_explicit_no_savings_is_only_full_pair(self):
        plan=self.prep(kind="no-savings")
        self.assertEqual(set(p.name for p in self.out.iterdir()),{a.INDEX,a.PLAN})
        self.pub(plan);self.successful_order(a.MANDATORY)
        self.assertFalse(any(e[0]=="upload_attempt" and e[1] in a.OPTIONAL for e in self.g.events))
    def test_incomplete_packer_and_omitted_changes_rejected(self):
        with self.assertRaises(ValueError):self.prep(incomplete=True)
        self.assertFalse((self.out/a.PLAN).exists())
        self.out=self.root/"omitted"
        with self.assertRaises(ValueError):self.prep(omit=True)
        self.assertFalse((self.out/a.PLAN).exists())
        self.assertIsNone(self.g.release)
    def test_http403_cannot_act_as_404_missing(self):
        def reply(code,rc=1):return SimpleNamespace(returncode=rc,stdout=f"HTTP/2 {code}\r\ncontent-type: application/json\r\n\r\n{{}}".encode(),stderr=b"synthetic")
        self.assertIsNone(a.parse_gh_response(reply(404),allow_missing=True))
        for code in (401,403,429,500):
            with self.subTest(code=code),self.assertRaises(a.ApiFailure) as exc:a.parse_gh_response(reply(code),allow_missing=True)
            self.assertEqual(exc.exception.status,code)
        with self.assertRaises(a.ApiFailure):a.parse_gh_response(reply(404),allow_missing=False)
        self.assertEqual(a.parse_gh_response(reply(200,0)),{})
        plan=self.prep();self.g.tag_ensure_error=a.ApiFailure(403)
        with self.assertRaises(a.ApiFailure):self.pub(plan)
        self.assertIsNone(self.g.release);self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_throttled_draft_proof_is_not_invisibility(self):
        plan=self.prep()
        self.g.anonymous_error=a.ApiFailure(403)
        with self.assertRaises(a.ApiFailure): self.pub(plan)
        self.assertTrue(self.g.release["draft"])
        self.assertFalse(any(e[0] in ("upload_attempt","promote","public_bytes","cas_signal") for e in self.g.events))
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        self.assertEqual(self.g.visibility_waits,[])
    def test_draft_id_seen_under_wrong_tag_is_not_invisible(self):
        plan=self.prep()
        self.g.anonymous_list=lambda:[{"tag_name":"game-9.9.9","id":101}]
        with self.assertRaisesRegex(ValueError,"list exposed"):self.pub(plan)
        self.assertTrue(self.g.release["draft"])
        self.assertFalse(any(e[0] in ("upload_attempt","promote","cas_signal") for e in self.g.events))
    def test_exact_draft_binding_rechecked_after_anonymous_wait(self):
        plan=self.prep();original_list=self.g.anonymous_list
        def altered_while_waiting():
            result=original_list()
            if self.g.release and self.g.release["draft"] and len(self.g.release["assets"])==5:
                self.g.release["assets"][0]["id"]+=1000
            return result
        self.g.anonymous_list=altered_while_waiting
        with self.assertRaisesRegex(ValueError,"changed during anonymous proof"):self.pub(plan)
        self.assertTrue(self.g.release["draft"])
        self.assertFalse(any(e[0] in ("promote","cas_signal") for e in self.g.events))
    def test_post_promotion_negative_cache_then_exact_public_downloads(self):
        plan=self.prep();self.g.tag_lag=2;self.g.list_lag=1
        self.pub(plan);self.successful_order(a.MANDATORY+a.OPTIONAL)
        self.assertEqual(self.g.visibility_waits,[2,4])
        promote=next(i for i,e in enumerate(self.g.events) if e[0]=="promote")
        afterwards=self.g.events[promote+1:]
        self.assertEqual(sum(e[0]=="anonymous_tag" for e in afterwards),3)
        self.assertEqual(sum(e[0]=="anonymous_list" for e in afterwards),2)
        self.assertEqual(sum(e[0]=="promote" for e in self.g.events),1)
        self.assertEqual(sum(e[0]=="upload_ok" for e in self.g.events),5)
    def test_public_discovery_never_advances_on_persistent_absence(self):
        plan=self.prep();self.g.list_lag=100
        with self.assertRaisesRegex(ValueError,"not ready"): self.pub(plan)
        self.assertFalse(self.g.release["draft"])
        self.assertEqual(self.g.visibility_waits,list(a.PUBLIC_VISIBILITY_DELAYS))
        self.assertEqual(sum(e[0]=="anonymous_tag" for e in self.g.events),3) # two pre-promotion, one verified
        self.assertFalse(any(e[0] in ("public_bytes","cas_signal") for e in self.g.events))
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        # Safe resume does not upload/promote again. The complete release remains public.
        self.g.list_lag=0;self.pub(plan);self.successful_order(a.MANDATORY+a.OPTIONAL)
        self.assertEqual(sum(e[0]=="promote" for e in self.g.events),1)
        self.assertEqual(sum(e[0]=="upload_ok" for e in self.g.events),5)
    def test_positive_wrong_public_identity_is_not_a_negative_cache(self):
        plan=self.prep();self.g.tag_lag=1
        self.g.list_conflict=lambda row:{**row,"id":999}
        with self.assertRaisesRegex(ValueError,"Release ID changed"): self.pub(plan)
        self.assertEqual(self.g.visibility_waits,[])
        self.assertFalse(any(e[0] in ("public_bytes","cas_signal") for e in self.g.events))
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_positive_wrong_public_asset_is_not_a_negative_cache(self):
        plan=self.prep()
        self.g.tag_conflict=lambda row:{**row,"assets":row["assets"][:-1]}
        with self.assertRaisesRegex(ValueError,"Public release metadata conflicts"): self.pub(plan)
        self.assertEqual(self.g.visibility_waits,[])
        self.assertFalse(any(e[0] in ("public_bytes","cas_signal") for e in self.g.events))
    def test_positive_wrong_public_tag_for_expected_id_fails(self):
        plan=self.prep();self.g.list_conflict=lambda row:{**row,"tag_name":"game-9.9.9"}
        with self.assertRaisesRegex(ValueError,"Unexpected release identity/state"): self.pub(plan)
        self.assertEqual(self.g.visibility_waits,[])
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_positive_draft_state_is_never_a_cache_retry(self):
        plan=self.prep();self.g.tag_conflict=lambda row:{**row,"draft":True}
        with self.assertRaisesRegex(ValueError,"Unexpected release identity/state"): self.pub(plan)
        self.assertEqual(self.g.visibility_waits,[])
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_unrelated_tag_and_changed_official_base_rejected(self):
        plan=self.prep();self.g.current_tag=OTHER_SOURCE
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertIsNone(self.g.release);self.assertFalse(any(e[0]=="ensure_tag" for e in self.g.events))
        self.g.current_tag=None;self.g.base_change=True
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertIsNone(self.g.release)
    def test_existing_draft_must_match_plan_and_exact_asset_bytes(self):
        plan=self.prep()
        self.g.current_tag=SOURCE;self.g.create_draft(SOURCE,"another author's marker")
        with self.assertRaises(ValueError):self.pub(plan)
        self.g.release["body"]=self.marker(plan);self.g.upload(101,self.pair/a.ZIP)
        self.g.release["assets"][0]["digest"]="sha256:"+"0"*64
        with self.assertRaises(ValueError):self.pub(plan)
        self.g.release["assets"][0]["digest"]=a.file_binding(self.pair/a.ZIP)[1]
        self.g.release["assets"].append({"name":" чужая-примесь.zip","id":999,"state":"uploaded","size":3,"digest":"sha256:"+"1"*64})
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertTrue(self.g.release["draft"]);self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_plan_and_artifact_tampering_never_mutate(self):
        plan=self.prep()
        with self.assertRaises(ValueError):self.pub("0"*64)
        path=self.out/a.PATCH;original=path.read_bytes();path.write_bytes(original+b"unexpected")
        with self.assertRaises(ValueError):self.pub(plan)
        path.write_bytes(original);(self.pair/a.ZIP).write_bytes(b"other binary")
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertIsNone(self.g.release);self.assertFalse(any(e[0]=="ensure_tag" for e in self.g.events))
    def test_existing_public_incomplete_refuses_public_upload(self):
        plan=self.prep();self.g.current_tag=SOURCE;self.g.create_draft(SOURCE,self.marker(plan))
        self.g.upload(101,self.pair/a.ZIP);self.g.promote(101)
        previous=len(self.g.events)
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertFalse(any(e[0] in ("upload_attempt","cas_signal") for e in self.g.events[previous:]))
        self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
    def test_public_wrong_bytes_leaves_old_signal_safe_retry(self):
        plan=self.prep();self.g.corrupt_download=a.MAN
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertFalse(self.g.release["draft"]);self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        self.assertFalse(any(e[0]=="cas_signal" for e in self.g.events))
        self.g.corrupt_download=None;self.pub(plan);self.successful_order(a.MANDATORY+a.OPTIONAL)
        self.assertEqual(sum(e[0]=="promote" for e in self.g.events),1)
        self.assertEqual(sum(e[0]=="upload_ok" for e in self.g.events),5)
    def test_draft_must_actually_be_private_before_promotion(self):
        plan=self.prep();self.g.leak_draft=True
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertTrue(self.g.release["draft"]);self.assertEqual(self.g.signal["gameTag"],a.BASE_TAG)
        self.assertFalse(any(e[0] in ("promote","upload_attempt") for e in self.g.events))
    def test_anonymous_list_only_exposure_refused_before_upload(self):
        plan=self.prep();self.g.leak_list=True
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertTrue(self.g.release["draft"])
        self.assertFalse(any(e[0] in ("promote","upload_attempt","cas_signal") for e in self.g.events))
    def test_unrelated_future_game_signal_blocks_even_first_write(self):
        plan=self.prep();self.g.signal["gameTag"]="game-999.0.0"
        with self.assertRaises(ValueError):self.pub(plan)
        self.assertIsNone(self.g.release)
        self.assertFalse(any(e[0] in ("ensure_tag","create_draft","upload_attempt","promote","cas_signal") for e in self.g.events))
        self.assertEqual(self.g.signal["gameTag"],"game-999.0.0")
    def test_concurrent_signal_launcher_change_is_preserved(self):
        plan=self.prep();self.g.cas_races=1
        self.pub(plan);self.successful_order(a.MANDATORY+a.OPTIONAL)
        self.assertEqual(self.g.signal["launcherTag"],"launcher-1.2.1")
        self.assertEqual(sum(e[0]=="cas_signal" for e in self.g.events),2)

class ForwardReleaseTests(AtomicReleaseTests):
    def setUp(self):
        # Run all original draft/rollback/anonymous/failure scenarios on the next
        # pair of versions, not only the historical one-time 012 path.
        self.addCleanup(patch.stopall)
        patch.object(a,"BASE_TAG","game-0.1.2").start()
        patch.object(a,"TARGET_TAG","game-0.1.3").start()
        super().setUp()


class FakeClock:
    epoch=1798200000
    def __init__(self):self.elapsed=0;self.waits=[]
    def monotonic(self):return self.elapsed
    def wall(self):return self.epoch+self.elapsed
    def sleep(self,seconds):self.waits.append(seconds);self.elapsed+=seconds


def anonymous_error(status,headers=None,message="Forbidden"):
    h=Message()
    for key,value in (headers or {}).items():h[key]=str(value)
    payload=a.json_bytes({"message":message})
    return urllib.error.HTTPError("https://api.github.com/synthetic",status,"synthetic",h,io.BytesIO(payload))


def anonymous_ok(value):
    response=io.BytesIO(a.json_bytes(value));response.status=200
    return response


class AnonymousTransportTests(unittest.TestCase):
    def setUp(self):
        self.clock=FakeClock()
        self.g=a.GhReleaseGateway(monotonic=self.clock.monotonic,wall_clock=self.clock.wall,sleep=self.clock.sleep)
        self.replies=[];self.requests=[]
        self.g.public=SimpleNamespace(open=self.fake_open)
        self.g.api=lambda *args,**kwargs:self.fail("anonymous proof tried authenticated transport")
    def fake_open(self,request,timeout):
        self.assertEqual(request.get_method(),"GET")
        self.assertEqual(request.full_url.split("/repos/")[0],"https://api.github.com")
        self.assertIsNone(request.data)
        self.assertNotIn("authorization",{k.lower() for k,v in request.header_items()})
        self.assertNotIn("cookie",{k.lower() for k,v in request.header_items()})
        self.assertTrue(0<timeout<=60)
        self.requests.append(request.full_url);self.assertTrue(self.replies,"unexpected retry")
        reply=self.replies.pop(0)
        if isinstance(reply,Exception):raise reply
        return reply
    def test_actual_primary_reset_then_404(self):
        self.replies=[anonymous_error(403,{"X-RateLimit-Remaining":0,"X-RateLimit-Reset":self.clock.epoch+120}),
                      anonymous_error(404)]
        self.assertIsNone(self.g.anonymous_tag(a.TARGET_TAG))
        self.assertEqual(self.clock.waits,[121]);self.assertEqual(len(set(self.requests)),1)
    def test_retry_after_seconds_and_date_respect_later_primary_reset(self):
        date=format_datetime(datetime.fromtimestamp(self.clock.epoch+90,timezone.utc),usegmt=True)
        self.replies=[anonymous_error(429,{"Retry-After":7}),
                      anonymous_error(403,{"Retry-After":date,"X-RateLimit-Remaining":0,"X-RateLimit-Reset":self.clock.epoch+120}),
                      anonymous_ok([{"id":1,"tag_name":"game-0.1.1"}])]
        self.assertEqual(self.g.anonymous_list()[0]["id"],1)
        self.assertEqual(self.clock.waits,[7,114])
    def test_retry_after_http_date_alone(self):
        date=format_datetime(datetime.fromtimestamp(self.clock.epoch+38,timezone.utc),usegmt=True)
        self.replies=[anonymous_error(403,{"Retry-After":date}),anonymous_error(404)]
        self.assertIsNone(self.g.anonymous_tag(a.TARGET_TAG));self.assertEqual(self.clock.waits,[38])
    def test_429_and_explicit_secondary_use_bounded_backoff(self):
        self.replies=[anonymous_error(429),anonymous_error(403,message="You have exceeded a secondary rate limit. Please wait."),
                      anonymous_ok({"draft":False})]
        self.assertEqual(self.g.anonymous_tag(a.TARGET_TAG),{"draft":False})
        self.assertEqual(self.clock.waits,[60,120])
    def test_non_rate_403_no_retry_or_missing(self):
        for headers,message in [({},"Repository access forbidden"),({"Retry-After":"nonsense"},"Forbidden"),
             ({"X-RateLimit-Remaining":0},"Forbidden"),({"X-RateLimit-Remaining":7,"X-RateLimit-Reset":self.clock.epoch+1},"Forbidden"),
             ({},"Forbidden; not a secondary rate limit"),({},"Authorization required")]:
            with self.subTest(headers=headers,message=message):
                self.replies=[anonymous_error(403,headers,message),anonymous_error(404)]
                with self.assertRaises(a.ApiFailure) as exc:self.g.anonymous_tag(a.TARGET_TAG)
                self.assertEqual(exc.exception.status,403);self.assertEqual(len(self.replies),1)
        self.assertEqual(self.clock.waits,[])
    def test_rate_reset_beyond_budget_fails_without_disregarding_reset(self):
        self.replies=[anonymous_error(403,{"X-RateLimit-Remaining":0,"X-RateLimit-Reset":self.clock.epoch+1000}),anonymous_error(404)]
        with self.assertRaises(a.ApiFailure) as exc:self.g.anonymous_tag(a.TARGET_TAG)
        self.assertEqual(exc.exception.status,403);self.assertEqual(self.clock.waits,[]);self.assertEqual(len(self.replies),1)
    def test_budget_shared_by_all_anonymous_calls(self):
        self.replies=[anonymous_error(429,{"Retry-After":700}),anonymous_error(404),
                      anonymous_error(429,{"Retry-After":100}),anonymous_ok([])]
        self.assertIsNone(self.g.anonymous_tag(a.TARGET_TAG))
        with self.assertRaises(a.ApiFailure) as exc:self.g.anonymous_list()
        self.assertEqual(exc.exception.status,429);self.assertEqual(self.clock.waits,[700]);self.assertEqual(len(self.replies),1)
    def test_attempt_limit_never_converts_repeat_429_to_missing(self):
        self.replies=[anonymous_error(429,{"Retry-After":1}) for _ in range(a.ANONYMOUS_MAX_ATTEMPTS)]+[anonymous_error(404)]
        with self.assertRaises(a.ApiFailure) as exc:self.g.anonymous_tag(a.TARGET_TAG)
        self.assertEqual(exc.exception.status,429)
        self.assertEqual(len(self.requests),a.ANONYMOUS_MAX_ATTEMPTS);self.assertEqual(len(self.replies),1)
        self.assertEqual(self.clock.waits,[1]*(a.ANONYMOUS_MAX_ATTEMPTS-1))
    def test_null_and_list_on_success_cannot_mean_missing_tag(self):
        for invalid in [None,[],True,"",5]:
            self.replies=[anonymous_ok(invalid)]
            with self.assertRaises(ValueError):self.g.anonymous_tag(a.TARGET_TAG)
        self.assertEqual(self.clock.waits,[])
    def test_list_404_and_other_statuses_fail_closed(self):
        for code in (401,404,500,503):
            self.replies=[anonymous_error(code,{"Retry-After":1}),anonymous_ok([])]
            with self.assertRaises(a.ApiFailure) as exc:self.g.anonymous_list()
            self.assertEqual(exc.exception.status,code);self.assertEqual(len(self.replies),1)
        self.assertEqual(self.clock.waits,[])
    def test_malformed_list_never_proves_invisibility(self):
        for rows in [[None],[{"tag_name":a.BASE_TAG}],[{"id":7}],[{"id":True,"tag_name":a.BASE_TAG}]]:
            gateway=SimpleNamespace(anonymous_tag=lambda tag:None,anonymous_list=lambda:rows)
            with self.assertRaises(ValueError):a.require_anonymous_invisible(gateway)


class ReleaseScopeTests(unittest.TestCase):
    def test_reviewed_forward_scope(self):
        for key in ("BASE_TAG","TARGET_TAG","BASE_COMMIT","BASE_SHA","BASE_SIZE"):
            patch.object(a,key,getattr(a,key)).start()
        self.addCleanup(patch.stopall)
        valid=dict(schemaVersion=1,repo=a.REPO,baseVersion="0.1.2",targetVersion="0.1.3",
                   baseCommit="a"*40,baseArchiveSha256="b"*64,baseArchiveSize=1000)
        a.configure_scope(valid)
        self.assertEqual(a.scope_snapshot(),valid)
        for changed in (dict(targetVersion="0.1.2"),dict(targetVersion="0.1.0"),dict(targetVersion="0.1.3-rc.1"),
                        dict(baseArchiveSha256="invalid"),dict(baseArchiveSize=True),dict(repo="another/repo"),dict(schemaVersion=2)):
            with self.assertRaises(ValueError):a.configure_scope({**valid,**changed})
        self.assertEqual(a.scope_snapshot(),valid)


if __name__=="__main__":unittest.main()
