# Actual Windows software-rendering qualification: independent phases

The licensed Windows Unity build remains a **single** deliberate build. The
ordinary game release and its later stable publication procedure are separate.
All of the new pipeline tests are source/synthetic tests until a real
Windows workflow has completed; there is no claim of GPU FPS from WARP.

## Development input and independent tests

- `.github/workflows/windows-smoke.yml` authenticates one successful,
  trusted-main Unity run and its exact attempt, source commit/tree, unique
  original candidate artifact ID/outer SHA256, and inner full game ZIP
  SHA256/size/version/kind. The producer's actual ZIP is read, never rebuilt.
  The Linux prepare job transfers that same immutable pair and a small
  `WarpInput.json` + legacy-compatible `RuntimeRun.json` witness.
- Development uses a three-job Windows matrix: `development (apartment)`,
  `development (desktop)`, `development (player)`. Each fresh worker checks
  the whole same candidate again before extraction. The actual original PS
  probe route is selected by `-ProbeName`; process, renderer, focus, input,
  in-game checks and independent watchdog limits do not change. No worker
  emulates another or manufactures screenshot/data. `fail-fast: false`
  means a failed worker cannot cancel the other two.
- Each worker records complete actual Player log, phase report/summary,
  bounded native PNGs and input-bound `PhaseProof.json`; upload runs even on
  failure. A nonzero exit, missing actual PASS, SKIP, exception after PASS,
  missing expected PNG, mismatched PNG dimensions or missing job cannot
  count as success. Direct desktop layout captures distinguish requested
  resolution from actual Windows image size. The physical glasses have
  their genuinely rendered requested dimensions. Private career/registry
  fixtures and performer files do not enter the evidence artifacts.

## Consolidated proof

Linux `consolidate-development` runs after all independent workers resolve
(even when a worker fails). It authenticates each original phase artifact's
outer digest/ID, compares the exact immutable input and individual file
hashes, and retains available partial diagnostic logs/PNGs. The output is
still named `windows-warp-smoke-evidence`, with the same old top-level
`RuntimeRun.json` and `RuntimeSmoke/<phase>-Player.log` /
`<phase>-evidence/*`. New files include `WarpInput.json`,
`PhaseProofs/<phase>.json`, each original phase input/runtime stamp (including failing workers), each separate phase summary, and
`MatrixProof.json`. The matrix proof, original artifact/job IDs and attempt,
file hashes, and exact final all-three-pass summary are mandatory.

Ordinary shipping uses separate job `smoke` and the existing explicit step
`Start actual Windows Player with Direct3D11 WARP`; this is a real ordinary
Player boot, not a Development probe. It retains the existing evidence
artifact and adds an input-bound `ReleaseBootProof.json`. Old 0.1.2
qualification receipts remain historically readable. New ordinary 0.1.3+
must bind the appropriate actual matrix Development proof plus the separate
ordinary shipping boot on its own full archive. No direction swaps,
present-but-incomplete artifacts, skipped jobs or negative receipts qualify.
The final verifier also independently re-reads the original three artifacts
against their service digests and phase receipt/file identities.

The source equivalence lock retains the old production game paths and
additionally locks the new workflow, Python checker/aggregator, PowerShell
launcher, package and exception verifiers for future games. Frozen older
artifacts and receipts are not rewritten. Source/infra changes require a
fresh exact Developer candidate when those locked paths differ.

Expected wall-clock improvement on actually available independent Windows
runners: three routes may overlap; their longest actual route dominates
instead of cumulative serialized waits. Queue, artifact-transfer and
consolidation overhead still contribute. Do not quote fixed speed or actual
Windows outcome until measured in the new workflow.

Run `python3 Tools/test_windows_warp_matrix.py` for isolated transport, worker,
aggregate and verifier regression fixtures. These files and test-only PE
headers are synthetic, not Windows qualification.
