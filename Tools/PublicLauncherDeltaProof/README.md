# Genuine public Launcher 1.2.1 portable update proof

This is a read-only public release regression driver, **not a Unity build, Windows UI/PE execution or release gate**. Compiles only the unmodified managed updater sources from the published immutable `launcher-1.2.1` Git tag (commit `dce87a9d100c50820cfc130308472b77dbc4d3d8`) with .NET 8, then uses the actual `PortableGameDirectory` and `InstallStore.Update` on an isolated inert profile. No real user directory, avatar or executable is opened/launched as a user. On Linux the released `TrustedStart.MarkFromWeb` takes its ordinary non-Windows path; nothing here claims Windows ADS/SmartScreen, UI, or actual game startup.

Provide the two independently acquired official full ZIPs, exact ordinary target SHA/source/size, the expected published transfer mode, portable marker, and patch descriptor size/SHA if patch mode. Full ZIPs are for independent complete file inventories and comparison; the actual launcher obtains its release signal/descriptors and downloads through real anonymous public GitHub networking. The driver explicitly requires the actual public signal (one raw signal/no REST) naming the expected target and the exact published launcher. The initial old install is created via the actual archive extractor/portable store, not an invented version marker. The driver checks:
- full SHA and each payload file in both supplied official ZIPs, and the publicly selected patch index against the exact target full ZIP;
- actual logical GitHub patch archive and full archive counts (CDN redirects are not counted as separate logical payloads);
- every current Game file and every retained rollback payload file independently compared to their full ZIP inventories, with no extra files except the expected installed manifest;
- stable adjacent Game executable, one retained rollback, clean store reload, no incomplete switch;
- unchanged synthetic Save (4 files, including an inert Avatar sentinel) and Logs (1 file), exact `PortableStartup.SupportsPortableSaves` and generated arguments; no process launch.

The explicit descriptor preflight obtains patch details before actual Update; therefore it adds metadata lookups, not payload requests. Never use a real user's profile for this proof.

## Historical actual network regression (25 Dec 2026)

Exact public **0.1.1 → 0.1.2** checked via original released 1.2.1 managed source (strict .NET compilation: 0 warnings, 0 errors):

- 1 patch ZIP, 0 full fallback ZIP; one signal, no REST.
- 55,129,008 B published patch, SHA-256 `685122b4fdf6f2b0381482138839f39bdd8d0c011ae098868a7ad762aca90818`.
- 189 new payload files and 189 retained previous payload files independently rehashed; 10 changed/added, no removed old files.
- Four synthetic Save and one Logs file unchanged, stable adjacent executable, exactly one valid rollback, reload chose 0.1.2; portable marker correctly absent for 0.1.2.

This is managed execution of exact released C# source, not a claim about the actual installed Windows launcher PE, user data or native OS trust prompts.

Example (after fetching and verifying the immutable launcher-1.2.1 tag):

```
python3 Tools/PublicLauncherDeltaProof/prepare_exact_source.py BASE_011.zip 0.1.1 TARGET_012.zip 0.1.2 8cf311a6fb1285890b7c2878e0400a05059bf88d 791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb 100985178 patch false 55129008 685122b4fdf6f2b0381482138839f39bdd8d0c011ae098868a7ad762aca90818
```

For **0.1.2 → 0.1.3** only run after the exact ordinary release and signal are actually public and anonymous assets independently verified. Substitute official 0.1.2 local ZIP, exact 0.1.3 full ZIP/source/size/SHA, `patch true PATCH_SIZE PATCH_SHA` for beneficial published patch or `full true` for a verified full-only release. Do not claim incrementality before the actual run prints PASS. A mismatch/failure is not a passing proof.

## Actual public 0.1.2 → 0.1.3 regression (25 Dec 2026)

After the verified ordinary release was published, the genuine anonymous raw signal named `game-0.1.3` and `launcher-1.2.1` (signal commit `da7013c7d2cb05b5f593f64841c2308f6768213a`). The public release manifest was ordinary and marked portable, source `12a1a1578ba5de275255fbd7fe28c560110abc57`, full ZIP 103,510,771 B, SHA-256 `542897aa8fa9af518f3b6d89c346b41a4e4f81682cc02bc2de99f12eeb98b10a`. Its exact public incremental payload binds official 0.1.2 to this full ZIP (patch SHA-256 `bc3ed1ef1367455d284b9bc232331b28bdfe7b811ee5b180055bec54f9ba70fd`, 57,654,761 B; target file-table SHA-256 `8e3024a587efa543da79ec608a3bd27b3864059ede53a7f8f54c40919fa37449`). Patch plus descriptions 57,686,842 B, 45,823,929 B saved versus full (44.27%).

The driver ran against the **actual public** URLs, using the unmodified original released 1.2.1 managed updater code (not local transport fixture):

- Exactly one actual logical patch ZIP request and zero full ZIP requests; one real signal request, zero REST requests.
- 191 current Game payload files and 189 original rollback payload files independently rehashed to the official full ZIPs. Thirteen changed/new files, zero removed files.
- Four generated synthetic Save files and one generated Logs file preserved byte-for-byte. Stable adjacent Game EXE, exactly one retained rollback, clean store reload selected 0.1.3.
- Actual released portable marker recognized, exact Save/Logs arguments constructed. No Windows PE or actual user profile was executed or modified in this managed network test.

Separately the real Windows launcher app-owned save-choice workflow [51851346901](https://github.com/mirsh1b/streamerlifetrue/actions/runs/51851346901) passed Yes, No and Cancel for the exact 0.1.3 shipping archive and immutable 1.2.1 launcher. Yes imported both synthetic old files intact; No chose a new profile without modifying the old; Cancel deferred without side effects. The Windows Internet Zone was preserved. Yes/No reached the ordinary OS confirmation boundary; that OS dialog was not acknowledged, and these launcher experiments do not assert a subsequent game process or silent launch. The independent actual ordinary Windows WARP boot ran separately.

## Reviewed future 0.1.3 → 0.1.4 existing-profile continuity

This version of the driver also accepts exact official 0.1.3 (source `12a1a1578ba5de275255fbd7fe28c560110abc57`, full SHA-256 `542897aa8fa9af518f3b6d89c346b41a4e4f81682cc02bc2de99f12eeb98b10a`) as the immutable predecessor of a genuinely published ordinary marked 0.1.4. Its local prep verifies the new exact pinned official-.3 domain-writer source, fetches nothing on its own, and generates a valid fresh v6 synthetic Save in an isolated scratch directory using the official 0.1.3 tag and commit. Fetch both immutable tags before execution. The old Save has actual primary and backup, actual settings and backup, lock and inert Avatar-folder sentinel; the latter is not a model. The driver starts with the adjacent .3 install and this already-existing Save, not a first-time migration. It checks that legacy-import offer stays suppressed even with a separate synthetic old-profile conflict, all six existing v6 files, independent conflict files and Logs remain byte-identical, stable Game and rollback are whole exact versions, and portable Save args remain correct. The three first-time v5 Windows launcher choices remain separate; .4 has a fourth fresh actual native existing-v6 Play/no-legacy-question seam.

Do not run live 0.1.3→0.1.4 before the exact verified ordinary 0.1.4 full pair and signal are genuinely public. Its actual result is intentionally pending; no future patch size or publication is claimed here. No real user's adjacent Save, LocalLow, avatar or executable is read or launched by the managed proof.
