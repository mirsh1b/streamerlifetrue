#!/usr/bin/env python3
"""Trusted Actions only. Authenticate one actual Unity ZIP; execute no Unity here.
Prepare/read/stamp/consolidate independent Windows evidence, even on failure.
"""
from __future__ import annotations
import argparse
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import stat
import subprocess
import tempfile
import zipfile

import windows_warp_evidence as w

ZIP="StreamerLifeTrue-Windows-x64.zip"; MAN="streamerlifetrue-win-x64.json"
ROOT=Path(__file__).resolve().parents[1]
STEP_BUILD=("Build Windows Mono x64 with official Unity 6000.7.1f1 image",
            "Validate and package candidate build (not a release)",
            "Verify the exact candidate ZIP against the shipping contract","Store candidate for manual Windows playtest")
PROCEDURE=(w.WORKFLOW,*w.NEW_PATHS,"Tools/Invoke-WindowsSmoke.ps1","Tools/verify_player_exceptions.py",
           "Tools/verify_release_pair.py","Tools/windows_game_identity.py","Tools/qualified_portable_game.py","Tools/verify_qualified_game_tree.py")


def api(route):
    return json.loads(subprocess.check_output(["gh","api",f"repos/{w.REPO}/{route}"],timeout=120))
def git(*args):return subprocess.check_output(["git",*args],cwd=ROOT,text=True,timeout=120).strip()
def context():
    w.need(os.environ.get("GITHUB_ACTIONS")=="true" and os.environ.get("GITHUB_REPOSITORY")==w.REPO and
         os.environ.get("GITHUB_REF")=="refs/heads/main","Only trusted main WARP Actions")
    run=os.environ.get("GITHUB_RUN_ID","");attempt=os.environ.get("GITHUB_RUN_ATTEMPT","");head=os.environ.get("GITHUB_SHA","")
    w.need(run.isascii() and run.isdigit() and attempt.isascii() and attempt.isdigit() and w.positive(int(run)) and
           w.positive(int(attempt)) and w.is_hex(head,w.HEX40) and git("rev-parse","HEAD")==head,"Untrusted WARP workflow attempt/source")
    return int(run),int(attempt),head


def list_page(endpoint,key):
    page=api(endpoint);rows=page.get(key)
    w.need(type(rows) is list and page.get("total_count")==len(rows),"Incomplete GitHub "+key+" listing")
    return rows


def jobs(run,attempt):return list_page(f"actions/runs/{run}/attempts/{attempt}/jobs?per_page=100","jobs")
def artifacts(run):return list_page(f"actions/runs/{run}/artifacts?per_page=100","artifacts")


def select_artifact(rows,name,run,source):
    hits=[a for a in rows if a.get("name")==name]
    w.need(len(hits)==1,"Expected one exact retained "+name+" artifact")
    a=hits[0];bound=a.get("workflow_run") or {}
    w.need(w.positive(a.get("id")) and w.digest(a.get("digest")) and a.get("expired") is False and
           type(a.get("size_in_bytes")) is int and 0<a["size_in_bytes"]<=2*1024**3 and bound.get("id")==run and
           bound.get("head_sha")==source and bound.get("head_branch")=="main","Wrong artifact run/source/digest for "+name)
    meta=api(f"actions/artifacts/{a['id']}")
    details=meta.get("workflow_run") or {}
    w.need(all(meta.get(k)==a.get(k) for k in ("id","name","digest","size_in_bytes","expired")) and
           all(details.get(k)==bound.get(k) for k in ("id","head_sha","head_branch")),"Artifact metadata changed")
    return a


