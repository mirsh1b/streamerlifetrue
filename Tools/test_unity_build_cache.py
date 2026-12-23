#!/usr/bin/env python3
"""Dependency-free tests for the CI cache policy; no Unity license or GitHub mutation."""
import subprocess
from pathlib import Path
import tempfile
import unittest

from unity_build_cache import (
    FREE_BUDGET, GROUPS, MIB, choose_saves, digest, git_assets,
    inspect, keys, verify_restored,
)


class CachePolicyTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="stl-cache-policy-")
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.put("Assets/Room.mat", b"surface")
        self.put("Assets/Room.mat.meta", b"guid: original")
        self.put("Assets/GameLogic.cs", b"class GameLogic {}")
        self.put("Assets/Tests~/Smoke.cs", b"test")
        self.put("Packages/manifest.json", b"manifest")
        self.put("Packages/packages-lock.json", b"lock")
        self.put("ProjectSettings/ProjectVersion.txt", b"version")
        self.put("Assets/StreamerLife/Settings/ApartmentHDRP.asset", b"hdrp")
        self.put(".github/workflows/unity-windows.yml", b"workflow")
        self.put("Tools/unity_build_cache.py", b"cache policy")
        self.put("Launcher/Source/Program.cs", b"launcher")
        self.put("Docs/QA.md", b"docs")
        subprocess.run(["git", "init", "-q", str(self.root)], check=True)
        subprocess.run(["git", "-C", str(self.root), "add", "."], check=True)

    def put(self, rel, data=b"x"):
        p = self.root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(data)
        return p

    def valid(self):
        self.put("Library/ShaderCache/shader.bin", b"shader")
        self.put("Library/ArtifactDB", b"artdb")
        self.put("Library/SourceAssetDB", b"srcdb")
        self.put("Library/Artifacts/a/abcd", b"import")
        self.put("Library/assetDatabase.info", b"meta")

    def test_exact_key_for_same_tracked_content(self):
        a = keys(self.root)
        (self.root / "Assets/Room.mat").touch()
        self.assertEqual(keys(self.root), a)

    def test_same_config_changed_asset_uses_safe_partial_prefix(self):
        a = keys(self.root)
        self.put("Assets/GameLogic.cs", b"class GameLogic { int version; }")
        b = keys(self.root)
        for group in GROUPS:
            self.assertEqual(a[group + "_prefix"], b[group + "_prefix"])
            self.assertNotEqual(a[group + "_key"], b[group + "_key"])
            self.assertTrue(b[group + "_key"].startswith(a[group + "_prefix"]))

    def test_package_pipeline_settings_and_workflow_changes_invalidate_compatibility(self):
        for path in ("Packages/packages-lock.json", "Assets/StreamerLife/Settings/ApartmentHDRP.asset",
                     "ProjectSettings/ProjectVersion.txt", ".github/workflows/unity-windows.yml",
                     "Tools/unity_build_cache.py"):
            with self.subTest(path=path):
                a = keys(self.root)
                self.put(path, b"changed compatible setup")
                b = keys(self.root)
                for group in GROUPS:
                    self.assertNotEqual(a[group + "_prefix"], b[group + "_prefix"])

    def test_shipping_development_caches_differ(self):
        a, b = keys(self.root), keys(self.root, profile="development")
        self.assertNotEqual(a["shader_key"], b["shader_key"])
        self.assertEqual(a["shader_prefix"], b["shader_prefix"])
        self.assertEqual(a["shader_source_prefix"], b["shader_source_prefix"])
        self.assertTrue(a["shader_key"].startswith(b["shader_source_prefix"]))
        self.assertTrue(b["shader_key"].startswith(a["shader_source_prefix"]))
        self.assertNotEqual(a["import_prefix"], b["import_prefix"])
        self.assertNotEqual(a["import_key"], b["import_key"])
        with self.assertRaises(ValueError):
            keys(self.root, profile="arbitrary")

    def test_shader_fallback_prefers_same_assets_before_older_sources(self):
        shipping = keys(self.root)
        development = keys(self.root, profile="development")
        self.put("Assets/Room.mat", b"changed material")
        later = keys(self.root)
        self.assertTrue(development["shader_key"].startswith(shipping["shader_source_prefix"]))
        self.assertFalse(later["shader_key"].startswith(shipping["shader_source_prefix"]))
        self.assertTrue(later["shader_key"].startswith(shipping["shader_prefix"]))
        # An engine/pipeline/lockfile change cannot fall back to either profile.
        self.put("Packages/packages-lock.json", b"different package")
        incompatible = keys(self.root, profile="development")
        self.assertFalse(incompatible["shader_key"].startswith(shipping["shader_prefix"]))

    def test_ignored_docs_launcher_tests_and_generated_files_dont_invalidate(self):
        a = keys(self.root)
        self.put("Launcher/Source/Program.cs", b"new launcher")
        self.put("Docs/QA.md", b"new docs")
        self.put("Assets/Tests~/Smoke.cs", b"new ignored test")
        self.put("Assets/new-untracked-generated.asset", b"not checkout source")
        self.put("Library/cache-only", b"not source")
        self.assertEqual(keys(self.root), a)
        self.assertNotIn("Launcher/Source/Program.cs", git_assets(self.root))

    def test_renamed_asset_and_source_removal_change_digest(self):
        a = digest(self.root, ["Assets/Room.mat"])
        (self.root / "Assets/Room.mat").rename(self.root / "Assets/Renamed.mat")
        self.assertNotEqual(a, digest(self.root, ["Assets/Renamed.mat"]))
        with self.assertRaises(ValueError):
            digest(self.root, ["Assets/Room.mat"])

    def test_cache_size_only_allowlisted_paths(self):
        self.valid()
        self.put("Library/PackageCache/package.cs", b"never included")
        self.put("Library/ScriptAssemblies/Project.dll", b"never included")
        self.put("Library/Logs/editor.log", b"never included")
        self.put("Build/game.exe", b"never included")
        self.assertEqual(inspect(self.root, "shader"), (6, 1))
        self.assertEqual(inspect(self.root, "import"), (20, 4))
        self.assertEqual(choose_saves(self.root, 0, {"shader", "import"}), {"shader": True, "import": True})

    def test_missing_import_db_discards_group_only(self):
        self.valid()
        (self.root / "Library/SourceAssetDB").unlink()
        self.put("Library/PackageCache/pkg", b"other")
        status = verify_restored(self.root)
        self.assertTrue(any("invalid/incomplete" in s for s in status))
        self.assertEqual(inspect(self.root, "import"), (0, 0))
        self.assertEqual(inspect(self.root, "shader"), (6, 1))
        self.assertTrue((self.root / "Library/PackageCache/pkg").is_file())

    def test_symlink_rejected_and_target_unaffected(self):
        self.valid()
        sentinel = self.put("outside.txt", b"unchanged")
        (self.root / "Library/ShaderCache/link").symlink_to(sentinel)
        with self.assertRaises(ValueError):
            inspect(self.root, "shader")
        verify_restored(self.root)
        self.assertEqual(sentinel.read_bytes(), b"unchanged")
        self.assertEqual(inspect(self.root, "shader"), (0, 0))

    def test_library_root_link_never_traversed_or_discarded(self):
        sentinel = self.put("outside/ArtifactDB", b"unchanged")
        (self.root / "Library").symlink_to(self.root / "outside", target_is_directory=True)
        with self.assertRaises(ValueError):
            verify_restored(self.root)
        self.assertEqual(sentinel.read_bytes(), b"unchanged")

    def test_unexpected_sensitive_name_prevents_save(self):
        self.valid()
        self.put("Library/ShaderCache/credentials.json", b"not a real credential")
        self.assertEqual(choose_saves(self.root, 0, {"shader", "import"}), {"shader": False, "import": True})

    def test_oversize_uses_sparse_fixture(self):
        self.valid()
        big = self.root / "Library/ShaderCache/large.bin"
        with big.open("wb") as stream:
            stream.truncate(GROUPS["shader"][1] + 1)
        self.assertEqual(choose_saves(self.root, 0, {"shader", "import"}), {"shader": False, "import": True})

    def test_empty_or_missing_groups_are_never_saved(self):
        self.assertEqual(choose_saves(self.root, 0, {"shader", "import"}), {"shader": False, "import": False})
        self.put("Library/ArtifactDB", b"")
        self.put("Library/SourceAssetDB", b"src")
        (self.root / "Library/Artifacts").mkdir()
        self.assertEqual(choose_saves(self.root, 0, {"import"}), {"shader": False, "import": False})

    def test_budget_and_unknown_usage_fail_closed(self):
        self.valid()
        for used in (-1, FREE_BUDGET, FREE_BUDGET - 1):
            self.assertEqual(choose_saves(self.root, used, {"shader", "import"}), {"shader": False, "import": False})
        # Both groups together do not fit; prioritize the measured shader bottleneck.
        self.assertEqual(choose_saves(self.root, FREE_BUDGET - 20 * MIB, {"shader", "import"}),
                         {"shader": True, "import": False})

    def test_exact_match_does_not_save_immutable_cache_again(self):
        self.valid()
        self.assertEqual(choose_saves(self.root, 0, set()), {"shader": False, "import": False})
        self.assertEqual(choose_saves(self.root, 0, {"import"}), {"shader": False, "import": True})

    def test_output_scope_is_independent_of_personal_files(self):
        self.valid()
        self.put("Library/Unity.ulf", b"not a real license")
        self.put("UserSettings/career.json", b"not a real save")
        verify_restored(self.root)
        self.assertTrue((self.root / "Library/Unity.ulf").is_file())
        self.assertTrue((self.root / "UserSettings/career.json").is_file())
        self.assertEqual(choose_saves(self.root, 0, {"shader", "import"}), {"shader": True, "import": True})


if __name__ == "__main__":
    unittest.main(verbosity=2)
