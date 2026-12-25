"""Read-only versioned release gate: prove shipping source matches an actual successful dev gameplay run."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

import windows_game_identity as identity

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
    jobs=api(f"actions/runs/{qual['warpRun']}/jobs?per_page=100")["jobs"]
    need(any(j["conclusion"]=="success" and any(s["name"]=="Start actual Windows Player with Direct3D11 WARP" and s["conclusion"]=="success" for s in j["steps"]) for j in jobs), "Missing actual Windows renderer run")
    with tempfile.TemporaryDirectory() as td:
        gh("run","download",str(qual["warpRun"]),"--repo",REPO,"--name","windows-warp-smoke-evidence","--dir",td)
        root=Path(td)
        receipt=json.loads((root/"RuntimeRun.json").read_text(encoding="utf-8-sig"))
        check_evidence(qual,receipt,(root/"RuntimeSmoke"/"smoke.txt").read_text(encoding="utf-8-sig"),version)
    # Preserve the historical lock. For new actual Windows identity packages,
    # also lock the exact shared native attestation verifier imported by both.
    locked=(*LOCK,"Tools/windows_game_identity.py") if identity.required(version) else LOCK
    trusted=get_tree(qual["devSource"],locked); actual_verifier=get_tree(smoke["head_sha"],locked)
    need(all(trusted[p]==actual_verifier[p] for p in (SMOKE,"Tools/Invoke-WindowsSmoke.ps1","Tools/verify_player_exceptions.py")), "Runtime verifier differs from committed development procedure")
    need(trusted==get_tree(source,locked), "Shipping game source or native procedure differs from the qualified Development Player")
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
