#!/usr/bin/env python3
"""Check repository structure without pretending to import Unity."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
GUID = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.M)
SCENE_PATH = re.compile(r"^\s*path:\s*(Assets/.+\.unity)\s*$", re.M)


def tracked_files() -> set[Path]:
    try:
        result = subprocess.run(
            ["git", "-C", str(ROOT), "ls-files", "-z"],
            check=True, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
        )
        return {Path(p.decode("utf-8")) for p in result.stdout.split(b"\0") if p}
    except (subprocess.CalledProcessError, FileNotFoundError):
        return {p.relative_to(ROOT) for p in ROOT.rglob("*")
                if p.is_file() and not any(part in {"Library", "Temp", "Obj", "Builds", ".git",
                                                   "Logs", "UserSettings", "__pycache__", "bin"}
                                            for part in p.relative_to(ROOT).parts)}


def verify(require_startup: bool = False) -> list[str]:
    errors: list[str] = []
    paths = tracked_files()
    # Unity explicitly ignores paths ending "~" (and other hidden assets), allowing license-free
    # .NET harnesses under Tests~ without Unity importing their executable test entry point.
    assets = {p for p in paths if p.parts and p.parts[0] == "Assets"
              and not any(part.endswith("~") or part == "cvs" or
                          (part.startswith(".") and "StreamingAssets" not in p.parts)
                          for part in p.parts[1:])
              and p.suffix != ".tmp"}
    metas = {p for p in assets if p.suffix == ".meta"}
    objects = assets - metas
    folders = {parent for p in objects for parent in p.parents
               if parent != Path("Assets") and parent.parts and parent.parts[0] == "Assets"}
    for p in sorted(objects | folders):
        if Path(str(p) + ".meta") not in metas:
            errors.append(f"Missing Unity meta: {p}")

    guids: dict[str, Path] = {}
    for meta in sorted(metas):
        target = Path(str(meta)[:-len(".meta")])
        source = (ROOT / meta).read_text(encoding="utf-8")
        # A tracked empty-folder .meta can be recreated by Unity, since Git omits empty folders.
        # All non-folder orphan metas are still an error.
        if target not in objects and target not in folders and "folderAsset: yes" not in source:
            errors.append(f"Orphan Unity meta: {meta}")
        match = GUID.search(source)
        if not match:
            errors.append(f"Invalid GUID format: {meta}")
            continue
        guid = match.group(1)
        if guid in guids:
            errors.append(f"Duplicate GUID {guid}: {guids[guid]}, {meta}")
        else:
            guids[guid] = meta

    assemblies: dict[str, Path] = {}
    for asmdef in sorted(p for p in objects if p.suffix == ".asmdef"):
        try:
            definition = json.loads((ROOT / asmdef).read_text(encoding="utf-8"))
            name = definition["name"]
            references = definition.get("references", [])
            if name in assemblies:
                errors.append(f"Duplicate assembly name: {name}")
            assemblies[name] = asmdef
            if len(set(references)) != len(references):
                errors.append(f"Duplicate explicit assembly references: {asmdef}")
            if "TestAssemblies" in definition.get("optionalUnityReferences", []) and (
                    "UnityEngine.TestRunner" in references or "UnityEditor.TestRunner" in references):
                errors.append(f"Legacy TestAssemblies flag duplicates explicit test runner references: {asmdef}")
        except (OSError, ValueError, TypeError, KeyError) as ex:
            errors.append(f"Invalid assembly definition {asmdef}: {ex}")

    version_file = ROOT / "ProjectSettings/ProjectVersion.txt"
    expected_version = "m_EditorVersion: 6000.7.1f1"
    if not version_file.is_file() or expected_version not in version_file.read_text().splitlines():
        errors.append("Unexpected or absent pinned Unity Editor version")

    try:
        manifest = json.loads((ROOT / "Packages/manifest.json").read_text())
        deps = manifest["dependencies"]
        for package, version in {
            "com.unity.render-pipelines.high-definition": "17.7.0",
            "com.unity.ugui": "2.7.0",
            "com.unity.test-framework": "1.9.0",
        }.items():
            if deps.get(package) != version:
                errors.append(f"Missing pinned dependency: {package} {version}")
        if "com.unity.render-pipelines.universal" in deps:
            errors.append("URP substitution is prohibited; HDRP is the project pipeline")
    except (OSError, KeyError, json.JSONDecodeError) as ex:
        errors.append(f"Unable to parse manifest: {ex}")

    build_settings = ROOT / "ProjectSettings/EditorBuildSettings.asset"
    if build_settings.is_file():
        for path in SCENE_PATH.findall(build_settings.read_text(encoding="utf-8")):
            if Path(path) not in objects:
                errors.append(f"Build scene not tracked: {path}")
    if require_startup:
        startup = Path("Assets/StreamerLife/Scenes/Apartment.unity")
        if startup not in objects:
            errors.append(f"No startup scene at {startup}")
        if not build_settings.is_file() or str(startup) not in SCENE_PATH.findall(
            build_settings.read_text(encoding="utf-8")
        ):
            errors.append("Startup scene is not in EditorBuildSettings")
    elif not build_settings.is_file():
        print("NOTICE: startup scene not yet configured; this is a source-only checkpoint.")

    forbidden = {"Library", "Temp", "Obj", "Build", "Builds", "Logs", "UserSettings"}
    for p in sorted(paths):
        if p.parts and p.parts[0] in forbidden:
            errors.append(f"Generated runtime/editor output must not be tracked: {p}")
    print(f"Checked {len(objects)} asset files, {len(folders)} asset folders, "
          f"{len(metas)} meta files / unique GUIDs.")
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--require-startup", action="store_true", help="Require a tracked startup scene")
    args = parser.parse_args()
    errors = verify(args.require_startup)
    for problem in errors:
        print("ERROR:", problem, file=sys.stderr)
    print("FAILED" if errors else "PASS (repository structure only, NOT Unity import or rendering)")
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
