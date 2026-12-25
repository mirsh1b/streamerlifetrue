#!/usr/bin/env python3
"""Create synthetic old-release saves only from an immutable released Git tag. No existing profile is read."""
import argparse
import io
import os
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[1]
TAG = "game-0.1.2"
SHA = "8cf311a6fb1285890b7c2878e0400a05059bf88d"
SECTIONS = ["Assets/StreamerLife/Persistence", "Assets/StreamerLife/Simulation", "Assets/StreamerLife/Computer/Formats"]
PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
<ItemGroup><Compile Include="BrandV5Writer.cs;Assets/StreamerLife/Persistence/*.cs;Assets/StreamerLife/Simulation/*.cs"/>
<Compile Include="Assets/StreamerLife/Computer/Formats/FormatActivity.cs;Assets/StreamerLife/Computer/Formats/TimedFormatActivity.cs;Assets/StreamerLife/Computer/Formats/SoundWorkshopRun.cs;Assets/StreamerLife/Computer/Formats/ResultReviewRun.cs;Assets/StreamerLife/Computer/Formats/ChannelQuestionsRun.cs"/></ItemGroup></Project>"""

def prepare(output, dotnet="dotnet"):
    target = output.resolve()
    if output.is_symlink() or target == ROOT or ROOT in target.parents or target.exists() or not target.parent.is_dir():
        raise ValueError("Supply a NEW isolated result folder outside the checkout.")
    actual = subprocess.check_output(["git", "rev-parse", TAG + "^{commit}"], cwd=ROOT, text=True).strip()
    if actual != SHA:
        raise ValueError("Fetch the original immutable official tag game-0.1.2; unexpected SHA.")
    with tempfile.TemporaryDirectory(prefix="stl-brand-old-domain-") as tmp:
        scratch = Path(tmp)
        bundle = subprocess.check_output(["git", "archive", SHA, "--", *SECTIONS], cwd=ROOT)
        with tarfile.open(fileobj=io.BytesIO(bundle)) as archive:
            for item in archive:
                name = Path(item.name)
                if name.is_absolute() or ".." in name.parts or not (item.isfile() or item.isdir()):
                    raise ValueError("Unsafe historical path: " + item.name)
                dst = scratch / name
                if item.isdir():
                    dst.mkdir(parents=True, exist_ok=True)
                else:
                    dst.parent.mkdir(parents=True, exist_ok=True)
                    with dst.open("xb") as f:
                        shutil.copyfileobj(archive.extractfile(item), f)
        shutil.copyfile(ROOT / "Tools/LegacySaveProof/BrandV5Writer.cs", scratch / "BrandV5Writer.cs")
        project = scratch / "BrandV5Writer.csproj"
        project.write_text(PROJECT, encoding="utf-8")
        # Avoid long-lived compiler/MSBuild processes locking the temporary
        # source directory on Windows (observed WinError32 after a successful writer).
        # Compile the exact historical sources, then run the produced DLL from
        # outside the scratch directory, without shared build servers.
        env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_CLI_USE_MSBUILD_SERVER="0", MSBUILDDISABLENODEREUSE="1")
        compiled = scratch / "compiled"
        subprocess.run([dotnet, "build", str(project), "-c", "Release", "--disable-build-servers",
                        "-p:UseSharedCompilation=false", "--output", str(compiled)],
                       check=True, cwd=scratch.parent, env=env)
        subprocess.run([dotnet, str(compiled / "BrandV5Writer.dll"), str(target)],
                       check=True, cwd=scratch.parent, env=env)
if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--dotnet", default="dotnet")
    args = parser.parse_args()
    prepare(args.output, args.dotnet)
