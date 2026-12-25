#!/usr/bin/env python3
"""Create a fresh synthetic existing v6 portable Save only from immutable official game-0.1.3."""
import argparse
import io
import os
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[1]
TAG = "game-0.1.3"
SHA = "12a1a1578ba5de275255fbd7fe28c560110abc57"
SECTIONS = ["Assets/StreamerLife/Persistence", "Assets/StreamerLife/Simulation", "Assets/StreamerLife/Computer/Formats"]
PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
<ItemGroup><Compile Include="ExistingV6Writer.cs;Assets/StreamerLife/Persistence/*.cs;Assets/StreamerLife/Simulation/*.cs"/>
<Compile Include="Assets/StreamerLife/Computer/Formats/FormatActivity.cs;Assets/StreamerLife/Computer/Formats/TimedFormatActivity.cs;Assets/StreamerLife/Computer/Formats/SoundWorkshopRun.cs;Assets/StreamerLife/Computer/Formats/ResultReviewRun.cs;Assets/StreamerLife/Computer/Formats/ChannelQuestionsRun.cs"/></ItemGroup></Project>"""


def prepare(output, dotnet="dotnet"):
    target=output.resolve()
    if output.is_symlink() or target==ROOT or ROOT in target.parents or target.exists() or not target.parent.is_dir():
        raise ValueError("Supply a NEW isolated result folder outside the checkout.")
    actual=subprocess.check_output(["git","rev-parse",TAG+"^{commit}"],cwd=ROOT,text=True).strip()
    if actual!=SHA:
        raise ValueError("Fetch the original immutable official tag game-0.1.3; unexpected SHA.")
    with tempfile.TemporaryDirectory(prefix="stl-existing-v6-domain-") as tmp:
        scratch=Path(tmp)
        bundle=subprocess.check_output(["git","archive",SHA,"--",*SECTIONS],cwd=ROOT)
        with tarfile.open(fileobj=io.BytesIO(bundle)) as archive:
            for item in archive:
                name=Path(item.name)
                if name.is_absolute() or ".." in name.parts or not (item.isfile() or item.isdir()):
                    raise ValueError("Unsafe historical source path")
                dst=scratch/name
                if item.isdir():dst.mkdir(parents=True,exist_ok=True)
                else:
                    dst.parent.mkdir(parents=True,exist_ok=True)
                    with dst.open("xb") as f:shutil.copyfileobj(archive.extractfile(item),f)
        shutil.copyfile(ROOT/"Tools/LegacySaveProof/ExistingV6Writer.cs",scratch/"ExistingV6Writer.cs")
        project=scratch/"ExistingV6Writer.csproj";project.write_text(PROJECT,encoding="utf-8")
        env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT="1",DOTNET_CLI_USE_MSBUILD_SERVER="0",MSBUILDDISABLENODEREUSE="1")
        compiled=scratch/"compiled"
        subprocess.run([dotnet,"build",str(project),"-c","Release","--disable-build-servers",
                        "-p:UseSharedCompilation=false","--output",str(compiled)],check=True,cwd=scratch.parent,env=env)
        subprocess.run([dotnet,str(compiled/"ExistingV6Writer.dll"),str(target)],check=True,cwd=scratch.parent,env=env)


if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("output",type=Path);p.add_argument("--dotnet",default="dotnet")
    a=p.parse_args();prepare(a.output,a.dotnet)
