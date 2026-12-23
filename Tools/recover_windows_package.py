#!/usr/bin/env python3
"""Package an authenticated native Windows Player artifact without running Unity again."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import re

from package_game_release import EXE, make_release
from verify_release_pair import verify

FIRST_LOOSE_SOURCE = "d5b3d147c893e370fb3d77565d9f7af709a84b42"


def recover(raw: Path, destination: Path, commit: str, run_id: str) -> dict:
    if not raw.is_dir() or raw.is_symlink() or not re.fullmatch(r"[a-f0-9]{40}", commit) or not re.fullmatch(r"\d{1,20}", run_id):
        raise ValueError("Invalid trusted native artifact inputs")
    receipts = list(raw.rglob("RawPlayerProvenance.json"))
    if receipts:
        if len(receipts) != 1 or receipts[0].is_symlink():
            raise ValueError("Ambiguous native build receipt")
        receipt = json.loads(receipts[0].read_text(encoding="utf-8-sig"))
        if receipt.get("schemaVersion") != 1 or str(receipt.get("nativeRunId")) != run_id or receipt.get("sourceCommit") != commit:
            raise ValueError("Native build receipt does not match authenticated run")
        version = receipt.get("version")
        kind = receipt.get("buildKind")
    elif commit == FIRST_LOOSE_SOURCE and run_id == "51411164223":
        # This one known release workflow predates the raw provenance receipt.
        version, kind = "0.1.0", "release"
    else:
        raise ValueError("A real raw build provenance receipt is required for subsequent recovery")
    if kind not in ("release", "development") or not isinstance(version, str):
        raise ValueError("Invalid original build kind/version")
    players = [p for p in raw.rglob(EXE) if p.is_file() and not p.is_symlink()
               and (p.parent / "UnityPlayer.dll").is_file() and (p.parent / "StreamerLifeTrue_Data").is_dir()]
    if len(players) != 1:
        raise ValueError("Expected exactly one actual Windows Unity Player in the authenticated raw artifact")
    root = players[0].parent
    if receipts and receipts[0].parent == root:
        raise ValueError("Build provenance must remain outside the distributable player tree")
    result = make_release(root, destination, version, commit, development=(kind == "development"))
    verify("game", destination, commit, allow_development=(kind == "development"))
    return result


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--raw-dir", type=Path, required=True)
    p.add_argument("--output-dir", type=Path, required=True)
    p.add_argument("--source", required=True)
    p.add_argument("--native-run-id", required=True)
    args = p.parse_args()
    result = recover(args.raw_dir, args.output_dir, args.source, args.native_run_id)
    print(json.dumps(result, indent=2))
    print("Repackaged actual native player artifact; not a new Unity build or Windows smoke.")


if __name__ == "__main__":
    main()
