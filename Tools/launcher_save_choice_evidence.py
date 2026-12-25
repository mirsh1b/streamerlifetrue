#!/usr/bin/env python3
"""Authenticate exact marked ordinary 0.1.3 Player and exact published launcher 1.2.1.
Only a trusted-main diagnostic request; no build, release, signal, or real-user profile.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import urllib.request

import native_storage_evidence as native
import qualified_portable_game as qualified
import verify_qualified_game_tree as gate
from verify_release_pair import verify

VERSION="0.1.3"
LVER="1.2.1"
LZIP="StreamerLifeTrue-Launcher-Windows-x64.zip"
LMAN="streamerlifetrue-launcher-win-x64.json"
LSOURCE="dce87a9d100c50820cfc130308472b77dbc4d3d8"
LHASH="c45dd47f9460457b67ed6a58ac55255f6dd5149ae4589ea34024a4766327eb22"
LEXEHASH="1a13572f3a6e0f4b858885229bd4e094569ad627cffd3220338ae533a06a92e9"
REQ=Path(".github/release-requests/launcher-save-choice-proof.json")
INPUT="SeamInput.json"
OLD=qualified.HISTORICAL


def need(c,why):native.need(c,why)


def request(value):
    need(type(value) is dict and set(value)=={"schemaVersion","action","version","shippingBuildRun","shippingWarpRun","sourceCommit","archiveSha256"} and
         type(value["schemaVersion"]) is int and value["schemaVersion"]==1 and value["action"]=="verify-only" and value["version"]==VERSION and
         all(native.positive_int(value[k]) for k in ("shippingBuildRun","shippingWarpRun")) and value["shippingBuildRun"]!=value["shippingWarpRun"] and
         qualified.hex_value(value["sourceCommit"],qualified.HEX40) and qualified.hex_value(value["archiveSha256"]),
         "Deliberate exact marked ordinary game 0.1.3 read-only qualification request required")
    return value


def download_launcher(path):
    path.mkdir()
    for name,limit in [(LZIP,211012),(LMAN,16384)]:
        url=f"https://github.com/{native.REPO}/releases/download/launcher-1.2.1/{name}"
        req=urllib.request.Request(url,headers={"User-Agent":"StreamerLife-exact-launcher-save-seam"})
        with urllib.request.urlopen(req,timeout=45) as f:
            data=f.read(limit+1)
        need(0<len(data)<=limit,"Unexpected published launcher asset size")
        with (path/name).open("xb") as f:f.write(data)
    verify_launcher(path)


def verify_launcher(path):
    m=verify("launcher",path,LSOURCE)
    need(m["version"]==LVER and m["sha256"]==LHASH and m["sizeBytes"]==211012,"Wrong exact published launcher 1.2.1")


def verify_shipping(path,r):
    m=verify("game",path,r["sourceCommit"],expect_portable=True)
    need(m["version"]==VERSION and m["buildKind"]=="release" and m["sha256"]==r["archiveSha256"] and
         m.get("portableSave") is True,"Not exact marked ordinary shipping game")
    return m


def prepare(path):
    native.current_run()
    need(os.environ.get("GITHUB_EVENT_NAME")=="push","Only explicit trusted-main diagnostic receipt")
    r=request(native.read_json(REQ))
    source=r["sourceCommit"]
    build_id,warp_id=r["shippingBuildRun"],r["shippingWarpRun"]
    build,warp=native.github(f"actions/runs/{build_id}"),native.github(f"actions/runs/{warp_id}")
    need(native.build_source(build,build_id)==source,"Wrong actual ordinary shipping source")
    gate.check_run(warp,warp_id,gate.SMOKE,{"workflow_run","workflow_dispatch"})
    j=native.github(f"actions/runs/{warp_id}/attempts/{warp['run_attempt']}/jobs?per_page=100")["jobs"]
    need(any(a["conclusion"]=="success" and any(s["name"]=="Start actual Windows Player with Direct3D11 WARP" and s["conclusion"]=="success" for s in a["steps"]) for a in j),"No actual shipping native WARP run")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    trusted,actual=gate.get_tree(source),gate.get_tree(warp["head_sha"])
    need(all(trusted[p]==actual[p] for p in (gate.SMOKE,"Tools/Invoke-WindowsSmoke.ps1","Tools/verify_player_exceptions.py")),
         "Shipping WARP procedure changed")
    with tempfile.TemporaryDirectory(prefix="stl-shipping-seam-receipt-") as td:
        root=Path(td)
        subprocess.run(["gh","run","download",str(warp_id),"--repo",native.REPO,"--name","windows-warp-smoke-evidence","--dir",td],check=True)
        m=native.read_json(root/"RuntimeRun.json")
        need(m.get("schemaVersion")==1 and m.get("buildKind")=="release" and m.get("sourceCommit")==source and
             m.get("version")==VERSION and m.get("archiveSha256")==r["archiveSha256"] and str(m.get("buildRunId"))==str(build_id),
             "Ordinary WARP does not bind exact marked shipping game")
    need(qualified.authorized(VERSION,source,required=True),"No true native storage qualification for this shipping marker")
    native.check_build_steps(native.github(f"actions/runs/{build_id}/attempts/{build['run_attempt']}/jobs?per_page=100")["jobs"])
    a=native.select_artifact(native.github(f"actions/runs/{build_id}/artifacts?per_page=100")["artifacts"],build_id)
    need(not path.exists(),"Expected new pinned input")
    path.mkdir()
    with tempfile.TemporaryDirectory(prefix="stl-save-seam-archive-") as td:
        outer=Path(td)/"artifact.zip"
        with outer.open("xb") as f:subprocess.run(native.actions_zip_command(a["id"]),stdout=f,check=True,timeout=300)
        native.materialize_outer(outer,a,path/"GamePair")
    m=verify_shipping(path/"GamePair",r)
    download_launcher(path/"LauncherPair")
    fixture_files={p:native.PROBE_PINS[p] for p in ("Tools/prepare_native_brand_fixture.py","Tools/LegacySaveProof/BrandV5Writer.cs")}
    actual={p:native.command("git","rev-parse",source+":"+p) for p in fixture_files}
    need(actual==fixture_files,"Reviewed exact historical synthetic writer changed")
    run,attempt=native.current_run()
    value=dict(schemaVersion=1,repo=native.REPO,workflowRunId=run,workflowRunAttempt=attempt,version=VERSION,
               shippingSource=source,shippingTree=native.command("git","rev-parse",source+"^{tree}"),shippingBuildRun=build_id,
               shippingWarpRun=warp_id,shippingArchiveSha256=m["sha256"],shippingArchiveSize=m["sizeBytes"],
               shippingArtifactId=a["id"],shippingArtifactSha256=a["digest"],launcherVersion=LVER,
               launcherSource=LSOURCE,launcherArchiveSha256=LHASH,launcherExeSha256=LEXEHASH,fixtureBlobShas=fixture_files,
               historicalFixture=OLD,portableMarkerVerified=True)
    native.write_json(path/INPUT,value)
    with Path(os.environ["GITHUB_OUTPUT"]).open("a") as f:f.write("source="+source+"\n")


def verify_worker(path,source_directory):
    run,attempt=native.current_run()
    s=native.read_json(path/INPUT)
    need(s["workflowRunId"]==run and s["workflowRunAttempt"]==attempt and s["version"]==VERSION and
         s["launcherSource"]==LSOURCE and s["launcherArchiveSha256"]==LHASH and s["launcherExeSha256"]==LEXEHASH and
         s["portableMarkerVerified"] is True and s["historicalFixture"]==OLD,"Incorrect actual qualification snapshot")
    r={"sourceCommit":s["shippingSource"],"archiveSha256":s["shippingArchiveSha256"]}
    verify_shipping(path/"GamePair",r);verify_launcher(path/"LauncherPair")
    need(native.command("git","rev-parse","HEAD",cwd=source_directory)==s["shippingSource"] and
         native.command("git","rev-parse","HEAD^{tree}",cwd=source_directory)==s["shippingTree"],"Wrong actual shipping source checkout")
    for p,h in s["fixtureBlobShas"].items():
        need(native.command("git","rev-parse","HEAD:"+p,cwd=source_directory)==h and native.PROBE_PINS[p]==h,"Wrong historical source writer")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    sub=p.add_subparsers(dest="action",required=True)
    a=sub.add_parser("prepare");a.add_argument("path",type=Path)
    a=sub.add_parser("worker");a.add_argument("path",type=Path);a.add_argument("source_directory",type=Path)
    a=p.parse_args()
    if a.action=="prepare":prepare(a.path)
    else:verify_worker(a.path,a.source_directory)


if __name__=="__main__":main()
