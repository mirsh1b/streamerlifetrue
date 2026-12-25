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

import atomic_game_release as atomic
import verify_qualified_game_tree as gate
import qualified_portable_game as portable
import shipping_native_evidence as shipping

REPO = "mirsh1b/streamerlifetrue"


def need(ok, why):
    if not ok:
        raise ValueError(why)


def prepare(request,pair,scope_path):
    need(os.environ.get("GITHUB_ACTIONS")=="true" and os.environ.get("GITHUB_REPOSITORY")==REPO and
         os.environ.get("GITHUB_REF")=="refs/heads/main", "Trusted main receipt required")
    r=json.loads(request.read_text(encoding="utf-8"))
    need(type(r) is dict and set(r)=={"schemaVersion","scope","sourceCommit","archiveSha256","shippingBuildRun","shippingWarpRun","action"} and
         type(r["schemaVersion"]) is int and r["schemaVersion"]==1 and r["action"]=="publish-qualified-ordinary-game", "Invalid deliberate shipping request")
    scope=r["scope"]
    atomic.configure_scope(scope)
    source,digest=r["sourceCommit"],r["archiveSha256"]
    version=scope["targetVersion"]
    need(isinstance(source,str) and isinstance(digest,str) and re.fullmatch(r"[a-f0-9]{40}",source) and re.fullmatch(r"[a-f0-9]{64}",digest)
         and all(type(r[k]) is int and 0<r[k]<10**20 for k in ("shippingBuildRun","shippingWarpRun"))
         and r["shippingBuildRun"]!=r["shippingWarpRun"],"Wrong exact shipping coordinates")
    build_id,smoke_id=r["shippingBuildRun"],r["shippingWarpRun"]
    need(not pair.exists() and not scope_path.exists() and not pair.is_symlink() and not scope_path.is_symlink(),"Use new outputs only")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    # Reverify the actual ordinary Development content/procedure lock. Portable
    # marker alone is not evidence; both isolated native storage proofs are required.
    gate.verify_source(source,version)
    expected_portable=portable.authorized(version,source)
    m,_,_=shipping.prepare_shipping_pair(source,version,digest,build_id,smoke_id,pair,expect_portable=expected_portable)
    need((m.get("portableSave") is True)==expected_portable, "Published package must match reviewed portable qualification")
    scope_path.write_bytes(atomic.json_bytes(scope))
    with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:
        f.write(f"source={source}\ndigest={digest}\nversion={version}\nscope_sha={atomic.sha(scope_path)}\n")
    print("Prepared exact ordinary shipping pair, successful native development tree and shipping WARP receipts; no release mutation.")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("request",type=Path)
    p.add_argument("pair",type=Path)
    p.add_argument("scope",type=Path)
    v=p.parse_args()
    prepare(v.request,v.pair,v.scope)

if __name__=="__main__":
    main()