def extract_outer(a,dest,allowed,max_bytes):
    w.need(not dest.exists() and not dest.is_symlink(),"Use new artifact destination")
    w.need(type(a.get("size_in_bytes")) is int and 0<a["size_in_bytes"]<=max_bytes+1024*1024,"Outer artifact exceeds bound")
    with tempfile.TemporaryDirectory(prefix="stl-warp-artifact-") as td:
        outer=Path(td)/"artifact.zip"
        with outer.open("xb") as f:
            subprocess.run(["gh","api","-H","Accept: application/vnd.github+json",f"repos/{w.REPO}/actions/artifacts/{a['id']}/zip"],
                           stdout=f,check=True,timeout=300)
        w.need(outer.stat().st_size==a["size_in_bytes"] and "sha256:"+w.sha(outer)==a["digest"],"Actual outer artifact digest/size differ")
        with zipfile.ZipFile(outer) as z:
            entries=z.infolist();names=[e.filename for e in entries]
            w.need(0<len(entries)<=260 and len(set(n.casefold() for n in names))==len(names) and
                   sum(e.file_size for e in entries)<=max_bytes,"Unsafe artifact limits")
            dest.mkdir(parents=True)
            for e in entries:
                name=e.filename;parts=PurePosixPath(name).parts
                w.need(not e.is_dir() and "\\" not in name and not name.startswith("/") and ":" not in name and
                       all(p not in ("",".","..") for p in parts) and allowed(name) and not e.flag_bits&1 and
                       not stat.S_ISLNK(e.external_attr>>16) and not e.external_attr&0x400 and 0<e.file_size<=max_bytes,"Unexpected artifact member")
                path=dest/name;path.parent.mkdir(parents=True,exist_ok=True)
                with z.open(e) as src,path.open("xb") as dst:shutil.copyfileobj(src,dst,1024*1024)


def prepare(run_id,out):
    run,attempt,head=context()
    w.need(w.positive(run_id),"Invalid original Unity run ID")
    b=api(f"actions/runs/{run_id}")
    w.need(b.get("id")==run_id and b.get("status")=="completed" and b.get("conclusion")=="success" and b.get("path")==w.NATIVE and
           b.get("head_branch")=="main" and b.get("head_repository",{}).get("full_name")==w.REPO and b.get("event") in ("push","workflow_dispatch")
           and w.positive(b.get("run_attempt")) and w.is_hex(b.get("head_sha"),w.HEX40),"Not a successful trusted Unity build")
    source=b["head_sha"];subprocess.run(["git","merge-base","--is-ancestor",source,head],cwd=ROOT,check=True)
    w.actual_job(jobs(run_id,b["run_attempt"]),"build",STEP_BUILD)
    a=select_artifact(artifacts(run_id),w.CANDIDATE,run_id,source)
    w.need(not out.exists(),"Prepared WARP directory must be new")
    out.mkdir()
    pair=out/"RuntimePair"
    extract_outer(a,pair,lambda n:n in (ZIP,MAN),2*1024**3+16384)
    from verify_release_pair import verify
    m=verify("game",pair,source,allow_development=True)
    kind=m.get("buildKind","release")
    # Do not silently substitute changed read/execute scripts. Older packages
    # can still be booted for diagnosis but cannot retroactively gain matrix qualification.
    if w.wants_new(m["version"]):
        for name in PROCEDURE:
            w.need(git("rev-parse",source+":"+name)==git("rev-parse",head+":"+name),"WARP verifier differs from actual candidate source: "+name)
    tree=git("rev-parse",source+"^{tree}")
    i=dict(schemaVersion=1,repo=w.REPO,workflowPath=w.WORKFLOW,workflowRunId=run,workflowRunAttempt=attempt,workflowSource=head,
           route="development-matrix" if kind=="development" else "release-boot",buildRunId=run_id,buildRunAttempt=b["run_attempt"],
           sourceCommit=source,sourceTreeSha=tree,candidateArtifactId=a["id"],candidateArtifactSha256=a["digest"],
           archiveSha256=m["sha256"],archiveSizeBytes=m["sizeBytes"],version=m["version"],buildKind=kind,requireBootstrap="buildKind" in m)
    w.validate_input(i);w.write_json(out/w.INPUT_NAME,i);w.write_json(out/w.RUNTIME_NAME,w.runtime_receipt(i))
    with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:f.write(f"kind={kind}\nsource={source}\nversion={i['version']}\n")
    print("Authenticated exact original Unity input and archive for independent WARP workers; no Player executed here.")


def current_input(root,mode):
    i,r,_=w.read_binding(root);run,attempt,head=context()
    w.need((i["workflowRunId"],i["workflowRunAttempt"],i["workflowSource"])==(run,attempt,head),"Stale prepared WARP attempt")
    w.need((mode=="release" and i["route"]=="release-boot" and os.getenv("GITHUB_JOB")=="smoke") or
           (mode in w.PHASES and i["route"]=="development-matrix" and os.getenv("GITHUB_JOB")=="development" and
            os.getenv("WARP_PHASE")==mode),"WARP worker route/phase mismatch")
    return i


