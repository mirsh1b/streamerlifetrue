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

## 0.1.4 premium Player evidence

The 0.1.4 Developer Player additionally requires the reviewed actual Cinema
installation and encoder journey (`ApartmentPlayerProbe.PremiumEncoder.cs`).
The existing 0.1.3 evidence schema, files and ordinary Release boot remain
unchanged. Both the original phase and consolidated reader check:

- The existing primary/side/free on-air dual-screen shared-program assertions;
  actual paid/installed Cinema, Ultra and Flagship; actual bare desk and then
  installed wide cloth registration on the same lens. In each support state,
  the imported monitor mesh, center ray, framing aim and at least eight
  distinct identical named anatomical ray targets must genuinely pass.
- Ordered real fresh Director RenderTexture and visible output/status checks:
  selected 27 and then selected 30 on Ultra still produce 448×252/27;
  Flagship on air produces 512×288/30; actual reduced bitrate gives 362×204/30.
  Both premium screenshots are independently checked against their PNG
  headers and the matching nonblank native-frame assertions. The unchanged
  Ultra surface, fixed Cinema lens through PC reselect, free live session and
  single settlement are required before the final native PASS.
- The number of real `OK` assertions agrees with the unique final report and
  actual Player log PASS count. Unexpected, missing, duplicate, out-of-order
  or failed premium evidence cannot qualify, even if a file table was updated.
  The exact source and original files are still bound by the existing gates.

These are configured encoder-output rates, not achieved camera throughput,
physical-user GPU/FPS, private-avatar proof or an additional premium public
channel test. Existing real desktop public-chart and neutral on-air checks
remain separate. The new unit tests use only synthetic inert fixtures.
