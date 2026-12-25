"""Read-only versioned release gate: prove shipping source matches an actual successful dev gameplay run."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

import windows_game_identity as identity
import windows_warp_evidence as warp
import windows_warp_matrix as matrix

REPO = "mirsh1b/streamerlifetrue"
QUAL = ".github/release-requests/qualified-development-"
VERSION = re.compile(r"(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}",re.ASCII)
NATIVE = ".github/workflows/unity-windows.yml"
SMOKE = ".github/workflows/windows-smoke.yml"
# Changes to UI/game, Unity pipeline/editor configuration, or the native build procedure require a new dev test.
LOCK = ("Assets", "Packages", "ProjectSettings", NATIVE, SMOKE, "Tools/native_build_request.py",
        "Tools/Invoke-WindowsSmoke.ps1", "Tools/verify_player_exceptions.py",
        "Tools/package_game_release.py", "Tools/unity_build_cache.py", "Tools/verify_project.py", "Tools/verify_release_pair.py")
SHA = re.compile(r"[0-9a-f]{40}")
def need(x, reason):
    if not x:
        raise ValueError(reason)
def gh(*args):
    return subprocess.check_output(["gh", *args], text=True)
def api(endpoint):
    return json.loads(gh("api", f"repos/{REPO}/{endpoint}"))
def validate_record(data, game_version="0.1.2"):
    need(isinstance(data,dict) and set(data)=={"schemaVersion", "gameVersion", "devSource", "buildRun", "warpRun"}, "Invalid qualification record shape")
    need(type(data["schemaVersion"]) is int and data["schemaVersion"]==1 and data["gameVersion"]==game_version and VERSION.fullmatch(game_version) and isinstance(data["devSource"],str) and SHA.fullmatch(data["devSource"]), "Invalid qualification source/version")
    for k in ("buildRun", "warpRun"):
        need(type(data[k]) is int and 0<data[k]<10**20, "Invalid qualification run ID")
    need(data["buildRun"]!=data["warpRun"], "Distinct build and runtime IDs required")
def check_run(run, run_id, path, event):
    need(run.get("id")==run_id and run.get("status")=="completed" and run.get("conclusion")=="success", "Run did not pass")
    need(run.get("path")==path and run.get("event") in event and run.get("head_branch")=="main" and run.get("head_repository",{}).get("full_name")==REPO, "Unexpected run origin")
def check_evidence(qual, receipt, summary, game_version="0.1.2"):
    validate_record(qual,game_version)
    need(receipt.get("buildKind")=="development" and re.fullmatch(re.escape(game_version)+r"(?:-rc\.[1-9]\d*)?",receipt.get("version","")) and receipt.get("schemaVersion")==1, "Not the target gameplay development receipt")
    need(str(receipt.get("buildRunId"))==str(qual["buildRun"]) and receipt.get("sourceCommit")==qual["devSource"] and re.fullmatch(r"[a-f0-9]{64}",receipt.get("archiveSha256","")), "Development receipt/source mismatch")
    for name in ("apartment","desktop","player"):
        need(len(re.findall(r"(?m)^"+name+r" PASS, [1-9]\d* actual Unity WARP PNG\(s\)\.\s*$",summary))==1, f"Missing exact completed {name} gameplay probe")
    need("FAIL:" not in summary and "SKIP:" not in summary and f"Development Player actual WARP scene/UI/world probes passed; source {qual['devSource']}." in summary, "Incomplete Development summary")
def get_tree(sha, paths=LOCK):
    q=api(f"git/commits/{sha}")
    need(q["sha"]==sha and SHA.fullmatch(q["tree"]["sha"]), "Could not verify source tree")
    # Fetch direct path objects, never truncate and then infer equality from an incomplete diff.
    trees={"":q["tree"]["sha"]}
    for name in paths:
        parts=name.split("/"); prefix=""
        for i,part in enumerate(parts):
            child=(prefix+"/" if prefix else "")+part
            if child not in trees:
                row=api("git/trees/"+trees[prefix])
                need(row["sha"]==trees[prefix] and not row.get("truncated"), "Incomplete source tree")
                matches=[n for n in row["tree"] if n["path"]==part]
                want="tree" if i<len(parts)-1 or name in ("Assets","Packages","ProjectSettings") else "blob"
                need(len(matches)==1 and matches[0]["type"]==want and matches[0]["mode"] in ("040000","100644","100755"), "Required source path is not the expected regular path")
                trees[child]=matches[0]["sha"]
            prefix=child
    return {k:trees[k] for k in paths}
def source_lock(version):
    if not warp.wants_new(version):
        return LOCK
    return tuple(dict.fromkeys((*LOCK,"Tools/windows_game_identity.py","Tools/qualified_portable_game.py",
                               "Tools/verify_qualified_game_tree.py",*warp.NEW_PATHS)))


def verifier_paths(version):
    base=(SMOKE,"Tools/Invoke-WindowsSmoke.ps1","Tools/verify_player_exceptions.py")
    return tuple(dict.fromkeys((*base,*matrix.PROCEDURE,"Tools/qualified_portable_game.py","Tools/verify_qualified_game_tree.py"))) if warp.wants_new(version) else base


def _exact_new_input(root, build, smoke, source, version, kind, archive=None):
    i,r,input_hash=warp.read_binding(root)
    warp.expect_binding(i,build,smoke,source,version,archive,kind)
    tree=api("git/commits/"+source)
    need(tree.get("sha")==source and tree.get("tree",{}).get("sha")==i["sourceTreeSha"], "WARP input source tree changed")
    build_jobs=matrix.jobs(build["id"],build["run_attempt"])
    warp.actual_job(build_jobs,"build",matrix.STEP_BUILD)
    candidate=matrix.select_artifact(matrix.artifacts(build["id"]),warp.CANDIDATE,build["id"],source)
    need(candidate["id"]==i["candidateArtifactId"] and candidate["digest"]==i["candidateArtifactSha256"],
         "Actual original Unity artifact differs from WARP proof")
    rows=matrix.artifacts(smoke["id"])
    witness=matrix.select_artifact(rows,warp.WITNESS,smoke["id"],smoke["head_sha"])
    with tempfile.TemporaryDirectory(prefix="stl-warp-witness-") as temp:
        other=Path(temp)/"input"
        matrix.extract_outer(witness,other,lambda n:n in (warp.INPUT_NAME,warp.RUNTIME_NAME),131072)
        need(warp.read_binding(other)==(i,r,input_hash),"Exact original WARP input witness differs from consolidated receipt")
    return i,r,input_hash,rows


def _new_evidence(build,smoke,source,version,kind,archive=None,qual=None):
    rows=matrix.artifacts(smoke["id"])
    aggregate=matrix.select_artifact(rows,warp.ARTIFACT,smoke["id"],smoke["head_sha"])
    jobs=matrix.jobs(smoke["id"],smoke["run_attempt"])
    with tempfile.TemporaryDirectory(prefix="stl-qualified-warp-") as temp:
        root=Path(temp)/"evidence"
        matrix.extract_outer(aggregate,root,warp.allowed_aggregate_file if kind=="development" else warp.allowed_shipping_artifact,512*1024*1024)
        # The caller's ordinary version can differ from the exact -rc.n name.
        runtime=warp.read_json(root/warp.RUNTIME_NAME)
        expected=runtime.get("version") if kind=="development" else version
        i,r,input_hash,rows=_exact_new_input(root,build,smoke,source,expected,kind,archive)
        if kind=="development":
            phase_artifacts={phase:matrix.select_artifact(rows,warp.PHASE_ARTIFACT+phase,smoke["id"],smoke["head_sha"]) for phase in warp.PHASES}
            proof=warp.read_json(root/warp.MATRIX_NAME,1024*1024)
            warp.checked_matrix(root,i,input_hash,proof,jobs,phase_artifacts)
            # Release qualification independently reads the original three
            # retained artifact ZIPs, not only the aggregator's claims.
            for phase,row in zip(warp.PHASES,proof["phases"]):
                original=Path(temp)/phase
                matrix.extract_outer(phase_artifacts[phase],original,lambda n:n in (warp.INPUT_NAME,warp.RUNTIME_NAME,warp.PHASE_NAME) or
                                     warp.allowed_phase_file(n,phase),256*1024*1024)
                need(warp.read_binding(original)==(i,r,input_hash),"Independent actual original phase used another Player")
                phase_record=warp.read_json(original/warp.PHASE_NAME,1024*1024)
                need(warp.sha(original/warp.PHASE_NAME)==row["phaseReceiptSha256"],"Consolidated receipt differs from actual original phase")
                warp.checked_phase(original,phase,i,input_hash,phase_record)
            check_evidence(qual,r,warp.text(root/"RuntimeSmoke/smoke.txt"),version)
        else:
            warp.checked_shipping_jobs(jobs)
            warp.checked_boot(root,i,input_hash,warp.read_json(root/warp.BOOT_NAME,1024*1024))
        return r,i


def verify_shipping_warp(source,version,digest,build_id,warp_id):
    """Return exact ordinary RuntimeRun and pinned WarpInput (None for legacy proof)."""
    need(os.environ.get("GITHUB_REPOSITORY")==REPO and SHA.fullmatch(source) and VERSION.fullmatch(version) and
         warp.is_hex(digest) and warp.positive(build_id) and warp.positive(warp_id) and build_id!=warp_id,"Invalid ordinary WARP coordinates")
    build=api(f"actions/runs/{build_id}");smoke=api(f"actions/runs/{warp_id}")
    check_run(build,build_id,NATIVE,{"push","workflow_dispatch"})
    check_run(smoke,warp_id,SMOKE,{"workflow_run","workflow_dispatch"})
    need(build["head_sha"]==source,"Actual ordinary build used another source")
    lock=source_lock(version);paths=verifier_paths(version)
    trusted,actual=get_tree(source,lock),get_tree(smoke["head_sha"],lock)
    need(all(trusted[p]==actual[p] for p in paths),"Actual ordinary WARP verifier procedure changed")
    if warp.wants_new(version):
        return _new_evidence(build,smoke,source,version,"release",digest)
    # Historical published archives predate independent WARP receipts. Preserve
    # their exact ordinary native evidence contract; never certify a dev run.
    jobs=api(f"actions/runs/{warp_id}/jobs?per_page=100")["jobs"]
    need(any(j["conclusion"]=="success" and any(s["name"]==warp.SHIPPING_STEP and s["conclusion"]=="success" for s in j["steps"]) for j in jobs),
         "Missing historical ordinary Windows renderer run")
    with tempfile.TemporaryDirectory() as td:
        gh("run","download",str(warp_id),"--repo",REPO,"--name",warp.ARTIFACT,"--dir",td)
        root=Path(td);r=json.loads((root/warp.RUNTIME_NAME).read_text(encoding="utf-8-sig"))
        need(r.get("schemaVersion")==1 and r.get("buildKind")=="release" and r.get("version")==version and
             r.get("archiveSha256")==digest and r.get("sourceCommit")==source and str(r.get("buildRunId"))==str(build_id) and
             not (root/warp.MATRIX_NAME).exists(),"Historical ordinary WARP source/archive/kind mismatch")
        if (root/warp.INPUT_NAME).exists():
            # A later actual boot of an ordinary old source is not a legacy
            # absence exemption: validate its new explicit route as well.
            i,receipt,input_hash=warp.read_binding(root);warp.expect_binding(i,build,smoke,source,version,digest,"release")
            warp.checked_boot(root,i,input_hash,warp.read_json(root/warp.BOOT_NAME,1024*1024))
            return receipt,i
        return r,None


def verify_source(source, version):
    need(os.environ.get("GITHUB_REPOSITORY")==REPO and SHA.fullmatch(source) and VERSION.fullmatch(version), "Invalid repository or shipping commit/version")
    # Read the reviewed qualification from the shipping commit itself rather than ambient main.
    record=api(f"contents/{QUAL}{version}.json?ref={source}")
    import base64
    qual=json.loads(base64.b64decode(record["content"])); validate_record(qual,version)
    build=api("actions/runs/"+str(qual["buildRun"])); smoke=api("actions/runs/"+str(qual["warpRun"]))
    check_run(build,qual["buildRun"],NATIVE,{"push","workflow_dispatch"})
    check_run(smoke,qual["warpRun"],SMOKE,{"workflow_run","workflow_dispatch"})
    need(build["head_sha"]==qual["devSource"], "Actual Development build used another source")
    locked=source_lock(version); trusted=get_tree(qual["devSource"],locked); actual_verifier=get_tree(smoke["head_sha"],locked)
    need(all(trusted[p]==actual_verifier[p] for p in verifier_paths(version)), "Runtime verifier differs from committed development procedure")
    need(trusted==get_tree(source,locked), "Shipping game source or native procedure differs from the qualified Development Player")
    if warp.wants_new(version):
        receipt,_=_new_evidence(build,smoke,qual["devSource"],version,"development",qual=qual)
    else:
        # Preserve the already published 0.1.2 full serial native proof.
        jobs=api(f"actions/runs/{qual['warpRun']}/jobs?per_page=100")["jobs"]
        need(any(j["conclusion"]=="success" and any(s["name"]==warp.SHIPPING_STEP and s["conclusion"]=="success" for s in j["steps"]) for j in jobs),
             "Missing actual historical Windows renderer run")
        with tempfile.TemporaryDirectory() as td:
            gh("run","download",str(qual["warpRun"]),"--repo",REPO,"--name",warp.ARTIFACT,"--dir",td)
            root=Path(td)
            receipt=json.loads((root/warp.RUNTIME_NAME).read_text(encoding="utf-8-sig"))
            check_evidence(qual,receipt,(root/"RuntimeSmoke"/"smoke.txt").read_text(encoding="utf-8-sig"),version)
    print(f"Qualified {source}: identical game trees to {qual['devSource']} (Unity {qual['buildRun']}, real Windows WARP {qual['warpRun']}).")
    return receipt

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("shipping_source")
    ap.add_argument("--version",default="0.1.2")
    args=ap.parse_args()
    verify_source(args.shipping_source,args.version)

if __name__=="__main__":
    main()
