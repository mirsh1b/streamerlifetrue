#!/usr/bin/env python3
"""Check the frozen 0.1.2 source -> this checkout in synthetic temporary save slots only."""
import argparse
import hashlib
import io
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
RC4 = "fe217ff284186297bbe9f70977a4b487fdfee64c"
GAME = Path("Assets/StreamerLife")
FORMATS = ("FormatActivity", "TimedFormatActivity", "SoundWorkshopRun", "ResultReviewRun", "ChannelQuestionsRun")


def frozen_sources(destination):
    # Import only regular C# source from the exact originally qualified revision.
    data = subprocess.check_output(["git", "archive", RC4, "--", str(GAME/"Persistence"), str(GAME/"Simulation"), str(GAME/"Computer/Formats")], cwd=ROOT)
    with tarfile.open(fileobj=io.BytesIO(data)) as archive:
        for entry in archive:
            rel = Path(entry.name)
            if rel.is_absolute() or ".." in rel.parts:
                raise ValueError("invalid historical path")
            if entry.isfile() and rel.suffix == ".cs":
                target = destination/rel
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(archive.extractfile(entry).read())


def build_and_run(sdk, project_dir, source, slot, historical):
    project_dir.mkdir()
    project = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
    settings = ET.SubElement(project,"PropertyGroup")
    for tag, value in [("TargetFramework","net8.0"),("OutputType","Exe"),("LangVersion","9.0"),
                       ("EnableDefaultCompileItems","false"),("DefineConstants","OLD" if historical else "NEW")]:
        ET.SubElement(settings,tag).text=value
    items = ET.SubElement(project,"ItemGroup")
    for path in [ROOT/"Tools/LegacySaveProof/Qualified012.cs",source/GAME/"Simulation/*.cs",source/GAME/"Persistence/*.cs",
                 *(source/GAME/f"Computer/Formats/{name}.cs" for name in FORMATS)]:
        ET.SubElement(items,"Compile",Include=str(path))
    file = project_dir/"Probe.csproj"
    ET.ElementTree(project).write(file,encoding="utf-8",xml_declaration=True)
    shutil.copyfile(ROOT/GAME/"Simulation/Tests~/NuGet.Config",project_dir/"NuGet.Config")
    subprocess.run([sdk,"run","--project",str(file),"-c","Release","--",str(slot)],check=True,cwd=project_dir)


def snapshot(path):
    return {p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in path.iterdir() if p.is_file()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet",default="dotnet",help=".NET 8 SDK executable")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="streamer-qualified-012-") as temporary:
        temp = Path(temporary)
        frozen_sources(temp/"frozen")
        old = temp/"old-synthetic-slot"
        build_and_run(args.dotnet,temp/"writer",temp/"frozen",old,True)
        before = snapshot(old)
        copy = temp/"copy-for-upgrade"
        shutil.copytree(old,copy)
        build_and_run(args.dotnet,temp/"reader",ROOT,copy,False)
        if before != snapshot(old):
            raise RuntimeError("source fixture changed during migration")
        print("Historical slot, backup and expectation file remain unchanged.")


if __name__ == "__main__":
    main()
