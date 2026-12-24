#!/usr/bin/env python3
"""Generate synthetic test careers using the two released C# domains, then read ONLY copies with today's domain."""
import argparse
import io
import os
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

TAGS = {
    "game-0.1.0": "d5b3d147c893e370fb3d77565d9f7af709a84b42",
    "game-0.1.1": "f3db2c20cc42ac15b8c990efaa67cc01deee68c7",
}
ROOT = Path(__file__).resolve().parents[1]
TESTS = Path("Assets/StreamerLife/Simulation/Tests~")


def run(args, **kwargs):
    return subprocess.run(args, check=True, **kwargs)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet", help=".NET 8 SDK executable")
    opts = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="streamer-historical-build-") as td:
        sandbox = Path(td)
        for name, expected in TAGS.items():
            actual = run(["git", "-C", str(ROOT), "rev-parse", name+"^{commit}"], capture_output=True, text=True).stdout.strip()
            if actual != expected:
                raise RuntimeError("Fetch the original released tag before testing: "+name)
            src = sandbox/name
            src.mkdir()
            paths = ["Assets/StreamerLife/Persistence", "Assets/StreamerLife/Simulation"]
            if name.endswith("1.1"):
                paths.append("Assets/StreamerLife/Computer/Formats")
            blob = run(["git", "-C", str(ROOT), "archive", name, "--", *paths], capture_output=True).stdout
            with tarfile.open(fileobj=io.BytesIO(blob)) as archive:
                for item in archive:
                    relative=Path(item.name)
                    if relative.is_absolute() or ".." in relative.parts:
                        raise ValueError(item.name)
                    if item.isdir(): (src/relative).mkdir(exist_ok=True, parents=True)
                    elif item.isfile():
                        dst=src/relative;dst.parent.mkdir(exist_ok=True, parents=True)
                        with dst.open("wb") as f: shutil.copyfileobj(archive.extractfile(item), f)
            shutil.copyfile(ROOT/"Tools/LegacySaveProof/Writer.cs", src/TESTS/"HistoricalSaveWriter.cs")
            project=src/TESTS/"Historical.csproj"
            project.write_text((src/TESTS/"SimulationSmoke.csproj").read_text().replace("<LangVersion>", "<StartupObject>HistoricalSaveWriter</StartupObject><LangVersion>"))
            fixture=sandbox/(name+"-synthetic")
            args=[opts.dotnet,"run","--project",str(project),"-c","Release"]
            if name.endswith("1.1"): args.append("-p:DefineConstants=RELEASE_011")
            env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT="1")
            run(args+["--",str(fixture),name], cwd=ROOT, env=env)
            run([opts.dotnet,"run","--project",str(ROOT/TESTS/"SimulationSmoke.csproj"),"-c","Release","--","--verify-release-save",str(fixture)],cwd=ROOT,env=env)


if __name__ == "__main__":
    main()
