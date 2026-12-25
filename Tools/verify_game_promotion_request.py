#!/usr/bin/env python3
"""Read-only authentication of an explicit ordinary future game shipping request.
Reuses the already proven native development tree check and prepares one exact full pair.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

import atomic_game_release as atomic
import verify_qualified_game_tree as gate
import qualified_portable_game as portable
from verify_release_pair import verify

REPO = "mirsh1b/streamerlifetrue"


def need(ok, why):
    if not ok:
        raise ValueError(why)


def api(path):
    return json.loads(subprocess.check_output(["gh","api",f"repos/{REPO}/{path}"]))


def download(run, artifact, path):
    subprocess.run(["gh","run","download",str(run),"--repo",REPO,"--name",artifact,"--dir",str(path)],check=True)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("request",type=Path)
    p.add_argument("pair",type=Path)
    p.add_argument("scope",type=Path)
    v=p.parse_args()
    need(os.environ.get("GITHUB_ACTIONS")=="true" and os.environ.get("GITHUB_REPOSITORY")==REPO and
         os.environ.get("GITHUB_REF")=="refs/heads/main", "Trusted main receipt required")
    r=json.loads(v.request.read_text(encoding="utf-8"))
    need(type(r) is dict and set(r)=={"schemaVersion","scope","sourceCommit","archiveSha256","shippingBuildRun","shippingWarpRun","action"} and
         r["schemaVersion"]==1 and r["action"]=="publish-qualified-ordinary-game", "Invalid deliberate shipping request")
    scope=r["scope"]
    atomic.configure_scope(scope)
    source,digest=r["sourceCommit"],r["archiveSha256"]
    version=scope["targetVersion"]
    need(re.fullmatch(r"[a-f0-9]{40}",source) and re.fullmatch(r"[a-f0-9]{64}",digest)
         and all(type(r[k]) is int and 0<r[k]<10**20 for k in ("shippingBuildRun","shippingWarpRun"))
         and r["shippingBuildRun"]!=r["shippingWarpRun"],"Wrong exact shipping coordinates")
    build_id,smoke_id=r["shippingBuildRun"],r["shippingWarpRun"]
    build,smoke=api(f"actions/runs/{build_id}"),api(f"actions/runs/{smoke_id}")
    gate.check_run(build,build_id,gate.NATIVE,{"push","workflow_dispatch"})
    gate.check_run(smoke,smoke_id,gate.SMOKE,{"workflow_run","workflow_dispatch"})
    need(build["head_sha"]==source,"Actual shipping source differs")
    jobs=api(f"actions/runs/{smoke_id}/attempts/{smoke['run_attempt']}/jobs?per_page=100")["jobs"]
    need(any(j["conclusion"]=="success" and any(x["name"]=="Start actual Windows Player with Direct3D11 WARP" and
              x["conclusion"]=="success" for x in j["steps"]) for j in jobs), "No actual shipping WARP run")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    # Require the actual shipping source itself to carry the reviewed development
    # qualification. All game content/native procedure equality is checked again.
    subprocess.run(["python3","Tools/verify_qualified_game_tree.py",source,"--version",version],check=True)
    with tempfile.TemporaryDirectory(prefix="stl-shipping-receipt-") as tmp:
        root=Path(tmp);download(smoke_id,"windows-warp-smoke-evidence",root)
        receipt=json.loads((root/"RuntimeRun.json").read_text(encoding="utf-8-sig"))
        need(receipt.get("schemaVersion")==1 and receipt.get("buildKind")=="release" and
             receipt.get("version")==version and receipt.get("sourceCommit")==source and
             receipt.get("archiveSha256")==digest and str(receipt.get("buildRunId"))==str(build_id),
             "Shipping native runtime receipt does not bind the exact release archive")
        # The exact smoke workflow revision was compared against the qualified
        # Development procedure; independently reject a changed post-build smoke verifier.
        trusted, actual=gate.get_tree(source),gate.get_tree(smoke["head_sha"])
        need(all(trusted[k]==actual[k] for k in (gate.SMOKE,"Tools/Invoke-WindowsSmoke.ps1","Tools/verify_player_exceptions.py")),
             "Shipping WARP procedure changed")
    need(not v.pair.exists() and not v.scope.exists(),"Use new outputs only")
    download(build_id,"Streamer-Life-True-Windows-x64-candidate",v.pair)
    m=verify("game",v.pair,source)
    need(m["version"]==version and m.get("buildKind")=="release" and m["sha256"]==digest,
         "Native shipping receipt does not bind the actual player package")
    # Marker content alone is not proof. Independently authenticate the exact
    # shipping source's opt-in and both native storage evidence jobs again.
    expected_portable=portable.authorized(version,source)
    need((m.get("portableSave") is True)==expected_portable, "Published package must match reviewed portable qualification")
    v.scope.write_bytes(atomic.json_bytes(scope))
    with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:
        f.write(f"source={source}\ndigest={digest}\nversion={version}\nscope_sha={atomic.sha(v.scope)}\n")
    print("Prepared exact ordinary shipping pair, successful native development tree and shipping WARP receipts; no release mutation.")


if __name__=="__main__":
    main()
