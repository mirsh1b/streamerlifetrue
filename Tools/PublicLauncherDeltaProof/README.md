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
