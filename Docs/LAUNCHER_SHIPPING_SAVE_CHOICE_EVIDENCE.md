# Published launcher native save-choice seam before ordinary 0.1.3 promotion

This separate read-only workflow executes the **actual already-published 1.2.1 launcher**, not the current source recompiled as a substitute. It checks an already built, exact marked ordinary 0.1.3 shipping ZIP/manifest (still private to trusted build artifacts; a public game release or gameTag change is not required), actual shipping WARP receipt, actual reviewed portable capability and prior successful native storage proofs. No Unity seat/license/build or publication. Official launcher 1.2.1 ZIP SHA c45dd47f... and EXE SHA 1a13572... are pinned in the verifier. The exact shipping artifact outer bytes and inner ZIP are verified.

Only the sole release integrator, after the actual ordinary shipping build and its real WARP check, may commit a deliberate request file `.github/release-requests/launcher-save-choice-proof.json`. Example shape with intentionally invalid placeholders (no real request installed):

```json
{
  "schemaVersion": 1,
  "action": "verify-only",
  "version": "0.1.3",
  "shippingBuildRun": "<exact positive integer completed licensed Unity build>",
  "shippingWarpRun": "<exact positive integer actual shipping WARP run>",
  "sourceCommit": "<exact actual shipping commit>",
  "archiveSha256": "<exact actual ordinary marked shipping ZIP SHA256>"
}
```

Three separate fresh Windows Actions runners produce isolated fixture profiles from the exact *official 0.1.2 Git domain*, not today's serializer or a real person's data. The actual old source writer generates primary and backup copies, with realistic v5 state. Current/old ordinary user directories must be absent. The genuine released launcher's own ArchiveInstall.Extract and InstallStore.Commit seed the exact ordinary marked adjacent Game using the ordinary Internet Zone marking; no competing program, fake installed game, file substitution or OS security modification.

Each job invokes the actual candidate launcher and only automates its own exact enabled Play button and exact owned Russian profile choice dialog. The authored synthetic test explicitly authorizes just those app-internal choices. Generic yes/no matching, OS consent/security acknowledgement, player debug flags, fake launch, and use or export of user profiles are forbidden. An isolated per-process rejecting HTTP proxy keeps the unannounced tested game immutable; no system network policy changes.

* Yes: observe the byte-exact imported old primary and backup in sibling Save, durable completed journal and intact original old primary/backup.
* Cancel: no copy or fresh decision or Player launch; opening Play again must show the same question, then actual Cancel restores Play, with both original files intact.
* No: durable fresh-profile choice, no copied identical old primary/backup, no deletion of either original.
* If a normal genuine game process is observed, record whether its actual Windows process command line contains the documented sibling Save and log arguments without probe flags, whether a real bootstrap log marker was observed and its normal close outcome. If OS confirmation or launch ambiguity occurs, do not click OS dialog or claim a game start. This is a different result from successful app choice/import and cannot certify Windows publisher trust or full gameplay.

Each job uploads only its machine-readable `native-save-choice.json` scoped evidence, with no private path, actual profile bytes, screenshot or optional model. Do not treat helper guard tests as native proof; only an actual separate successful job can confirm its own app choice. No real launcher/game process was run when preparing this branch.
