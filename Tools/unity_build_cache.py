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


class CacheProblem(ValueError):
    """Stable diagnostic code only. Never include a generated/sensitive filename."""
    def __init__(self, code: str):
        self.code = code
        super().__init__(code)


def tree_size(path: Path, max_bytes: int | None = None,
              max_files: int | None = None) -> tuple[int, int]:
    """Single no-follow traversal; stop as soon as a conservative cap is exceeded."""
    size = count = 0

    def visit(child: Path, info: os.stat_result) -> None:
        nonlocal size, count
        mode = info.st_mode
        if stat.S_ISLNK(mode):
            raise CacheProblem("linked cache entry")
        if stat.S_ISREG(mode):
            name = child.name.lower()
            if (name in {"career.json", "career.json.bak", "career.lock"} or
                    name.endswith((".ulf", ".lic", ".pem", ".pfx", ".key", ".token")) or
                    name in {"credentials", "credentials.json", "auth.json", "access_token"}):
                raise CacheProblem("unexpected sensitive file name")
            size += info.st_size
            count += 1
            if max_bytes is not None and size > max_bytes:
                raise CacheProblem("exceeds uncompressed byte limit")
            if max_files is not None and count > max_files:
                raise CacheProblem("exceeds file count limit")
        elif stat.S_ISDIR(mode):
            # Iterate lazily: no second directory listing and no full frontier of entries.
            # A byte/count limit aborts even a single extremely wide artifact directory.
            with os.scandir(child) as entries:
                for entry in entries:
                    visit(Path(entry.path), entry.stat(follow_symlinks=False))
        else:
            raise CacheProblem("special cache entry")

    try:
        visit(path, path.lstat())
    except RecursionError:
        raise CacheProblem("cache directory nesting limit") from None
    return size, count


def inspect(root: Path, group: str) -> tuple[int, int]:
    library = root / "Library"
    try:
        lib_mode = library.lstat().st_mode
    except FileNotFoundError:
        return 0, 0
    if not stat.S_ISDIR(lib_mode):
        raise CacheProblem("unsafe Library root")
    names, limit = GROUPS[group]
    present = {}
    for name in names:
        path = library / name
        try:
            info = path.lstat()
        except FileNotFoundError:
            continue
        if stat.S_ISLNK(info.st_mode):
            raise CacheProblem("linked cache entry")
        present[name] = (path, info)
    if not present:
        return 0, 0
    if group == "import":
        for required in IMPORT_REQUIRED:
            if required not in present:
                raise CacheProblem("missing " + required + (" directory" if required == "Artifacts" else ""))
        if not stat.S_ISDIR(present["Artifacts"][1].st_mode):
            raise CacheProblem("invalid Artifacts directory")
        for database in ("ArtifactDB", "SourceAssetDB"):
            info = present[database][1]
            if not stat.S_ISREG(info.st_mode):
                raise CacheProblem("invalid import database type")
            if not info.st_size:
                raise CacheProblem("empty import database")
    elif not stat.S_ISDIR(present["ShaderCache"][1].st_mode):
        raise CacheProblem("invalid ShaderCache directory")
    size = count = 0
    for name, (path, _info) in present.items():
        b, n = tree_size(path, limit - size, 300_000 - count)
        size += b
        count += n
        if group == "import" and name == "Artifacts" and n == 0:
            raise CacheProblem("empty artifact group")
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


def safe_reason(problem: Exception) -> str:
    # Never expose OSError filenames or arbitrary exception strings.
    return problem.code if isinstance(problem, CacheProblem) else "cache inspection failed"


def verify_restored(root: Path) -> list[str]:
    reports = []
    for group in GROUPS:
        try:
            size, count = inspect(root, group)
            reports.append(f"{group}: {count} files, {size/MIB:.1f} MiB restored" if count else
                           f"{group}: absent/empty; cold regeneration")
        except (ValueError, OSError) as problem:
            # Do not traverse unsafe Library roots; discard retains its fail-closed behavior.
            discard(root, group)
            reports.append(f"{group}: invalid/incomplete ({safe_reason(problem)}) cache discarded; cold regeneration")
    return reports


def evaluate_saves(root: Path, repository_used: int,
                   misses: set[str]) -> tuple[dict[str, bool], list[str]]:
    """Inspect each missing group at most once; reuse the exact decision in its diagnostic."""
    choices = {name: False for name in GROUPS}
    reports = []
    used = repository_used
    for group in GROUPS:
        if group not in misses:
            reports.append(f"{group}: immutable cache hit; no inspection/upload; save=False")
            continue
        if repository_used < 0 or repository_used >= FREE_BUDGET:
            reports.append(f"{group}: repository cache budget unavailable/full; save=False")
            continue
        try:
            size, count = inspect(root, group)
        except (ValueError, OSError) as problem:
            reports.append(f"{group}: {safe_reason(problem)}; save=False")
            continue
        summary = f"{group}: {count} files ({size/MIB:.1f} MiB)"
        if size <= 0 or count <= 0:
            reports.append(summary + "; absent/empty; save=False")
            continue
        # Same raw bytes plus margin and unchanged free-budget/developer limits.
        upper = size + count * 4096 + 16 * MIB
        if used + upper <= FREE_BUDGET:
            choices[group] = True
            used += upper
            reports.append(summary + "; save=True")
        else:
            reports.append(summary + "; conservative repository budget would be exceeded; save=False")
    return choices, reports


def choose_saves(root: Path, repository_used: int, misses: set[str]) -> dict[str, bool]:
    return evaluate_saves(root, repository_used, misses)[0]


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
        choices, reports = evaluate_saves(root, args.repository_used, misses)
        print("\n".join(reports))
        append_output(args.github_output, {g: str(v).lower() for g, v in choices.items()})
    return 0


if __name__ == "__main__":
    sys.exit(main())