def worker(root,player,evidence,mode):
    w.need(os.getenv("RUNNER_OS")=="Windows","Actual fresh Windows worker required")
    i=current_input(root,mode)
    from verify_release_pair import verify
    m=verify("game",root/"RuntimePair",i["sourceCommit"],allow_development=(mode!="release"))
    w.need(m["version"]==i["version"] and m["sha256"]==i["archiveSha256"] and m["sizeBytes"]==i["archiveSizeBytes"] and
           m.get("buildKind","release")==i["buildKind"] and ("buildKind" in m)==i["requireBootstrap"],"Worker did not receive exact immutable Player")
    w.need(not player.exists() and not evidence.exists(),"Use fresh Player/evidence directories")
    from qualified_portable_game import private_portable_name
    with zipfile.ZipFile(root/"RuntimePair"/ZIP) as z:
        w.need(not any(entry.external_attr&0x400 or private_portable_name(PurePosixPath(entry.filename).name) for entry in z.infolist()),
               "No linked/personal performer/settings archive member in native fixture")
        player.mkdir();evidence.mkdir()
        z.extractall(player)  # strict verify checked every member
    for name in (w.INPUT_NAME,w.RUNTIME_NAME):shutil.copyfile(root/name,evidence/name)
    with Path(os.environ["GITHUB_ENV"]).open("a",encoding="utf-8") as env:
        env.write(f"VERIFIED_BUILD_SHA={i['sourceCommit']}\nVERIFIED_BUILD_KIND={i['buildKind']}\nVERIFIED_REQUIRE_BOOTSTRAP={i['requireBootstrap']}\n")
    print("Reverified same exact candidate archive/source before independent native process.")


def stamp(root,mode,outcome):
    i=current_input(root,mode);input_hash=w.sha(root/w.INPUT_NAME)
    w.need(outcome in ("success","failure","skipped","cancelled"),"Unexpected Actions native step outcome")
    if mode=="release":
        proof=w.boot_record(i,input_hash,outcome,root);name=w.BOOT_NAME;passed=proof["passed"]
    else:
        proof=w.phase_record(i,input_hash,mode,outcome,root);name=w.PHASE_NAME;passed=proof["status"]=="PASS"
    w.write_json(root/name,proof)
    print("Native "+mode+" evidence stamped: "+("PASS" if passed else "NOT QUALIFIED"))
    return passed


