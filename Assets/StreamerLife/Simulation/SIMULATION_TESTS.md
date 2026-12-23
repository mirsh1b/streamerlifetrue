# Domain tests (before FPS integration)

23 Dec 2026: .NET 8.0.419, source also compiled against .NET Standard 2.1 / C# 9 with no warnings/errors. The harness executes the same production pure C# classes and saves in isolated temporary directories. This is **not** a Unity Editor/Windows rendering test.

`dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --long`

Results: 23,903 executed checks passed.
- Identical deterministic session details with 30/60/120 fps subdivisions.
- 180 seed first-session comparison: good average 2.60 vs poor 0.70 concurrent viewers; good 174/180 and poor 180/180 had zero donation. Good total gross 240 ₽ over 180 runs. No guaranteed money.
- Actual service workflow: confirmed creation, explicit early finish, automatic full finish, abandoned stream restart using stable seed, stale writer blocked, legitimate earned funds and withdrawal, single purchase, reload at door / carried / installed states, backup recovery and refused unconfirmed reset.
- Six 720-episode long scenarios (~30h active simulation) completed. Good seed cohorts obtained microphone in 25/34/40 streams; ordinary 55/55; poor never obtained it. One prolonged weak block drove reputation down to 5.6 and demoted the channel; recovery followed strong subsequent sessions. Growth was too rapid at the high end (approximately 34 thousand followers by 30 stream-hours; strong/ordinary cases hit Legend exactly at 25 stream-hours); **not final calibration**. Rebalance follower acquisition and long-term audience growth.
- Existing legacy-free simulated conveyor activity is not a claim of a polished playable Unity entry point. User's next FPS activity replaces it, so repeat the shared checks with FPS records.

## FPS integration checkpoint

New offline arena domain implements actual shot/hit/kill/headshot/round events and separate persistent arena credits; the default runtime no longer starts the conveyor. The same test procedure executed with FPS inputs.

