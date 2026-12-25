"""Prepare one verified public neutral presenter for a PRIVATE developer/player test.
No network, repository upload, CI integration, Unity Resources writes, or owner-file lookup.
Supply the publisher's exact rigged GLB, downloaded separately, and a new directory outside the checkout.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import shutil

CODE=Path(__file__).resolve().parent
ROOT=CODE.parents[1]
SOURCE_URL="https://grab3d.com/dl/man-in-t-shirt-rigged/man-in-t-shirt-rigged.glb"
SOURCE_PAGE="https://grab3d.com/models/characters/man-in-t-shirt/"
SOURCE_BYTES=13_316_320
SOURCE_SHA="fd28741177f5dda9942aa444b3035d11d07d80f7b70044445ececb1586d98d5f"
NOTICE="Grab3D — Man in T-Shirt and Jeans; CC0 1.0. AI-assisted Meshy base, cleaned/rigged in Blender. Original motion clips excluded; reduced mesh and game seating authored for Streamer Life."
def sha(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        while block:=f.read(1024*1024):h.update(block)
    return h.hexdigest()

def prepare(source,target,blender,dotnet,version):
    if version not in (2,3,4): raise ValueError("Unsupported STAC target.")
    source=source.resolve(strict=True)
    target=target.resolve()
    if target==ROOT or ROOT in target.parents or target.exists() or not target.parent.is_dir():
        raise ValueError("Choose a NEW directory outside the repository, with an existing parent.")
    if not source.is_file() or source.stat().st_size!=SOURCE_BYTES or sha(source)!=SOURCE_SHA:
        raise ValueError("Not the pinned, public Grab3D rigged source. Do not substitute another or a personal model.")
    with tempfile.TemporaryDirectory(prefix="neutral-presenter-",dir=target.parent) as d:
        stage=Path(d)
        # Keep authoring outputs private and separate from all source inputs and public git history.
        reduced=stage/"reduced.glb"
        result=stage/"Presenter.studioactor"
        unsub=lambda *args:subprocess.check_call([str(a) for a in args],cwd=stage)
        unsub(blender,"-b","-t","2","--disable-autoexec","-P",CODE/"reduce_studio_glb.py","--",source,reduced)
        args=[sys.executable,CODE/"pack_studio_actor.py",reduced,result]
        if version>=3:args.append("--alpha" if version==4 else "--pbr")
        unsub(*args)
        check=[dotnet,"run","--project",CODE/"Checks/ActorChecks.csproj","-c","Release","--"]
        if version==4:check.append("--neutral-source-material")
        unsub(*check,result)
        fingerprint=sha(result)
        receipt={"source_page":SOURCE_PAGE,"source_url":SOURCE_URL,"license":"CC0-1.0",
                 "license_url":"https://creativecommons.org/publicdomain/zero/1.0/legalcode",
                 "source_bytes":SOURCE_BYTES,"source_sha256":SOURCE_SHA,
                 "origin":NOTICE,"reduced_sha256":sha(reduced),
                 "format":f"STAC{version}","output_bytes":result.stat().st_size,
                 "output_sha256":fingerprint,"validation":"Passed local ActorChecks; NOT an actual Unity/Windows frame"}
        # Never overwrite a user's existing data. This uncopied directory is just a local test candidate.
        target.mkdir()
        with (target/"Presenter.studioactor").open("xb") as f,result.open("rb") as source_result:shutil.copyfileobj(source_result,f)
        (target/"receipt.json").write_text(json.dumps(receipt,indent=2)+"\n",encoding="utf-8")
        print(json.dumps(receipt,indent=2))
if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("source",type=Path);p.add_argument("new_private_dir",type=Path)
    p.add_argument("--blender",default="blender");p.add_argument("--dotnet",default="dotnet")
    v=p.add_mutually_exclusive_group()
    v.add_argument("--compat-stac2",dest="version",action="store_const",const=2,help="Legacy albedo-only, single-sided Player format")
    v.add_argument("--compat-stac3",dest="version",action="store_const",const=3,help="Legacy PBR, single-sided Player format")
    p.set_defaults(version=4)
    a=p.parse_args()
    prepare(a.source,a.new_private_dir,a.blender,a.dotnet,a.version)
