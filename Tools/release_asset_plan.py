#!/usr/bin/env python3
"""Plan a no-overwrite upload to an already authorized, published release."""
from pathlib import Path
import argparse
import hashlib
import json
import re

EXPECTED = {"StreamerLifeTrue-Windows-x64.zip", "streamerlifetrue-win-x64.json"}

# This verifier controls only the two mandatory full-build assets. Delta publication is
# separate and cannot alter them. Existing official supplemental names must not poison a retry.
SUPPLEMENTAL = {"streamerlifetrue-files-win-x64.json","streamerlifetrue-patch-win-x64.json","StreamerLifeTrue-Windows-x64-patch.zip"}

def plan(directory: Path, release: dict, tag: str) -> list[str]:
    if release.get("tag_name") != tag or release.get("draft") is not False or release.get("prerelease") is not False:
        raise ValueError("Expected the exact published ordinary game release")
    if not directory.is_dir() or directory.is_symlink() or {p.name for p in directory.iterdir()} != EXPECTED:
        raise ValueError("Expected exactly the already verified game ZIP+manifest")
    expected = {}
    for item in directory.iterdir():
        if not item.is_file() or item.is_symlink():
            raise ValueError("Non-regular release pair file")
        h = hashlib.sha256()
        with item.open("rb") as f:
            for part in iter(lambda: f.read(1024 * 1024), b""):
                h.update(part)
        expected[item.name] = (item.stat().st_size, "sha256:"+h.hexdigest())
    present = set()
    supplementary = set()
    for asset in release.get("assets", []):
        name = asset.get("name")
        if name in SUPPLEMENTAL:
            if name in supplementary or asset.get("state")!="uploaded" or type(asset.get("size")) is not int or asset["size"]<=0 or not re.fullmatch(r"sha256:[0-9a-f]{64}",asset.get("digest") or ""):
                raise ValueError("Unverified or duplicate optional delta asset")
            supplementary.add(name)
            continue
        if name not in expected or name in present:
            raise ValueError("Unexpected or duplicate asset; refusing to alter existing release")
        if asset.get("state") != "uploaded" or (asset.get("size"), asset.get("digest")) != expected[name]:
            raise ValueError("An existing asset is different; never replace it")
        present.add(name)
    missing = sorted(EXPECTED - present)
    if missing and supplementary:
        raise ValueError("Supplemental assets exist before full release pair")
    if missing and release.get("immutable") is True:
        raise ValueError("Incomplete immutable release; cannot add or replace assets")
    return missing


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--directory", type=Path, required=True)
    parser.add_argument("--release-json", type=Path, required=True)
    parser.add_argument("--tag", required=True)
    args = parser.parse_args()
    print(json.dumps(plan(args.directory, json.loads(args.release_json.read_text()), args.tag)))


if __name__ == "__main__":
    main()
