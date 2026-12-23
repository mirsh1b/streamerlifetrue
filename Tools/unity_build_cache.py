#!/usr/bin/env python3
"""Narrow, optional, untrusted-safe Unity-generated CI cache (not a player artifact).
Never copies credentials, a home directory, user profiles, or executable build output.
"""
from __future__ import annotations

import argparse
import hashlib
import os
from pathlib import Path
import shutil
import stat
import subprocess
import sys

# Bump the epoch if cache paths, pinned platform/image, or validity strategy changes.
PREFIX = "stl-ci-v1-linux-x64-6000.7.1f1-d6f3d73be958-win64-mono-dx11-hdrp17.7"
MIB = 1024 * 1024
# Conservative uncompressed limits; never request additional GitHub cache allocation.
# Import files are coupled: no saving a DB without its content-addressed artifacts.
GROUPS = {
    "shader": (("ShaderCache",), 700 * MIB),
    "import": (("Artifacts", "ArtifactDB", "SourceAssetDB", "assetDatabase.info"), 1500 * MIB),
}
FREE_BUDGET = 8_500_000_000  # below GitHub's 10 GB included cache; includes all repository caches
IMPORT_REQUIRED = ("Artifacts", "ArtifactDB", "SourceAssetDB")


def git_assets(root: Path) -> list[str]:
    result = subprocess.run(
        ["git", "-C", str(root), "ls-files", "-z", "--", "Assets", "Packages", "ProjectSettings",
         ".github/workflows/unity-windows.yml", "Tools/unity_build_cache.py"],
        stdout=subprocess.PIPE, check=True,
    )
    return sorted(p.decode("utf-8") for p in result.stdout.split(b"\0") if p)


def is_imported_asset(name: str) -> bool:
    parts = name.split("/")
    return parts[0] == "Assets" and not any(
        p.endswith("~") or p.startswith(".") or p == "cvs" for p in parts[1:]
    ) and not name.endswith(".tmp")


def is_configuration(name: str) -> bool:
    return name.startswith(("Packages/", "ProjectSettings/",
                            "Assets/HDRPDefaultResources/", "Assets/StreamerLife/Settings/")) or name in {
        ".github/workflows/unity-windows.yml", "Tools/unity_build_cache.py",
        "Assets/HDRPDefaultResources.meta", "Assets/StreamerLife/Settings.meta",
        "Assets/StreamerLife/Integration/Editor/ProjectSetup.cs",
        "Assets/StreamerLife/Integration/Editor/ProjectSetup.cs.meta",
    }


def digest(root: Path, names: list[str]) -> str:
    out = hashlib.sha256()
    for name in sorted(names):
        path = root / name
        if not path.is_file() or path.is_symlink():
            raise ValueError(f"Unexpected tracked source path: {name}")
        encoded = name.encode("utf-8")
        out.update(len(encoded).to_bytes(4, "big"))
        out.update(encoded)
        # A hash of file content rather than mtimes avoids cross-run timestamp invalidation.
        out.update(hashlib.sha256(path.read_bytes()).digest())
    return out.hexdigest()


def keys(root: Path, files: list[str] | None = None, profile: str = "shipping") -> dict[str, str]:
    if profile not in ("shipping", "development"):
        raise ValueError("Invalid cache profile")
    files = git_assets(root) if files is None else files
    config = [n for n in files if is_configuration(n)]
    assets = [n for n in files if is_imported_asset(n)]
    if not config or not assets:
        raise ValueError("Missing Unity project sources")
    configuration_hash = digest(root, config)
    assets_hash = digest(root, assets)
    result = {}
    # The compiler's content-addressed ShaderCache keys the actual shader snippet
    # and compilation inputs. Development and shipping still save separate exact
    # archives; compatible bytecode can warm the other profile, and Unity compiles
    # every missing/different variant. No player/script/import database is shared.
    shader_prefix = f"{PREFIX}-shader-{configuration_hash}-"
    result["shader_prefix"] = shader_prefix
    result["shader_source_prefix"] = shader_prefix + assets_hash + "-"
    result["shader_key"] = result["shader_source_prefix"] + profile
    # Imported artifacts depend on the target/profile context, so NEVER cross it.
    import_prefix = f"{PREFIX}-{profile}-import-{configuration_hash}-"
    result["import_prefix"] = import_prefix
    result["import_key"] = import_prefix + assets_hash
    return result


def exists(path: Path) -> bool:
    return path.exists() or path.is_symlink()


