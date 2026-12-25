# Opt-in capability: adjacent Save, not just a portable launcher

This is pipeline code, **not a qualification receipt and not a release**. No
marker is included in Assets, Unity's raw Build, legacy games or a Development
Player. Without opt-in the launcher still uses the game's ordinary storage;
Launcher 1.2.1 portability of the install does **not** by itself authorize
portable game settings/saves. No private Presenter file should enter Git, a
native evidence artifact or a release.

## Exact evidence first

1. Integrate the two native storage probes, their real Windows workflow,
   this packaging gate, and all intended game changes **before** requesting the
   Development candidate. Keep the ordinary apartment, desktop and player
   WARP qualification. Do not narrow the ordinary source equivalence lock.
2. Build one specific Development candidate using the new native Win32 identity contract (0.1.3-rc.3 or later). The failed/older RC2 diagnostic alone cannot qualify a release. Its ZIP must **not** contain
   `streamer-portable-save-v1.txt`. Keep its build run/attempt, source commit,
   source Git tree, actual ZIP SHA-256/size, candidate artifact ID and service
   digest. Do not issue a second licensed Unity build just for storage tests.
3. On that exact built artifact run the dedicated trusted Windows storage
   workflow. The separate `brand` and `adjacent` jobs must both succeed.
   Brand reads a synthetic source-written official 0.1.2 v5 slot and checks
   current/legacy path separation and recognized settings; Adjacent runs two
   separate real Player processes using the same explicit Game/Save layout.
   Preserve the phase reports and complete Player logs, not just a success
   statement. No real account/saves/registry outside the isolated synthetic
   fixture, no private avatar, no GPU performance claim.
4. Only after the two jobs and normal actual WARP qualification pass, review
   their immutable checked receipts. In the shipping commit record
   `.github/release-requests/qualified-development-<version>.json` as before,
   plus `.github/release-requests/qualified-portable-<version>.json`.
   The new record has these required keys (placeholders described below,
   **do not commit a dummy record**):

   - `schemaVersion`: 1; `gameVersion`: exact ordinary shipping version;
     `developmentVersion`: exact candidate such as 0.1.3-rc.3.
   - `devSource`, `sourceTreeSha`: actual full Git SHA-1 source and root tree;
     `buildRunId`, `buildRunAttempt`, `workflowRunId`, `workflowRunAttempt`:
     numeric GitHub IDs/attempts of the real successful runs.
   - `candidateArtifactId`, `candidateArtifactSha256`: actual numeric
     ID and GitHub service `sha256:<64 lower-case hex>` digest;
     `archiveSha256`, `archiveSizeBytes` bind the exact Development ZIP.
   - `evidence`: object with exactly `brand` and `adjacent` properties,
     each with `artifactId`, `artifactSha256` in the same form and
     `receiptSha256` (64 lowercase hex SHA-256 of raw
     `NativeStorageReceipt.json`). Each separate artifact contains its
     exact summary and two actual phase logs/reports; pin while retained.

   No record, no capability. An invalid explicit record fails closed; adding
   one is not permission to fabricate native results. Expired/mismatched
   native artifacts, missing actual successful native steps, different source
   blobs, duplicate names, altered reports, exceptions even after a PASS, or
   missing phases block the capability. Normal WARP and storage proof must
   bind the same Dev build, not just the same version string.
5. Request the ordinary licensed shipping build only on the exact previously
   qualified game/probe/packaging trees. The trusted preflight before Unity
   authenticates the receipts against GitHub and the existing normal WARP
   proof. Marked packaging rechecks the same authorities and inserts exactly
   the root file `streamer-portable-save-v1.txt` containing
   `streamer-portable-save-v1\n` only inside the new ZIP, with
   `portableSave: true` in its bound JSON manifest. The actual new
   Player ZIP (including unmarked future Development and ordinary builds)
   must contain the genuine Unity-generated Windows identity record inside
   `StreamerLifeTrue_Data`, with the precise build version/kind and actual
   `app.info` consistent with its configured company/product. Packaging
   only validates these files; it never creates or repairs them. Reading the
   older published 0.1.0–0.1.2 archives and 0.1.3-rc.1/rc.2 diagnostics
   remains supported without retroactive identity assertions. No change to raw Build,
   any previous release, or the player's save path occurs here.
6. Run the ordinary shipping WARP test on that exact new archive. The
   existing game promotion gate checks the actual ZIP, source tree and both
   storage proof receipts again before forming the immutable full/delta plan.
   The mandatory draft-first publisher is unchanged.

The existing raw recovery path cannot add the marker; it remains a safe
unmarked candidate. If marked packaging fails, do not promote that recovered
unmarked candidate as equivalent to a requested qualified portable release.
Resolve the original packaging issue under the same evidence rules.

`python3 Tools/test_qualified_portable_game.py` exercises only synthetic
records, fixtures and temporary ZIPs. A green result checks fail-closed
source/packaging logic, never actual Windows native storage.
