# Ordinary game publication for every next version

This change replaces the old special-case 0.1.2 versus full-only public release fallback. It does not publish a game by itself. A development or shipping WARP completion alone can no longer make a new game release visible before it has a complete verified draft.

After an actual qualified gameplay Development Player (including any additional release-specific acceptance such as portable Save, brand, real webcam/gaze or other requirements) and an exact ordinary shipping Player have passed, the sole release integrator checks and commits one deliberate current receipt to `.github/release-requests/game-promotion.json`. Example **shape only** (placeholders are deliberately invalid; no real request file is included):

```json
{
  "schemaVersion": 1,
  "action": "publish-qualified-ordinary-game",
  "scope": {
    "schemaVersion": 1,
    "repo": "mirsh1b/streamerlifetrue",
    "baseVersion": "0.1.2",
    "targetVersion": "0.1.3",
    "baseCommit": "8cf311a6fb1285890b7c2878e0400a05059bf88d",
    "baseArchiveSha256": "791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb",
    "baseArchiveSize": 100985178
  },
  "sourceCommit": "<exact ordinary shipping source>",
  "archiveSha256": "<exact qualified ordinary shipping archive>",
  "shippingBuildRun": "<actual positive integer licensed Unity run>",
  "shippingWarpRun": "<actual positive integer Windows WARP run>"
}
```

The shipping source itself must include `.github/release-requests/qualified-development-0.1.3.json` with the reviewed successful Development source, Unity run and WARP run in the existing qualification schema. The same versioned gate checks all three native gameplay probe results and compares exact game Assets, Packages, ProjectSettings, and native procedure tree identities. The shipping Player also has its own actual WARP receipt bound to the exact release (not development) ZIP. Do not add the portable Save marker or promise extra features solely because these core gameplay probes pass; keep their independent Windows acceptance evidence with the release integrator's review before submitting the request.

The read-only job revalidates actual shipping evidence from GitHub, verifies the full pair, independently authenticates the ordinary public base ZIP and metadata, uses the pinned released packer, verifies every target file and meaningful delta, and retains exact immutable artifacts, scope and plan digests. A genuine no-benefit result still verifies the full file index; only the complete full pair is published then. The separate write job verifies the same scope/plan/assets, stages a draft, checks anonymous invisibility, refuses conflicting tags/assets, then promotes only the complete pair or pair+delta. Both anonymous API discovery and all public file hashes must pass before a compare-and-set advances only gameTag, preserving concurrent launcherTag updates. No Unity, new build, publication, or signal change is triggered by installing this workflow alone.

Regression: all original draft lifecycle mock tests (including interruption/resume, base/tag/asset conflicts, partial public release rejection, hidden drafts, and concurrent signal preservation) pass for both 0.1.1→0.1.2 and 0.1.2→0.1.3, plus explicit forward-scope validation. These are synthetic transaction tests, not a declaration that 0.1.3 has been compiled or run.
