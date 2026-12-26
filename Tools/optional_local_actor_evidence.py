#!/usr/bin/env python3
"""Third independent read-only ordinary local STAC4 fixture proof.
Only reuse an authenticated reviewed Development candidate input from the real successful brand/adjacent workflow.
No owner file, avatar transfer, Unity build, private-save access or publication.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import zipfile

import native_storage_evidence as n
import qualified_portable_game as q
from verify_player_exceptions import failure

WORKFLOW=".github/workflows/optional-local-actor-evidence.yml"
INPUT="portable-game-pinned-input"
SNAPSHOT="OptionalLocalActorRun.json"
LOG="ordinary-local-actor-Player.log"
SUMMARY="ordinary-local-actor-result.txt"
PINS={
    "Tools/Invoke-LocalStudioActorSmoke.ps1": "7a90985b5e630f4e170988c18813bd286d85e1b3",
    "Tools/LocalStudioProof/create_packet.py": "e9968a2e6c6c6221d9c5cb8b78b40791f2b63a9e",
    "Tools/LocalStudioProof/Fixture.csproj": "a837465849720ac821a222495722f139c00a6cad",
    "Tools/LocalStudioProof/Fixture.cs": "25b045dc36505c767cc09301f3bb5fd05f7d43c3",
    "Assets/StreamerLife/Workstation/StudioActor.cs": "ce83741d9d585a6aece369a3f98346d5ceb94505",
    "Assets/StreamerLife/Workstation/StudioActorData.cs": "e083f495c3efd0b019fbc4fc2249061366a66808",
    "Assets/StreamerLife/Workstation/StudioHandFrame.cs": "850a550fdb31fa5d37062970548a11ee246f745d"
}
STORAGE_KEYS={"schemaVersion","repo","workflowPath","workflowRunId","workflowRunAttempt","buildRunId","buildRunAttempt",
              "sourceCommit","sourceTreeSha","archiveSha256","archiveSizeBytes","version","buildKind","candidateArtifactId",
              "candidateArtifactSha256","probeBlobShas","shippingMarkerPresent"}


def proof_pins(source,root=Path.cwd()):
    found={p:n.command("git","rev-parse",source+":"+p,cwd=root) for p in PINS}
    n.need(found==PINS,"Reviewed ordinary synthetic neutral fixture or actual local-load hook changed")
    return found


def require_current_verifier(client,source):
    # A post-build correction to the canonical optional consumer must not
    # silently manufacture a new canonical receipt for an old candidate.
    # Manual diagnostics of historical artifacts belong to isolated,
    # explicitly non-authorizing workflows. A coherent new candidate can
    # use the canonical automatic/manual route with this same exact lock.
    current=n.command("git","rev-parse","HEAD")
    n.need(q.hex_value(current,q.HEX40) and current==os.environ.get("GITHUB_SHA"),
           "Optional verifier checkout is not the actual trusted workflow source")
    lock=tuple(dict.fromkeys((*q.STORAGE_LOCK,WORKFLOW,"Tools/optional_local_actor_evidence.py")))
    n.need(client.trees(source,lock)==client.trees(current,lock),
           "Canonical optional verifier changed since exact candidate; run only a separate non-authorizing historical diagnosis")


def named_artifact(client,run,source,name):
    page=client.api(f"actions/runs/{run}/artifacts?per_page=100")
    rows=page["artifacts"]
    n.need(page["total_count"]==len(rows),"Incomplete original storage artifact listing")
    found=[a for a in rows if a["name"]==name and a.get("expired") is False]
    n.need(len(found)==1,"Expected one exact retained input/evidence artifact: "+name)
    a=found[0]
    q.checked_artifact(client,run,source,name,a["id"],a["digest"])
    return a


def fetch_shared_input(info,out):
    names={n.RUN,"RuntimePair/"+n.ZIP,"RuntimePair/"+n.MAN}
    n.need(not out.exists(),"New verified input only")
    with tempfile.TemporaryDirectory(prefix="stl-local-neutral-input-") as d:
        outer=Path(d)/"input.zip"
        with outer.open("xb") as f:
            subprocess.run(n.actions_zip_command(info["id"]),
                           stdout=f,check=True,timeout=300)
        n.need(outer.stat().st_size==info["size_in_bytes"] and "sha256:"+n.sha(outer)==info["digest"],
               "Shared authenticated input outer digest changed")
        out.mkdir();(out/"RuntimePair").mkdir()
        with zipfile.ZipFile(outer) as z:
            entries=z.infolist()
            n.need(len(entries)==3 and {e.filename for e in entries}==names,"Wrong exact shared input files")
            for e in entries:
                limit=2*1024**3-1 if e.filename.endswith(n.ZIP) else 65536
                n.need(not e.flag_bits&1 and not e.is_dir() and ((e.external_attr>>16)&0o170000)!=0o120000
                       and not e.external_attr&0x400 and 0<e.file_size<=limit,"Unsafe shared input entry")
                with z.open(e) as src,(out/e.filename).open("xb") as dst:shutil.copyfileobj(src,dst,1024*1024)


def storage_input(r,storage_id,storage_attempt):
    n.need(type(r) is dict and set(r)==STORAGE_KEYS and r["schemaVersion"]==1 and r["repo"]==n.REPO and
           r["workflowPath"]==n.WORKFLOW and r["workflowRunId"]==storage_id and r["workflowRunAttempt"]==storage_attempt and
           isinstance(r["version"],str) and r["version"] in n.SUPPORTED_VERSIONS and r["buildKind"]=="development" and r["probeBlobShas"]==n.probe_pins(r["version"]) and
           r["shippingMarkerPresent"] is False and q.hex_value(r["sourceCommit"],q.HEX40) and
           q.hex_value(r["sourceTreeSha"],q.HEX40) and q.hex_value(r["archiveSha256"]) and
           q.artifact_digest(r["candidateArtifactSha256"]) and all(q.valid_id(r[k]) for k in
           ("buildRunId","buildRunAttempt","candidateArtifactId","archiveSizeBytes")), "Wrong exact original mandatory storage snapshot")
    return r


def mandatory_record(original):
    # The original input's exact reviewed Development version chooses the
    # ordinary release; never hard-code .3 or accept a relabelled caller value.
    return dict(schemaVersion=1,gameVersion=n.ordinary_game_version(original["version"]),
                developmentVersion=original["version"],devSource=original["sourceCommit"],
                **{k:original[k] for k in ("sourceTreeSha","buildRunId","buildRunAttempt","workflowRunId","workflowRunAttempt",
                                           "archiveSha256","archiveSizeBytes","candidateArtifactId","candidateArtifactSha256")},
                evidence={})


def prepare(storage_run,out,expected_source="",expected_archive="",expected_version=""):
    run,attempt=n.current_run()
    client=q.GithubProof()
    sr=client.api(f"actions/runs/{storage_run}")
    q.run_metadata(client,storage_run,sr["run_attempt"],n.WORKFLOW,{"workflow_run","workflow_dispatch","push"})
    n.need(sr.get("name")=="Portable game storage native evidence","Wrong required native workflow")
    if sr["event"]=="push":
        # Explicit historic diagnostic retries are real Windows evidence, but the optional
        # gate deliberately keeps the original source-equivalence lock. Never present
        # a mismatched verifier run as qualified for today's ordinary native candidate.
        n.guarded_request(json.loads(n.command("git","show",sr["head_sha"]+":"+n.REQUEST_PATH)))
        n.need(os.environ.get("GITHUB_EVENT_NAME")=="workflow_run","A manual optional request must use the coherent native workflow, not a diagnostic push")
        with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:f.write("eligible=false\n")
        print("Guarded trusted-main diagnostic storage retry; optional native qualification intentionally skipped. Await coherent next Development candidate.")
        return
    jobs=q.successful_jobs(client,storage_run,sr["run_attempt"])
    by_name={j["name"]:j for j in jobs}
    if all(by_name.get(k,{}).get("conclusion")=="skipped" for k in q.JOBS):
        n.need(os.environ.get("GITHUB_EVENT_NAME")=="workflow_run","Manual request selected unrelated skipped jobs")
        with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:f.write("eligible=false\n")
        print("Unrelated native storage workflow skipped; no optional fixture run.")
        return
    distinct=[]
    for kind,(step,*_) in q.JOBS.items():
        label="branded" if kind=="brand" else "adjacent"
        distinct.append(q.actual_job(jobs,kind,(step,f"Create exact {label} native storage receipt",
                         f"Retain {label} native storage receipt and actual phase evidence")))
    n.need(len(set(distinct))==2,"Original two jobs were not isolated")
    info=named_artifact(client,storage_run,sr["head_sha"],INPUT)
    fetch_shared_input(info,out)
    original=storage_input(n.read_json(out/n.RUN),storage_run,sr["run_attempt"])
    source=original["sourceCommit"]
    if os.environ.get("GITHUB_EVENT_NAME") in ("workflow_dispatch","push"):
        n.need(q.hex_value(expected_source,q.HEX40) and q.hex_value(expected_archive) and
               source==expected_source and original["archiveSha256"]==expected_archive and expected_version in n.SUPPORTED_VERSIONS and original["version"]==expected_version,"Manual retry must bind exact already-qualified source/ZIP/version")
    else:n.need(os.environ.get("GITHUB_EVENT_NAME")=="workflow_run" and not expected_source and not expected_archive and not expected_version,"Wrong optional qualification trigger")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    n.need(n.command("git","rev-parse",source+"^{tree}")==original["sourceTreeSha"],"Wrong actual shared Development tree")
    n.need(n.verify_probe_source(Path.cwd(),source,original["version"])==original["probeBlobShas"],"Wrong actual original qualification probes")
    pins=proof_pins(source)
    require_current_verifier(client,source)
    mandatory_trees=client.trees(source,q.STORAGE_LOCK)
    n.need(mandatory_trees==client.trees(sr["head_sha"],q.STORAGE_LOCK),"Original required evidence procedure changed")
    build=q.run_metadata(client,original["buildRunId"],original["buildRunAttempt"],n.UNITY_WORKFLOW,{"push","workflow_dispatch"})
    n.need(build["head_sha"]==source,"Wrong original licensed build")
    q.checked_artifact(client,original["buildRunId"],source,q.CANDIDATE,original["candidateArtifactId"],original["candidateArtifactSha256"])
    m=n.verify_development_pair(out/"RuntimePair",source,original["version"])
    n.need(m["sha256"]==original["archiveSha256"] and m["sizeBytes"]==original["archiveSizeBytes"],"Shared exact Player ZIP changed")
    record=mandatory_record(original)
    with tempfile.TemporaryDirectory(prefix="stl-required-storage-receipts-") as temp:
        root=Path(temp)
        for kind in q.JOBS:
            name="portable-game-"+kind+"-evidence"
            a=named_artifact(client,storage_run,sr["head_sha"],name)
            folder=root/kind;folder.mkdir();extracted=folder/"evidence"
            client.download(storage_run,name,extracted,a)
            record["evidence"][kind]=dict(artifactId=a["id"],artifactSha256=a["digest"],receiptSha256=n.sha(extracted/"NativeStorageReceipt.json"))
            q.validate_receipt(record,kind,extracted,n.probe_pins(original["version"]))
    q.validate_record(record,record["gameVersion"])
    result=dict(schemaVersion=1,repo=n.REPO,workflowPath=WORKFLOW,workflowRunId=run,workflowRunAttempt=attempt,
                storageWorkflowRunId=storage_run,storageWorkflowRunAttempt=sr["run_attempt"],
                sharedInputArtifactId=info["id"],sharedInputArtifactSha256=info["digest"],requiredStorageEvidence=record["evidence"],
                **{k:original[k] for k in ("sourceCommit","sourceTreeSha","version","buildKind","buildRunId","buildRunAttempt",
                                          "archiveSha256","archiveSizeBytes","candidateArtifactId","candidateArtifactSha256","shippingMarkerPresent")},
                reviewedFixtureBlobShas=pins,fixtureKind="generated-neutral-source-only")
    n.write_json(out/SNAPSHOT,result)
    # Keep only exact pair and new optional receipt in the transfer. Original mandatory
    # receipt remains independently held by its own workflow; no result is overwritten.
    with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:f.write(f"eligible=true\nsource={source}\nversion={original['version']}\n")
    print("Original two isolated real native storage receipts verified; optional test will use their exact Development ZIP.")


def current_snapshot(path):
    r=n.read_json(path)
    run,attempt=n.current_run()
    n.need(r.get("schemaVersion")==1 and r.get("repo")==n.REPO and r.get("workflowPath")==WORKFLOW and
           r.get("workflowRunId")==run and r.get("workflowRunAttempt")==attempt and r.get("fixtureKind")=="generated-neutral-source-only" and
           isinstance(r.get("version"),str) and r.get("version") in n.SUPPORTED_VERSIONS and r.get("buildKind")=="development" and r.get("shippingMarkerPresent") is False and
           r.get("reviewedFixtureBlobShas")==PINS and q.hex_value(r.get("sourceCommit"),q.HEX40) and
           q.hex_value(r.get("sourceTreeSha"),q.HEX40) and q.hex_value(r.get("archiveSha256")) and
           q.artifact_digest(r.get("sharedInputArtifactSha256")) and
           set(r.get("requiredStorageEvidence",{}))==set(q.JOBS) and
           all(q.valid_id(r.get(k)) for k in ("storageWorkflowRunId","storageWorkflowRunAttempt","sharedInputArtifactId",
                                             "buildRunId","buildRunAttempt","candidateArtifactId","archiveSizeBytes")),
           "Wrong or stale optional exact verified input")
    return r


def extract(snapshot,pair,source_path,target):
    r=current_snapshot(snapshot)
    n.need(os.environ.get("GITHUB_JOB")=="optional" and os.environ.get("RUNNER_OS")=="Windows","Required independent fresh Windows job")
    n.require_exact_git(source_path,r["sourceCommit"],r["sourceTreeSha"],r["version"]);proof_pins(r["sourceCommit"],source_path)
    m=n.verify_development_pair(pair,r["sourceCommit"],r["version"])
    n.need(m["sha256"]==r["archiveSha256"] and m["sizeBytes"]==r["archiveSizeBytes"] and not target.exists(),"Original verified native input bytes changed")
    target.mkdir()
    with zipfile.ZipFile(pair/n.ZIP) as z:z.extractall(target)


def complete(snapshot,evidence):
    r=current_snapshot(snapshot)
    n.need(os.environ.get("GITHUB_JOB")=="optional" and os.environ.get("RUNNER_OS")=="Windows" and
           os.environ.get("VERIFIED_BUILD_SHA")==r["sourceCommit"] and os.environ.get("VERIFIED_VERSION")==r["version"],"Wrong actual optional Windows source/version")
    n.need({p.name for p in evidence.iterdir()}=={LOG,SUMMARY},"Refuse unrelated fixture bytes or paths")
    log=n.text_file(evidence/LOG)
    marker="STL_OPTIONAL_STUDIOACTOR_READY "+r["version"]
    n.need(re.search(r"(?m)^"+re.escape(marker)+r"\s*$",log) is not None and "STL_BOOTSTRAP_READY:" in log and failure(log) is None,
           "Actual ordinary local skinned actor and clean native bootstrap not verified")
    want="PASS: actual ordinary native Development Player accepted anonymous self-authored local STAC4 mesh and exited 0; exact verified build SHA "+r["sourceCommit"]+"."
    n.need(n.text_file(evidence/SUMMARY,8192).splitlines()==[want],"Missing exact successful ordinary native result")
    r.update(validationJob="optional",passed=True,ordinaryNative=True,logFile=LOG,logSha256=n.sha(evidence/LOG),
             summaryFile=SUMMARY,summarySha256=n.sha(evidence/SUMMARY),actualMarker=marker)
    n.write_json(evidence/"OptionalLocalActorReceipt.json",r)
    print("PASS: actual ordinary native local generated neutral STAC4 success, not owner model proof.")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    sub=p.add_subparsers(dest="mode",required=True)
    a=sub.add_parser("prepare");a.add_argument("storage_run",type=int);a.add_argument("out",type=Path);a.add_argument("--expected-source",default="");a.add_argument("--expected-archive",default="");a.add_argument("--expected-version",default="")
    a=sub.add_parser("extract");a.add_argument("snapshot",type=Path);a.add_argument("pair",type=Path);a.add_argument("source_path",type=Path);a.add_argument("target",type=Path)
    a=sub.add_parser("complete");a.add_argument("snapshot",type=Path);a.add_argument("evidence",type=Path)
    a=p.parse_args()
    if a.mode=="prepare":prepare(a.storage_run,a.out,a.expected_source,a.expected_archive,a.expected_version)
    elif a.mode=="extract":extract(a.snapshot,a.pair,a.source_path,a.target)
    else:complete(a.snapshot,a.evidence)


if __name__=="__main__":main()