23 Dec 2026: 1,152,662 checks passed, build .NET Standard2.1 / C#9 0 warnings/errors. 180 first-stream seeds: good 2.75 vs poor 0.85 average viewers; good zero donation 173/180 vs poor 180/180. Four valid 35s FPS wins credited 400 arena credits, scanner cost debited 90 (310 left), ruble wallet unaffected; save/reload preserved arena purchase; new career resets arena. Invalid kill-without-hit, instant round, same-tick duplicate shot rejected. Actual service purchase after 30 additional earned-donation streams.
Good long-career cases bought mic after 12–42 streams and Legend at 600, but follower totals still ~20k, while a middling 48%-accuracy player stagnated in several scenarios. This is a balancing issue and requires another calibrated pass; not a claim of final 30-hour difficulty. Unreleased Pure Skill reference is its public [Steam page](https://store.steampowered.com/app/5501560/Pure_Skill/) (checked 23 Dec 2026, announced 22 Jan 2027). No source files, content or real cheat software used.

## Rebalanced hardcore FPS and persistent room interaction

23 Dec 2026: 1,152,721 checks passed after retuning, adding actual unique follower churn and curtain persistence, guarding duplicate arena rounds, abandoning in-flight arena purchases with unfinished streams, and requiring a complete upgraded-microphone stream for the tutorial goal. .NET Standard2.1 / C#9 build 0 warnings/errors. Final first-session 180-seed sample: good 2.76 vs idle/poor 0.85 average concurrent viewers; 173/180 good and 180/180 poor sessions received no donations. Actual save/withdraw/purchase path completed after 52 additional scripted-input sessions in the latest isolated save.

Long-run scripted inputs, six careers of 720 × 150 simulated active seconds:
| Scenario | Microphone purchase (sessions) | Legend (sessions) | Final followers | Final rep |
|---|---:|---:|---:|---:|
| skilled #0 | 44 | 615 | 3403 | 100 |
| skilled #1 | 12 | 660 | 2657 | 100 |
| skilled #2 + 35 poor streams | 40 | not in 720 | 1409 | 100 |
| middling #3 | 277 | not in 720 | 179 | 64.5 |
| middling #4 + 35 poor streams | 157 | not in 720 | 144 | 67.7 |
| inactive #5 | none | none | 1 | 0 |

615–660 sessions are 25.6–27.5 active streaming hours, leaving room for setup/breaks in the ~30-hour overall design target. Poor block reduced skilled reputation to 11, caused genuine unsubscribes (3) and delayed Legend beyond 720 sessions. Middling players' early upgrade path is intentionally much slower, ~6.5–11.5 active hours in these two seeds; poor gameplay cannot farm a timed Legend. These are **automated gameplay-input simulations, not observed human play or 30 hours of polished rendered game**. Human balance testing remains needed once Unity is runnable.

Latest owner correction: curtains are permanently closed, no outside gameplay. The temporary curtain field/action was removed; DataContract ignores the previously optional field when loading a prior prototype save. It is not a gameplay system.

After removal: .NET Standard2.1 C#9 compile 0 warnings/errors; focused FPS, wallet, crash, recovery and 180-seed tests repeated in 57,987 passing assertions. Pacing code unchanged.

Next QA: 1,152,789 passing long-run assertions including free cosmetic finish unlock/equip, all six module costs & levels, old-save optional-field migration, altered-but-valid JSON checksum recovery, lock-failure atomicity, and history view caching. Fee-aware purchase target added and verified in a separate focused run, 58,090 checks PASS. Cosmetic choices affect only the miniature arena instrument material, never stats or currency.

Following integrated art review: first evening transition now persists LampOn=true exactly once, subsequent broadcasts preserve manual lamp setting, next tier requirements centralized and tested. 58,095 focused assertions PASS, Std2.1 C#9 0 warnings/errors. No guaranteed-viewer-money compatibility properties remain.

## Microphone actual gameplay difference

Same calibrated gain 0.55 and identical scripted FPS inputs across 180 seed pairs: old microphone average 3.393 concurrent viewers, new 3.564 (+5.0%). The new mic has broader gain range and modestly better clarity even in old mic's normal range; not a magical donation reward. 1,152,796 long-run assertions PASS, Std2.1 C#9 0 warnings/errors.

Updated strong first session: 2.63 concurrent viewers vs poor 0.83; 175/180 strong first sessions paid zero. Updated 720-session pacing: strong #0 Legend after 632 sessions (26.3 active hours), strong #1 after 623 (26.0h), strong with 35 poor streams not by 720 (1,507 followers, three churn events); middling no Legend, poor no progress. Strong mic after 40–61 sessions (~100–153 min); fixed middling input after 259/310 sessions. These difficulty samples deliberately hold input style constant, not an actual human improving with unlocked arena aids. Latest actual file-backed service pathway earned mic in 30 additional sessions. Human-facing balance still subject to actual playable Unity review.

Failed automatic settlement retry regression: process holds save lock during actual 150-second finish; result remains frozen and no money/history appears, gameplay changes cannot overwrite the save error, no background retry spam. Release lock, explicitly retry, one committed result on reload. 58,103 focused assertions PASS, Std2.1 C#9 0 warnings/errors. Exposed HasPendingSettlement for the desktop error/retry screen.

Audience realism adjustment keeps earned reach capacity separate from current badge; actual reputation and viewer retention still fall. 1,152,848 long-run assertions PASS, same strong Legend 623/632, setback 1547 followers by 720 sessions and still no Legend; actual loss remained three. Repo-contained `Tests~/Compatibility/DomainCompatibility.csproj` built against .NET Standard2.1 C#9 0 warnings/errors, reproducible alongside smoke harness.

Owner's six real wall/desk finishes now persist: optional backward-compatible indices 0..5 with atomic pair selection, individual setters that preserve the other, invalid pair rejected with no partial state, same pair idempotent, no RUB charge, dark pair reload, actual completed streams preserve selection, new career resets defaults. `IsBroadcastLive` true only actual live stream (false on frozen unsaved finish), enabling a physical mic pose once per transition. Full 1,224,889 automated assertions PASS; repo compatibility build .NET Standard2.1 C#9 0 warnings/errors. Additional synthetic mature audience stress: 12 sessions, 25k follower fixture, peak 2457, viewer-seconds integral exact and chat bounded. 144 ms total pure CLR runtime on this run, not Unity FPS. Actual material rendering/mic movement requires Unity integration/visual test.

Maintenance after latest room customization: split the 482-line smoke source into 48-line entry, 200-line stream checks, 234-line persistence checks and 32-line arena checks. The same long suite ran successfully: 1,224,845 assertions (actual file-backed career required 34 additional sessions in this GUID/seed run), same deterministic long-career outcomes and stress peak, no production behavior change. This keeps future targeted test edits below the project's 500-line guideline.

Owner's four-surface palette wave (wall/desk/floor/ceiling, six independent choices each): 58,086 focused assertions PASS, repo compatibility build .NET Standard2.1 C#9 0 warnings/errors. Verified all-dark 5/5/5/5, atomic failure if one floor/ceiling index invalid, independent setters, legacy two-argument API preserves floor/ceiling, actual save+reload+stream completion, older profile defaults and no monetary deduction. Actual material rendering belongs to art/UI integration.

Offline browser cohort: eleven explicit local routes verified with all actual links and app actions, unknown/network routes rejected, Russian/canonical-address search, no fabricated channel before save, real pending/live/saved statuses, exact item price and commission target, actual ordered/carried/installed states, frozen unsaved result not shown as history, revision/currency unchanged on browsing. 58,189 focused assertions PASS, repo Std2.1 C#9 0 warnings/errors. Real browser UI/render separately owned by GameFlow/PC integration.

Extended balance cohort (--cohorts) now checked 108 synthetic careers / 77,760 full episodes, 1,000 short-exit probes. Expert 24/24 Legend median25.6 active h, Learner 24/24 median28.3, Casual0/24, Setback22/24 median28.8, Idle0/12. 294,491 assertions PASS; 104.09 seconds pure CLR cohort execution. Exact full statistics, input assumptions and limits in BALANCE_COHORTS_2026.md. More natural Russian browser search synonyms (e.g. «где купить микрофоны», «как вывести донаты», «как заработать деньги») verified in same run.

Latest owner fifth finish: 58,214 focused assertions PASS, repo Std2.1 C#9 0 warnings/errors. Closed curtain fabric color 0..5 persisted independently, five-way atomic apply, old two/four overloads retain new values, invalid selection no partial change, matte combination reload/default/migration, no charge/opening state. Also record actual paid microphone price and each historical applied fee rate; isolated old-price fixture remains valid and browser shows paid 1,899 rather than current market 1,999, earlier optional v1 fields migrate. Current production price/tariff and cohort behavior unchanged.

Mouse pads / desk mats, lamp removal: 58,228 focused assertions PASS, repo Std2.1 C#9 0 warnings/errors. Eight original priced SKUs anchored to Dec2026 retail, real starter owned/equipped, single typed physical order pipe with mic and mats mutually exclusive, actual paid prices recorded, no duplicate/underfunded/unknown purchase, pending can't equip, generic pickup/carried/install/reload, two distinct sizes installed and freely re-equipped, new career resets starter, no economy/arena crossover. Old LampOn save member accepted privately and ignored; no lamp interaction/command/state in domain. QA-only deterministic seed 403 then 5001, 150+50 gross, 176 pending, cash2003 after net transfer, actual mic purchase leaves 4 ₽; tested via real service calls without editing balance. Browser index and order status actual. Real physical delivery/render integration belongs to art/gameflow/UI.

Offline shop detail integration: 58,271 focused assertions PASS, repo Std2.1 C#9 0 warnings/errors. Eight additional real local `lavka.local/mats/<SKU>` pages, product search, exact SKU-only `AppAction=deskmat`/ProductId callback, every link resolved, no sale route/proxy for starter or unknown SKU, product page reflects actual paid/pending/owned/installed/equipped state. Reading/searching remains read-only. Generic physical purchase commands remain sole transactional path.

Premium mat economy test: 12 paired learner seeds ×720 full streams (starter vs actual 1,599 ₽ mat purchase before streaming), 110,125 assertions PASS. Mic median 2.9→10.1 active h; all12/12 still afford mic, Legend by30h 12/12 vs9/12. Meaningful optional expenditure, no permanent softlock or boost. See BALANCE_COHORTS_2026.md and --mat-cohort; production behavior unchanged.

Dual-order regression late QA: four deterministic **test-only** seeds 403/7674/10498/15007 with valid timed FPS inputs earn actual 680 gross, fees82, pending598, cash2417 after transfer. Buy mic for1999 leaves418 (mat399 affordable); mat order explicitly refuses while existing mic package pending, cash unchanged; actual pickup/install then next mat order succeeds, final cash19, both installed/equipped and no pending box after reload. Both purchases through CareerService, no balance/save injection. 58,286 focused assertions PASS. Production `StartStream()` always uses profile-derived seed; no scripted seed exposed to player.

Independent fresh-archive final verification: downloaded public GitHub codeload archive of exact commit `229b9a0eeb355c9f64ff2499ed9c91b456af5705` into separate empty temporary directory. Repo-contained DomainCompatibility build Release .NET Standard2.1 C#9 0 warnings/errors; `SimulationSmoke -c Release -- --long --mat-cohort` from the extracted archive ran 1,276,892 assertions PASS, same six long career trajectories, mature synthetic peak2457/true viewer-time integral, paired premium mat p50 2.9→10.1 active h and all12 mic. Thus this result is not dependent on unpushed local files. Largest handwritten domain/test module in archive 306 lines. Still not a Unity renderer, actual Windows launch or human playthrough.
