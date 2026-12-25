#!/usr/bin/env python3
"""Verify already-built ZIP and manifest before a trusted GitHub release. No extract/execute/network."""
from __future__ import annotations

import argparse
from datetime import datetime
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import stat
import struct
import zipfile

import qualified_portable_game as portable
import windows_game_identity as identity

REPO = "mirsh1b/streamerlifetrue"
HEX40 = re.compile(r"[a-f0-9]{40}")
HEX64 = re.compile(r"[a-f0-9]{64}")
SEMVER = re.compile(r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?")
RESERVED = {"CON", "PRN", "AUX", "NUL", *(f"COM{x}" for x in range(1, 10)), *(f"LPT{x}" for x in range(1, 10))}
NAMES = {
    "launcher": ("StreamerLifeTrue-Launcher-Windows-x64.zip", "streamerlifetrue-launcher-win-x64.json", "StreamerLifeTrue.Launcher.exe", 8 * 1024**2, 16 * 1024**2, 2),
    "game": ("StreamerLifeTrue-Windows-x64.zip", "streamerlifetrue-win-x64.json", "StreamerLifeTrue.exe", 2 * 1024**3 - 1, 12 * 1024**3, 35000),
}


def require(ok: bool, message: str) -> None:
    if not ok:
        raise ValueError(message)


def pe_x64(z: zipfile.ZipFile, name: str, gui: bool = False) -> bool:
    with z.open(name) as f:
        # Windows PE headers must be within a bounded initial region of the executable.
        head = f.read(1024 * 1024)
    if len(head) < 128 or head[:2] != b"MZ":
        return False
    offset = struct.unpack_from("<I", head, 0x3C)[0]
    if offset < 0x40 or offset + 94 > len(head):
        return False
    if head[offset:offset+6] != b"PE\0\0\x64\x86" or head[offset+24:offset+26] != b"\x0b\x02":
        return False
    return not gui or struct.unpack_from("<H", head, offset + 24 + 68)[0] == 2


def verify(kind: str, directory: Path, expected_commit: str, allow_development: bool = False, *, expect_portable: bool | None = None) -> dict:
    archive, manifest, exe, zip_limit, total_limit, entry_limit = NAMES[kind]
    require(directory.is_dir() and not directory.is_symlink(), "Invalid artifact directory")
    require(HEX40.fullmatch(expected_commit) is not None, "Invalid source commit")
    require({x.name for x in directory.iterdir()} == {archive, manifest}, "Release must contain exactly its ZIP and JSON")
    a, m = directory / archive, directory / manifest
    require(all(x.is_file() and not x.is_symlink() for x in (a, m)), "Release files must be regular files")
    require(0 < m.stat().st_size <= 16384, "Manifest size")
    info = json.loads(m.read_text(encoding="utf-8"))
    require(type(info) is dict and type(info.get("schemaVersion")) is int and info["schemaVersion"] == 1, "Manifest schema")
    build_kind = info.get("buildKind", "release")
    require(build_kind in ("release", "development"), "Unknown build kind")
    require(build_kind == "release" or (kind == "game" and allow_development), "Development players are for probes, never game release")
    require(info.get("repo") == REPO and info.get("commit") == expected_commit, "Source repository/commit mismatch")
    version = info.get("version")
    require(isinstance(version, str) and len(version) <= 40 and SEMVER.fullmatch(version) is not None, "Invalid release version")
    require(kind != "launcher" or "-" not in version, "Launcher requires three numeric version components")
    require(info.get("archive") == archive and info.get("entryPoint") == exe, "Manifest file contract")
    date = info.get("builtUtc")
    require(isinstance(date, str) and date.endswith("Z"), "UTC build time missing")
    datetime.fromisoformat(date.replace("Z", "+00:00"))
    require(type(info.get("sizeBytes")) is int and 0 < info["sizeBytes"] == a.stat().st_size <= zip_limit, "Archive size mismatch")
    digest = hashlib.sha256()
    with a.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            digest.update(chunk)
    require(isinstance(info.get("sha256"), str) and HEX64.fullmatch(info["sha256"]) is not None and digest.hexdigest() == info["sha256"], "SHA-256 mismatch")
    with zipfile.ZipFile(a) as z:
        entries = z.infolist()
        require(0 < len(entries) <= entry_limit and sum(x.file_size for x in entries) <= total_limit, "Archive expansion limit")
        names: set[str] = set()
        for x in entries:
            name = x.filename
            parts = name.rstrip("/").split("/")
            require(not x.flag_bits & 1 and not stat.S_ISLNK(x.external_attr >> 16), "Encrypted or linked ZIP entry")
            require(not any(c in name for c in '\\:*?"<>|') and all(part not in ("", ".", "..") and part.rstrip(" .") == part and part.split(".")[0].upper() not in RESERVED for part in parts), "Unsafe Windows ZIP path")
            require(name.casefold() not in names, "Duplicate Windows ZIP path")
            names.add(name.casefold())
        require(z.testzip() is None, "ZIP CRC error")
        require(exe.casefold() in names and pe_x64(z, exe, gui=(kind == "launcher")), "Invalid entry point Windows x64 PE")
        if kind == "launcher":
            require("portableSave" not in info and expect_portable is not True, "Unexpected game capability on launcher")
            require(names <= {exe.casefold(), "прочти.txt"}, "Unexpected launcher ZIP member")
        else:
            required = {"unityplayer.dll", "streamerlifetrue_data/globalgamemanagers", "streamerlifetrue_data/managed/streamerlifetrue.runtime.dll", "thirdpartynotices.txt"}
            require(required <= names and any(n.startswith("monobleedingedge/") for n in names), "Incomplete Unity Windows player")
            require(pe_x64(z, "UnityPlayer.dll"), "UnityPlayer.dll must be x64 PE")
            require(not any(PurePosixPath(n).name in {"career.json", "career.json.bak", "career.lock"} for n in names), "Personal save prohibited")
            def bounded_identity_read(name,limit):
                entry=z.getinfo(name)
                require(not entry.is_dir() and entry.file_size<=limit, "Unsafe native identity archive entry: "+name)
                return z.read(entry)
            identity.validate([x.filename for x in entries], bounded_identity_read,version,build_kind,
                              require_identity="portableSave" in info)
            marker_names=[x for x in entries if PurePosixPath(x.filename.rstrip("/")).name.casefold()==portable.MARKER.casefold()]
            marked = "portableSave" in info
            if marked:
                require(not any(portable.private_portable_name(PurePosixPath(n).name) for n in names),
                        "Local performer or personal settings prohibited in portable package")
                require(info["portableSave"] is True and build_kind=="release" and portable.target_version(version),
                        "Portable capability forbidden on unqualified version/kind")
                require(len(marker_names)==1 and marker_names[0].filename==portable.MARKER and
                        marker_names[0].file_size==len(portable.MARKER_BYTES) and z.read(portable.MARKER)==portable.MARKER_BYTES,
                        "Portable marker differs from exact root capability")
            else:
                require(not marker_names, "Unexpected portable marker without qualification claim")
            require(expect_portable is None or expect_portable is marked, "Expected portable capability status mismatch")
    return info


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--kind", choices=NAMES, required=True)
    parser.add_argument("--directory", type=Path, required=True)
    parser.add_argument("--expected-commit", required=True)
    parser.add_argument("--github-output", type=Path)
    parser.add_argument("--allow-development", action="store_true", help="Read-only smoke verification only; never use for publication")
    caps = parser.add_mutually_exclusive_group()
    caps.add_argument("--expect-portable", dest="expect_portable", action="store_true")
    caps.add_argument("--forbid-portable", dest="expect_portable", action="store_false")
    parser.set_defaults(expect_portable=None)
    args = parser.parse_args()
    result = verify(args.kind, args.directory, args.expected_commit, args.allow_development,
                    expect_portable=args.expect_portable)
    print(f"Verified {args.kind} {result['version']}, SHA {result['sha256']}, source {result['commit']}; no Windows execution claimed.")
    if args.github_output:
        with args.github_output.open("a", encoding="utf-8") as o:
            for k in ("version", "commit", "sha256"):
                o.write(f"{k}={result[k]}\n")


if __name__ == "__main__":
    main()
