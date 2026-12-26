#!/usr/bin/env python3
"""Run the genuine public portable update using the exact released 1.2.1 source.

The driver compiles only the released managed updater files; never runs the
Windows executable or reads a real user profile. All installation data is inert,
generated in the driver's separate disposable directory.
"""
import argparse
import hashlib
import sys
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

SOURCE="dce87a9d100c50820cfc130308472b77dbc4d3d8"
TAG="launcher-1.2.1"
FILES=("ArchiveInstall.cs","DeltaContract.cs","DeltaInstall.cs","InstallStore.cs",
       "PortableGameDirectory.cs","PortableStartup.cs","PollPlan.cs","ReleaseContract.cs",
       "ReleaseClient.cs","ReleaseClient.Poll.cs","ReleaseClient.Delta.cs","TrustedStart.cs")


def git(repo,*args):
    return subprocess.check_output(["git","-C",str(repo),*args])


def prepare(repo,root):
    actual=git(repo,"rev-parse",TAG+"^{commit}").decode().strip()
    if actual!=SOURCE:
        raise ValueError("The exact immutable official launcher-1.2.1 git tag is required.")
    src=root/"Launcher"/"Source"
    src.mkdir(parents=True)
    for filename in FILES:
        data=git(repo,"show",SOURCE+":Launcher/Source/"+filename)
        if not data:
            raise ValueError("Missing exact released source: "+filename)
        (src/filename).write_bytes(data)
    here=Path(__file__).resolve().parent
    for name in ("Program.cs","consumer.csproj"):
        shutil.copyfile(here/name,root/name)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("base_zip",type=Path);p.add_argument("base_version",choices=("0.1.1","0.1.2","0.1.3"))
    p.add_argument("target_zip",type=Path);p.add_argument("target_version",choices=("0.1.2","0.1.3","0.1.4"))
    p.add_argument("target_commit");p.add_argument("target_sha");p.add_argument("target_size",type=int)
    p.add_argument("transfer",choices=("patch","full"));p.add_argument("portable",choices=("true","false"))
    p.add_argument("patch_size",type=int,nargs="?");p.add_argument("patch_sha",nargs="?")
    p.add_argument("--repo",type=Path,default=Path(__file__).resolve().parents[2])
    p.add_argument("--dotnet",default=os.environ.get("DOTNET","dotnet"))
    a=p.parse_args()
    base=a.base_zip.resolve(strict=True);target=a.target_zip.resolve(strict=True)
    if not base.is_file() or not target.is_file():
        raise ValueError("Expected two authenticated local official full ZIPs.")
    if (a.transfer=="patch")!=(a.patch_size is not None and a.patch_sha is not None):
        raise ValueError("Exact patch size and digest are required for patch mode only.")
    if a.transfer=="full" and (a.patch_size is not None or a.patch_sha is not None):
        raise ValueError("Full-only mode may not carry patch coordinates.")
    with tempfile.TemporaryDirectory(prefix="stl-managed-public-121-driver-") as tmp:
        root=Path(tmp);prepare(a.repo.resolve(),root)
        env=dict(os.environ,DOTNET_CLI_HOME=str(root/"dotnet-home"),DOTNET_CLI_TELEMETRY_OPTOUT="1",
                 DOTNET_GENERATE_ASPNET_CERTIFICATE="false",DOTNET_CLI_USE_MSBUILD_SERVER="0",MSBUILDDISABLENODEREUSE="1")
        if a.base_version=="0.1.3":
            # The .4 update must exercise an already migrated adjacent
            # 0.1.3 Save, not merely a fresh v5 LocalLow import. Verify the
            # reviewed domain-writer files before generating inert v6 data.
            repo=a.repo.resolve()
            for name,expected in (
                ("Tools/prepare_native_existing_fixture.py","feeb5bc94e621fa4ee0584495f1a7896eca5da32"),
                ("Tools/LegacySaveProof/ExistingV6Writer.cs","a4575fe6c443c98529109979f7277f0b89f1c2a5")):
                data=(repo/name).read_bytes()
                actual=hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()
                if actual!=expected:raise ValueError("Historical .3 fixture source differs from reviewed exact version")
            existing=root/"existing-v6-fixture"
            subprocess.run([sys.executable,str(repo/"Tools/prepare_native_existing_fixture.py"),str(existing),"--dotnet",a.dotnet],
                           check=True,cwd=root.parent,env=env)
            env["STL_SYNTHETIC_EXISTING_FIXTURE"]=str(existing)
        subprocess.run([a.dotnet,"build",str(root/"consumer.csproj"),"-c","Release","--disable-build-servers",
                        "-p:UseSharedCompilation=false","-warnaserror"],check=True,cwd=root.parent,env=env)
        coordinates=[str(base),a.base_version,str(target),a.target_version,a.target_commit,
                     a.target_sha,str(a.target_size),a.transfer,a.portable]
        if a.transfer=="patch":
            coordinates.extend((str(a.patch_size),a.patch_sha))
        subprocess.run([a.dotnet,str(root/"bin"/"Release"/"net8.0"/"consumer.dll"),*coordinates],
                       check=True,cwd=root.parent,env=env)


if __name__=="__main__":
    main()
