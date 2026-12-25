#!/usr/bin/env python3
"""Package a real already-built Windows Unity player; never builds or publishes a release."""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import struct
import subprocess
import tempfile
import zipfile

import qualified_portable_game as portable
import windows_game_identity as identity

ARCHIVE = "StreamerLifeTrue-Windows-x64.zip"
MANIFEST = "streamerlifetrue-win-x64.json"
EXE = "StreamerLifeTrue.exe"
REPO = "mirsh1b/streamerlifetrue"
MAX_RELEASE_ASSET = 2 * 1024**3 - 1
SEMVER = re.compile(r"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?$")


def is_windows_x64(path: Path) -> bool:
    if not path.is_file() or path.is_symlink() or path.stat().st_size < 128:
        return False
    with path.open("rb") as stream:
        if stream.read(2) != b"MZ":
            return False
        stream.seek(0x3C)
        header = struct.unpack("<I", stream.read(4))[0]
        if header < 0x40 or header > path.stat().st_size - 26:
            return False
        stream.seek(header)
        if stream.read(4) != b"PE\0\0" or stream.read(2) != b"\x64\x86":
            return False
        stream.seek(header + 24)
        return stream.read(2) == b"\x0b\x02"


def validate_build(source: Path) -> list[Path]:
    if not source.is_dir() or source.is_symlink():
        raise ValueError("Build directory missing or unsafe")
    for name in (EXE, "UnityPlayer.dll"):
        if not is_windows_x64(source / name):
            raise ValueError(f"{name} must be a Windows x64 PE binary.")
    if not (source / "StreamerLifeTrue_Data/globalgamemanagers").is_file() and (source / "StreamerLifeTrue_Data/data.unity3d").is_file():
        raise ValueError("Unity built compressed data.unity3d. Current launcher 1.1.2 requires actual loose globalgamemanagers; build without CompressWithLz4. Do not invent the missing file.")
    required = ["StreamerLifeTrue_Data/globalgamemanagers", "StreamerLifeTrue_Data/Managed/StreamerLifeTrue.Runtime.dll", "ThirdPartyNotices.txt"]
    for file in required:
        path = source / file
        if not path.is_file() or path.stat().st_size <= 0 or path.is_symlink():
            raise ValueError(f"Missing real player data: {file}")
    if not (source / "MonoBleedingEdge").is_dir():
        raise ValueError("Expected complete Mono Windows player runtime.")
    all_paths = sorted(source.rglob("*"))
    if any(p.is_symlink() for p in all_paths):
        raise ValueError("Symlinks not allowed in distributable player.")
    # Do not distribute Unity's platform-generated debugging/back-up folders.
    def nonship(p: Path) -> bool:
        return any("backupthisfolder_butdontshipitwithyourgame" in part.lower() or
                   "burstdebuginformation_donotship" in part.lower() or
                   part.lower().endswith("_donotship") for part in p.relative_to(source).parts)
    files = [p for p in all_paths if p.is_file() and not nonship(p)]
    # Do not let a packaging caller accidentally include a personal career or editor junk.
    for path in files:
        relative = path.relative_to(source)
        name = path.name.lower()
        if name == portable.MARKER.casefold():
            raise ValueError("Portable marker must originate in the qualified packaging path, never in Build.")
        if name in {"career.json", "career.json.bak", "career.lock"} or any(
            part.lower() in {"library", "temp", "usersettings", ".git"} for part in relative.parts
        ):
            raise ValueError(f"Unexpected user/editor file in build: {relative}")
    return files


