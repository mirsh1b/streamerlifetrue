#!/usr/bin/env python3
"""Run exact released 0.1.3 and current C# domains against one new disposable fixture; no Unity."""
import argparse
import io
import os
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile
from xml.sax.saxutils import escape

RELEASE = "12a1a1578ba5de275255fbd7fe28c560110abc57"
ROOT = Path(__file__).resolve().parents[1]
SOURCE = [
    "Assets/StreamerLife/Persistence",
    "Assets/StreamerLife/Simulation",
    "Assets/StreamerLife/Computer/Formats",
]
FORMATS = ["FormatActivity", "TimedFormatActivity", "SoundWorkshopRun", "ResultReviewRun", "ChannelQuestionsRun"]


def run(args, **kwargs):
    return subprocess.run(args, check=True, **kwargs)


def build(dotnet, source, destination, legacy, env):
    destination.mkdir()
    # Compile only exact production domain sources and our anonymous fixture entry point.
    files = [str(p) for base in SOURCE[:2] for p in sorted((source / base).glob("*.cs"))]
    files += [str(source / SOURCE[2] / (name + ".cs")) for name in FORMATS]
    shutil.copyfile(ROOT / "Tools/EncoderCompatibility/Program.cs", destination / "Program.cs")
    files.append(str(destination / "Program.cs"))
    project = destination / "Proof.csproj"
    includes = "\n".join(f'<Compile Include="{escape(path)}"/>' for path in files)
    project.write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework>'
        '<OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
        '<LangVersion>9.0</LangVersion>'
        + ('<DefineConstants>LEGACY_013</DefineConstants>' if legacy else '')
        + '</PropertyGroup><ItemGroup>' + includes + '</ItemGroup></Project>',
        encoding="utf-8",
    )
    (destination / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf-8")
    run([dotnet, "build", str(project), "-c", "Release", "--disable-build-servers", "-p:UseSharedCompilation=false"], cwd=destination, env=env)
    return destination / "bin/Release/net8.0/Proof.dll"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet")
    opts = parser.parse_args()
    # Require the exact original source object, never substitute today's compiled domain.
    actual = run(["git", "-C", str(ROOT), "rev-parse", RELEASE + "^{commit}"], capture_output=True, text=True).stdout.strip()
    if actual != RELEASE:
        raise RuntimeError("Exact released source required")
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER="1")
    with tempfile.TemporaryDirectory(prefix="stl-encoder-compat-") as temp:
        base = Path(temp)
        old_source = base / "old-source"
        old_source.mkdir()
        blob = run(["git", "-C", str(ROOT), "archive", RELEASE, "--", *SOURCE], capture_output=True).stdout
        with tarfile.open(fileobj=io.BytesIO(blob)) as archive:
            for item in archive:
                relative = Path(item.name)
                if relative.is_absolute() or ".." in relative.parts:
                    raise RuntimeError("Unexpected historical path")
                if item.isdir():
                    (old_source / relative).mkdir(parents=True, exist_ok=True)
                elif item.isfile():
                    dest = old_source / relative
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    with dest.open("wb") as file:
                        shutil.copyfileobj(archive.extractfile(item), file)
        old = build(opts.dotnet, old_source, base / "old-build", True, env)
        new = build(opts.dotnet, ROOT, base / "new-build", False, env)
        slot = base / "new-isolated-career"
        for assembly, mode in [(old, "write-old"), (new, "upgrade"), (old, "read-high-with-old"), (new, "reopen-after-old-write")]:
            run([opts.dotnet, str(assembly), mode, str(slot)], cwd=base, env=env)
        print("PASS: exact historical 0.1.3 -> premium -> historical -> premium, no actual player data or Unity.")


if __name__ == "__main__":
    main()
