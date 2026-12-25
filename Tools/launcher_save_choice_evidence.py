#!/usr/bin/env python3
"""Authenticate exact marked ordinary 0.1.3 or 0.1.4 Player and exact published launcher 1.2.1.
Only a trusted-main diagnostic request; no build, release, signal, or real-user profile.
"""
import argparse
import json
import os
from pathlib import Path
import subprocess
import urllib.request

import native_storage_evidence as native
import qualified_portable_game as qualified
import shipping_native_evidence as shipping
from verify_release_pair import verify

ORDINARY_VERSIONS=frozenset(("0.1.3","0.1.4"))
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
         type(value["schemaVersion"]) is int and value["schemaVersion"]==1 and value["action"]=="verify-only" and isinstance(value["version"],str) and value["version"] in ORDINARY_VERSIONS and
         all(native.positive_int(value[k]) for k in ("shippingBuildRun","shippingWarpRun")) and value["shippingBuildRun"]!=value["shippingWarpRun"] and
         qualified.hex_value(value["sourceCommit"],qualified.HEX40) and qualified.hex_value(value["archiveSha256"]),
         "Deliberate exact marked ordinary game 0.1.3 or 0.1.4 read-only qualification request required")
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
    need(isinstance(r.get("version"),str) and r["version"] in ORDINARY_VERSIONS,"Expected exact reviewed ordinary version")
    m=verify("game",path,r["sourceCommit"],expect_portable=True)
    need(m["version"]==r["version"] and m["buildKind"]=="release" and m["sha256"]==r["archiveSha256"] and
         m.get("portableSave") is True,"Not exact marked ordinary shipping game")
    return m


FIXTURE_PATHS=("Tools/prepare_native_brand_fixture.py","Tools/LegacySaveProof/BrandV5Writer.cs")
EXISTING_V6_FIXTURE_PINS={
    "Tools/prepare_native_existing_fixture.py": "feeb5bc94e621fa4ee0584495f1a7896eca5da32",
    "Tools/LegacySaveProof/ExistingV6Writer.cs": "a4575fe6c443c98529109979f7277f0b89f1c2a5"
}
SNAPSHOT_KEYS={"schemaVersion","repo","workflowRunId","workflowRunAttempt","version","shippingSource","shippingTree",
               "shippingBuildRun","shippingBuildRunAttempt","shippingWarpRun","shippingWarpRunAttempt",
               "shippingArchiveSha256","shippingArchiveSize","shippingArtifactId","shippingArtifactSha256",
               "launcherVersion","launcherSource","launcherArchiveSha256","launcherExeSha256","fixtureDevelopmentVersion",
               "fixtureBlobShas","historicalFixture","portableMarkerVerified"}


def fixture_pins(development_version):
    # The historical writer is compiled from the immutable 0.1.2 tag, but its
    # reviewed wrapper must be the exact qualifying Development source. RC4/RC5
    # include the verified nonzero registry/compiler fixture correction, not
    # the old RC2 wrapper. No arbitrary fixture files are accepted.
    need(qualified.win_identity.required(development_version),"Legacy diagnostic fixtures may not authorize a marked shipping game")
    pins=native.probe_pins(development_version)
    result={p:pins[p] for p in FIXTURE_PATHS}
    if native.ordinary_game_version(development_version)=="0.1.4":
        result.update(EXISTING_V6_FIXTURE_PINS)
    return result


def validate_snapshot(s,run,attempt):
    need(type(s) is dict and set(s)==SNAPSHOT_KEYS and type(s.get("schemaVersion")) is int and s["schemaVersion"]==1 and
         s["repo"]==native.REPO and s["workflowRunId"]==run and s["workflowRunAttempt"]==attempt and isinstance(s["version"],str) and s["version"] in ORDINARY_VERSIONS and
         all(native.positive_int(s[k]) for k in ("workflowRunId","workflowRunAttempt","shippingBuildRun","shippingBuildRunAttempt",
              "shippingWarpRun","shippingWarpRunAttempt","shippingArchiveSize","shippingArtifactId")) and
         s["shippingBuildRun"]!=s["shippingWarpRun"] and qualified.hex_value(s["shippingSource"],qualified.HEX40) and
         qualified.hex_value(s["shippingTree"],qualified.HEX40) and qualified.hex_value(s["shippingArchiveSha256"]) and
         qualified.artifact_digest(s["shippingArtifactSha256"]) and
         s["launcherVersion"]==LVER and s["launcherSource"]==LSOURCE and s["launcherArchiveSha256"]==LHASH and
         s["launcherExeSha256"]==LEXEHASH and s["portableMarkerVerified"] is True and s["historicalFixture"]==OLD and
         isinstance(s["fixtureDevelopmentVersion"],str) and s["fixtureDevelopmentVersion"] in native.SUPPORTED_VERSIONS and
         native.ordinary_game_version(s["fixtureDevelopmentVersion"])==s["version"] and
         s["fixtureBlobShas"]==fixture_pins(s["fixtureDevelopmentVersion"]),
         "Incorrect exact shipping and reviewed synthetic fixture qualification snapshot")
    return s