def tree_size(path: Path) -> tuple[int, int]:
    """Fail closed on links, special files, and misplaced sensitive/debug artifacts."""
    mode = path.lstat().st_mode
    if stat.S_ISLNK(mode):
        raise ValueError("linked cache entry")
    if stat.S_ISREG(mode):
        name = path.name.lower()
        if (name in {"career.json", "career.json.bak", "career.lock"} or
                name.endswith((".ulf", ".lic", ".pem", ".pfx", ".key", ".token")) or
                name in {"credentials", "credentials.json", "auth.json", "access_token"}):
            raise ValueError("unexpected sensitive file name in cache")
        return path.stat().st_size, 1
    if not stat.S_ISDIR(mode):
        raise ValueError("special cache entry")
    size = count = 0
    for child in path.iterdir():
        b, n = tree_size(child)
        size += b
        count += n
    return size, count


def inspect(root: Path, group: str) -> tuple[int, int]:
    library = root / "Library"
    if exists(library) and (library.is_symlink() or not library.is_dir()):
        raise ValueError("unsafe Library root")
    names, limit = GROUPS[group]
    paths = [library / name for name in names]
    present = [p for p in paths if exists(p)]
    if not present:
        return 0, 0
    if group == "import":
        if (not all(exists(library / name) for name in IMPORT_REQUIRED) or
                not (library / "Artifacts").is_dir() or
                not (library / "ArtifactDB").is_file() or
                not (library / "SourceAssetDB").is_file() or
                not (library / "ArtifactDB").stat().st_size or
                not (library / "SourceAssetDB").stat().st_size):
            raise ValueError("incomplete import DB/artifact group")
    elif not (library / "ShaderCache").is_dir():
        raise ValueError("invalid shader directory")
    size = count = 0
    for path in present:
        b, n = tree_size(path)
        size += b
        count += n
        if size > limit or count > 300_000:
            raise ValueError("cache exceeds conservative per-group limit")
    if group == "import" and (not any((library / "Artifacts").iterdir())):
        raise ValueError("empty artifact group")
    return size, count


def discard(root: Path, group: str) -> None:
    """Remove only these generated cache paths in the fresh ephemeral checkout."""
    library = root / "Library"
    if library.is_symlink() or (exists(library) and not library.is_dir()):
        raise ValueError("unsafe Library root: refusing traversal")
    for name in GROUPS[group][0]:
        p = library / name
        if p.is_symlink():
            p.unlink()
        elif p.is_dir():
            shutil.rmtree(p)
        elif exists(p):
            p.unlink()


def verify_restored(root: Path) -> list[str]:
    reports = []
    for group in GROUPS:
        try:
            size, count = inspect(root, group)
            reports.append(f"{group}: {count} files, {size/MIB:.1f} MiB restored")
        except (ValueError, OSError):
            # Cache corruption/partial extraction must not prevent a clean Unity import.
            discard(root, group)
            reports.append(f"{group}: invalid/incomplete cache discarded; cold regeneration")
    return reports


def choose_saves(root: Path, repository_used: int, misses: set[str]) -> dict[str, bool]:
    """Use raw size plus per-file/archive margin as a conservative storage upper bound."""
    report = {name: False for name in GROUPS}
    # Refuse unknown or invalid usage rather than risk paid storage.
    if repository_used < 0 or repository_used >= FREE_BUDGET:
        return report
    used = repository_used
    for group in GROUPS:
        if group not in misses:
            continue
        try:
            size, count = inspect(root, group)
        except (ValueError, OSError):
            continue
        if size <= 0 or count <= 0:
            continue
        upper = size + count * 4096 + 16 * MIB
        if used + upper <= FREE_BUDGET:
            report[group] = True
            used += upper
    return report


def append_output(path: Path, data: dict[str, str]) -> None:
    with path.open("a", encoding="utf-8") as out:
        for name, value in data.items():
            out.write(f"{name}={value}\n")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd())
    sub = parser.add_subparsers(dest="command", required=True)
    key = sub.add_parser("keys")
    key.add_argument("--github-output", type=Path, required=True)
    key.add_argument("--profile", choices=("shipping", "development"), default="shipping")
    sub.add_parser("verify-restored")
    save = sub.add_parser("choose-saves")
    save.add_argument("--repository-used", type=int, required=True)
    save.add_argument("--shader-miss", action="store_true")
    save.add_argument("--import-miss", action="store_true")
    save.add_argument("--github-output", type=Path, required=True)
    args = parser.parse_args()
    root = args.root.resolve(strict=True)
    if args.command == "keys":
        append_output(args.github_output, keys(root, profile=args.profile))
    elif args.command == "verify-restored":
        print("\n".join(verify_restored(root)))
    else:
        misses = {g for g in GROUPS if getattr(args, g + "_miss")}
        choices = choose_saves(root, args.repository_used, misses)
        for group, chosen in choices.items():
            try:
                size, count = inspect(root, group)
                print(f"{group}: {count} files ({size/MIB:.1f} MiB); save={chosen}")
            except (ValueError, OSError):
                print(f"{group}: absent/unsafe/oversized; save=False")
        append_output(args.github_output, {g: str(v).lower() for g, v in choices.items()})
    return 0


if __name__ == "__main__":
    sys.exit(main())