def make_release(source: Path, destination: Path, version: str, commit: str, development: bool = False, *, portable_save: bool = False) -> dict:
    if not SEMVER.fullmatch(version) or len(version) > 40:
        raise ValueError("Version must be a supported semantic version (e.g. 0.1.0).")
    if not re.fullmatch(r"[a-f0-9]{40}", commit):
        raise ValueError("Commit must be a full lowercase Git SHA.")
    if portable_save:
        # The caller can request, but cannot self-authorize, adjacent Save.
        if not portable.authorized(version, commit, development, required=True):
            raise ValueError("Native portable proof required")
    if source.is_symlink():
        raise ValueError("Build directory symlink is not allowed.")
    source = source.resolve(strict=True)
    destination = destination.resolve(strict=False)
    if source == destination or source in destination.parents:
        raise ValueError("Destination must not be inside the build directory.")
    files = validate_build(source)
    # Validate the native build output, never generate the identity file here.
    by_name={path.relative_to(source).as_posix():path for path in files}
    def bounded_read(name,limit):
        path=by_name[name]
        if not path.is_file() or path.is_symlink() or path.stat().st_size>limit:
            raise ValueError("Unsafe native identity file: "+name)
        return path.read_bytes()
    identity.validate(by_name,bounded_read,version,"development" if development else "release",require_identity=portable_save)
    if portable_save and any(portable.private_portable_name(path.name) for path in files):
        raise ValueError("Portable package may not include a local performer or personal settings")
    destination.mkdir(parents=True, exist_ok=True)
    archive = destination / ARCHIVE
    manifest = destination / MANIFEST
    if archive.exists() or manifest.exists():
        raise FileExistsError("Output already contains release files; use a fresh destination.")
    temporary = None
    try:
        # Keep ZIP contents at their player-relative paths. Never wrap in an extra directory.
        with tempfile.NamedTemporaryFile(dir=destination, prefix=".player-", suffix=".tmp",
                                         delete=False) as handle:
            temporary = Path(handle.name)
        with zipfile.ZipFile(temporary, "w", zipfile.ZIP_DEFLATED,
                             compresslevel=6, allowZip64=True) as output:
            for path in files:
                output.write(path, path.relative_to(source).as_posix())
            if portable_save:
                # Only the archive gets the literal capability. No changes to
                # Unity assets, raw Build tree, personal paths or any old ZIP.
                output.writestr(portable.MARKER, portable.MARKER_BYTES)
        if temporary.stat().st_size > MAX_RELEASE_ASSET:
            raise ValueError("Player ZIP exceeds GitHub's single release asset limit.")
        with zipfile.ZipFile(temporary, "r") as check:
            corrupt = check.testzip()
            if corrupt is not None:
                raise ValueError(f"ZIP CRC verification failed for {corrupt}")
        digest = hashlib.sha256()
        with temporary.open("rb") as handle:
            for block in iter(lambda: handle.read(1024 * 1024), b""):
                digest.update(block)
        info = {
            "schemaVersion": 1,
            "repo": REPO,
            "version": version,
            "commit": commit,
            "builtUtc": datetime.now(timezone.utc).isoformat(timespec="seconds").replace("+00:00", "Z"),
            "archive": ARCHIVE,
            "sha256": digest.hexdigest(),
            "sizeBytes": temporary.stat().st_size,
            "entryPoint": EXE,
            "buildKind": "development" if development else "release",
        }
        if portable_save:
            info["portableSave"] = True
        # The destination was required to be empty of these files. Publish local ZIP then manifest.
        temporary.replace(archive)
        temporary = None
        with manifest.open("x", encoding="utf-8") as handle:
            json.dump(info, handle, indent=2, ensure_ascii=False)
            handle.write("\n")
        return info
    finally:
        if temporary is not None and temporary.exists():
            temporary.unlink()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build-dir", type=Path, required=True)
    parser.add_argument("--output-dir", type=Path, required=True)
    parser.add_argument("--version", required=True)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--development", action="store_true", help="Mark a probe-only Development Player (never publish as game)")
    parser.add_argument("--portable-save", action="store_true", help="Only with exact qualified native storage receipts on trusted main")
    args = parser.parse_args()
    # In a repository checkout the caller must identify exactly the source revision.
    root = Path(__file__).resolve().parents[1]
    result = subprocess.run(["git", "-C", str(root), "rev-parse", "HEAD"], capture_output=True, text=True)
    if result.returncode == 0 and result.stdout.strip() != args.commit:
        raise SystemExit("Commit argument does not match the repository HEAD.")
    info = make_release(args.build_dir, args.output_dir, args.version, args.commit, args.development, portable_save=args.portable_save)
    print(json.dumps(info, indent=2))
    print("Packaging verified the archive format/digest, NOT a Windows gameplay or HDRP test.")


if __name__ == "__main__":
    main()