def prepare(path):
    run,attempt=native.current_run()
    need(os.environ.get("GITHUB_EVENT_NAME")=="push","Only explicit trusted-main diagnostic receipt")
    r=request(native.read_json(REQ))
    source=r["sourceCommit"];version=r["version"]
    build_id,warp_id=r["shippingBuildRun"],r["shippingWarpRun"]
    need(not path.exists() and not path.is_symlink(),"Expected new pinned input")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    need(qualified.authorized(version,source,required=True),"No true native storage qualification for this shipping marker")
    record=qualified.record_at(source,qualified.RECORD+version+".json")
    qualified.validate_record(record,version)
    dev_version=record["developmentVersion"]
    need(native.ordinary_game_version(dev_version)==version,"Reviewed Development fixture does not belong to requested ordinary version")
    fixture_files=fixture_pins(dev_version)
    actual={p:native.command("git","rev-parse",source+":"+p) for p in fixture_files}
    need(actual==fixture_files,"Reviewed exact historical synthetic writer changed")
    path.mkdir()
    m,a,binding=shipping.prepare_shipping_pair(source,version,r["archiveSha256"],build_id,warp_id,path/"GamePair",expect_portable=True)
    need(type(binding) is dict and m.get("portableSave") is True,"Marked game requires exact ordinary shipping boot proof")
    download_launcher(path/"LauncherPair")
    value=dict(schemaVersion=1,repo=native.REPO,workflowRunId=run,workflowRunAttempt=attempt,version=version,
               shippingSource=source,shippingTree=native.command("git","rev-parse",source+"^{tree}"),shippingBuildRun=build_id,
               shippingBuildRunAttempt=binding["buildRunAttempt"],shippingWarpRun=warp_id,
               shippingWarpRunAttempt=binding["workflowRunAttempt"],shippingArchiveSha256=m["sha256"],shippingArchiveSize=m["sizeBytes"],
               shippingArtifactId=a["id"],shippingArtifactSha256=a["digest"],launcherVersion=LVER,
               launcherSource=LSOURCE,launcherArchiveSha256=LHASH,launcherExeSha256=LEXEHASH,
               fixtureDevelopmentVersion=dev_version,fixtureBlobShas=fixture_files,historicalFixture=OLD,portableMarkerVerified=True)
    validate_snapshot(value,run,attempt)
    native.write_json(path/INPUT,value)
    scenarios=["yes","cancel","no"]+(["existing"] if version=="0.1.4" else [])
    with Path(os.environ["GITHUB_OUTPUT"]).open("a") as f:
        f.write("source="+source+"\n")
        f.write("scenarios="+json.dumps(scenarios,separators=(",",":"))+"\n")


def verify_worker(path,source_directory):
    run,attempt=native.current_run()
    s=validate_snapshot(native.read_json(path/INPUT),run,attempt)
    version=s["version"];r={"sourceCommit":s["shippingSource"],"archiveSha256":s["shippingArchiveSha256"],"version":version}
    m=verify_shipping(path/"GamePair",r);verify_launcher(path/"LauncherPair")
    need(m.get("sizeBytes")==s["shippingArchiveSize"],"Shipping full ZIP size no longer binds native boot")
    need(native.command("git","rev-parse","HEAD",cwd=source_directory)==s["shippingSource"] and
         native.command("git","rev-parse","HEAD^{tree}",cwd=source_directory)==s["shippingTree"] and
         not native.command("git","status","--porcelain","--untracked-files=no",cwd=source_directory),
         "Wrong actual shipping source checkout")
    record=json.loads(native.command("git","show","HEAD:"+qualified.RECORD+version+".json",cwd=source_directory))
    qualified.validate_record(record,version)
    need(record["developmentVersion"]==s["fixtureDevelopmentVersion"],"Synthetic writer version is not the committed shipping qualification")
    for p,h in s["fixtureBlobShas"].items():
        need(native.command("git","rev-parse","HEAD:"+p,cwd=source_directory)==h,"Wrong historical source writer")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    sub=p.add_subparsers(dest="action",required=True)
    a=sub.add_parser("prepare");a.add_argument("path",type=Path)
    a=sub.add_parser("worker");a.add_argument("path",type=Path);a.add_argument("source_directory",type=Path)
    a=p.parse_args()
    if a.action=="prepare":prepare(a.path)
    else:verify_worker(a.path,a.source_directory)


if __name__=="__main__":main()
