#!/usr/bin/env python3
"""Generate a labelled fixture using the immutable v5 source, then verify a copy using v6."""
import argparse
from pathlib import Path
import subprocess
import tempfile
import shutil
import tarfile
import io

SOURCE = "aa20915e9856de7ebf3dd83990936825b5cba6de"
ROOT = Path(__file__).resolve().parents[1]
TESTS = Path("Assets/StreamerLife/Simulation/Tests~")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--dotnet",default="dotnet")
    args=p.parse_args()
    with tempfile.TemporaryDirectory(prefix="stl-v5-wallet-") as temp:
        work=Path(temp);old=work/"old";old.mkdir()
        archive=subprocess.check_output(["git","-C",str(ROOT),"archive",SOURCE,"--",
            "Assets/StreamerLife/Persistence","Assets/StreamerLife/Simulation","Assets/StreamerLife/Computer/Formats"])
        with tarfile.open(fileobj=io.BytesIO(archive)) as tar:
            for member in tar:
                name=Path(member.name)
                if name.is_absolute() or ".." in name.parts: raise ValueError(name)
                path=old/name
                if member.isdir():path.mkdir(parents=True,exist_ok=True)
                elif member.isfile():
                    path.parent.mkdir(parents=True,exist_ok=True)
                    with path.open("wb") as f:shutil.copyfileobj(tar.extractfile(member),f)
        project=old/TESTS/"HistoricalWallet.csproj"
        shutil.copyfile(ROOT/"Tools/LegacySaveProof/WalletV5Writer.cs",old/TESTS/"HistoricalWalletWriter.cs")
        project.write_text((old/TESTS/"SimulationSmoke.csproj").read_text().replace(
            "<LangVersion>","<StartupObject>WalletV5Writer</StartupObject><LangVersion>"))
        fixture=work/"synthetic"
        subprocess.run([args.dotnet,"run","--project",str(project),"-c","Release","--",str(fixture)],check=True)
        subprocess.run([args.dotnet,"run","--project",str(ROOT/TESTS/"SimulationSmoke.csproj"),"-c","Release","--",
                        "--verify-wallet-v5",str(fixture)],check=True)
if __name__=="__main__":main()