def consolidate(out,matrix_result):
    run,attempt,head=context()
    # Even if a phase fails/times out, retain every available independent
    # diagnostic artifact without granting any absent/failed job a pass.
    w.need(os.getenv("GITHUB_JOB")=="consolidate-development","Wrong aggregation job")
    w.need(matrix_result in ("success","failure","cancelled","skipped"),"Unrecognized matrix dependency state")
    rows=artifacts(run);actual_jobs=jobs(run,attempt)
    witness=select_artifact(rows,w.WITNESS,run,head)
    with tempfile.TemporaryDirectory(prefix="stl-warp-aggregate-") as td:
        work=Path(td);meta=work/"input"
        extract_outer(witness,meta,lambda n:n in (w.INPUT_NAME,w.RUNTIME_NAME),131072)
        i,r,input_hash=w.read_binding(meta)
        w.need(i["route"]=="development-matrix" and (i["workflowRunId"],i["workflowRunAttempt"],i["workflowSource"])==(run,attempt,head),
               "Stale or wrong Development matrix witness")
        w.need(not out.exists(),"Use new consolidated evidence directory")
        out.mkdir();(out/"RuntimeSmoke").mkdir()
        for n in(w.INPUT_NAME,w.RUNTIME_NAME):shutil.copyfile(meta/n,out/n)
        lines=[];phases=[]
        for phase in w.PHASES:
            row=dict(phase=phase,status="MISSING",jobId=None,artifactId=None,artifactSha256=None,phaseReceiptSha256=None,pngCount=0)
            root=work/phase
            try:
                # Record the real completed job ID even when its native test failed.
                found=[j for j in actual_jobs if j.get("name")==w.phase_job(phase)]
                w.need(len(found)==1 and w.positive(found[0].get("id")),"Missing/duplicate actual matrix job")
                row["jobId"]=found[0]["id"]
                a=select_artifact(rows,w.PHASE_ARTIFACT+phase,run,head)
                row["artifactId"]=a["id"];row["artifactSha256"]=a["digest"]
                extract_outer(a,root,lambda n:n in (w.INPUT_NAME,w.RUNTIME_NAME,w.PHASE_NAME) or w.allowed_phase_file(n,phase),256*1024*1024)
                # Retain only recognized native evidence paths, including failed diagnostics.
                for path in sorted(root.rglob("*")):
                    rel=path.relative_to(root).as_posix()
                    if path.is_file() and w.allowed_phase_file(rel,phase):
                        dest=out/w.aggregate_path(rel,phase);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(path,dest)
                for name,target in ((w.INPUT_NAME,w.phase_input_path(phase)),(w.RUNTIME_NAME,w.phase_runtime_path(phase))):
                    if (root/name).is_file():
                        dest=out/target;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(root/name,dest)
                if (root/w.PHASE_NAME).is_file():
                    dest=out/w.phase_receipt_path(phase);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(root/w.PHASE_NAME,dest)
                    row["phaseReceiptSha256"]=w.sha(dest)
                per_i,per_r,per_hash=w.read_binding(root)
                w.need(per_i==i and per_r==r and per_hash==input_hash,"Phase used another exact Player input")
                proof=w.checked_phase(root,phase,i,input_hash,w.read_json(root/w.PHASE_NAME,1024*1024),allow_failure=True)
                # Only a real completed successful job with all exact native steps
                # contributes PASS. A claimed pass in any failed worker is rejected.
                w.need(proof["status"]=="PASS","Actual phase not qualified")
                w.actual_job(actual_jobs,w.phase_job(phase),(w.PHASE_STEP,w.PHASE_STAMP,w.PHASE_UPLOAD))
                row["status"]="PASS";row["pngCount"]=proof["pngCount"]
            except (ValueError,OSError,KeyError,TypeError,zipfile.BadZipFile,subprocess.SubprocessError) as error:
                row["status"]="FAIL" if row["jobId"] is not None else "MISSING"
                print(f"{phase}: native proof unavailable/failed ({type(error).__name__})")
            phases.append(row)
            if row["status"]=="PASS":lines.append(f"{phase} PASS, {row['pngCount']} actual Unity WARP PNG(s).")
            else:lines.append(f"FAIL: {phase}: independent actual phase unavailable, failed or skipped; inspect retained diagnostics.")
        passed=matrix_result=="success" and all(x["status"]=="PASS" for x in phases)
        if passed:lines.append("Development Player actual WARP scene/UI/world probes passed; source "+i["sourceCommit"]+". Not physical user's GPU or FPS.")
        else:lines.append("FAIL: Development matrix did not complete all three mandatory native phases.")
        (out/"RuntimeSmoke"/"smoke.txt").write_text("\n".join(lines)+"\n",encoding="utf-8")
        fields=w.file_table(out,lambda n:w.allowed_aggregate_file(n) and n not in (w.INPUT_NAME,w.RUNTIME_NAME,w.MATRIX_NAME))
        proof=dict(schemaVersion=1,route="development-matrix",inputSha256=input_hash,workflowRunId=run,workflowRunAttempt=attempt,
                   sourceCommit=i["sourceCommit"],archiveSha256=i["archiveSha256"],matrixResult=matrix_result,passed=passed,phases=phases,files=fields)
        w.write_json(out/w.MATRIX_NAME,proof)
        print("\n".join(lines))
        return passed


def main():
    parser=argparse.ArgumentParser(description=__doc__);sub=parser.add_subparsers(dest="mode",required=True)
    p=sub.add_parser("prepare");p.add_argument("run",type=int);p.add_argument("out",type=Path)
    p=sub.add_parser("worker");p.add_argument("input",type=Path);p.add_argument("player",type=Path);p.add_argument("evidence",type=Path);p.add_argument("phase",choices=(*w.PHASES,"release"))
    p=sub.add_parser("stamp");p.add_argument("evidence",type=Path);p.add_argument("phase",choices=(*w.PHASES,"release"));p.add_argument("outcome")
    p=sub.add_parser("consolidate");p.add_argument("out",type=Path);p.add_argument("matrix_result")
    a=parser.parse_args()
    if a.mode=="prepare":prepare(a.run,a.out)
    elif a.mode=="worker":worker(a.input,a.player,a.evidence,a.phase)
    elif a.mode=="stamp":return 0 if stamp(a.evidence,a.phase,a.outcome) else 1
    else:return 0 if consolidate(a.out,a.matrix_result) else 1
    return 0
if __name__=="__main__":raise SystemExit(main())
