# Streamer domain handoff

The Unity runtime and UI use pure `StreamerLifeTrue` C# types in `Simulation/` and `Persistence/`. Do not duplicate the economy, timing or save logic in a MonoBehaviour.

## Entry and ownership
- `ApartmentGameFlow` constructs `CareerService(new CareerStore(directory))` using the game's own persistent-data path. `CareerService.LoadStatus` reports Missing/Loaded/Recovered/Invalid. New career requires confirmation for an existing or invalid slot.
- **Only one clock**: GameFlow calls `CareerService.Advance(activeDeltaSeconds)` during a seated, live, focused, unpaused period. `StreamSession` quantizes that active time at 20 Hz. No offline advancement, and no use of wall-clock time in the domain.
- Desktop `ContourRound` simulates the fictional first-person arena; it consumes the session's active-time change (don't advance the entire career a second time). Record each real pulse with `RecordFpsShot(hit, killed, headshot)`, and a completed 35-second match with `RecordFpsRound(won, lobbyTier)`. Invalid, same-tick duplicate shots, too-short rounds, wins without actual tag and locked tiers are rejected. Leave a small finish-time safety margin when starting a match.
- `CareerService.FinishStream()` or automatic time expiration freezes exactly one result, applies it to a candidate profile, then atomically saves. If the file cannot be saved, keep the same frozen result and retry; never manually credit the UI.
- `Profile.History[0]` is the newest settled result. All data shown in UI should be derived from this snapshot, current session or current arena wallet. `LastError` is localized for failed commands. Do not retain references to an old profile after a successful command.
- Pickup/install/withdrawal and cosmetic store/equip actions are committed transactions outside an active stream. No interactive desk lamp; old save field is accepted privately and ignored. Curtains are permanently closed with no opening state; only fabric color is persisted. Six alternatives per wall/desk/floor/ceiling/curtain are free off-stream choices; `SetInteriorPaint` commits all five atomically, individual and older two/four-argument setters preserve other surfaces. Gameflow applies actual material indexes. Use the read-only `IsBroadcastLive` transition (including frozen save failure) to drive the physical microphone pose once per state change.

## Where to change what
| File | Responsibility |
|---|---|
| `StreamTypes.cs` | Tunable session duration, microphone ranges, exact RUB price/fees, withdrawal threshold/advice, result data/invariants |
| `ArenaRules.cs` | Separate fictional arena credits, round reward, lobby gates, exact upgrade costs, cosmetic finish unlock/equip |
| `FpsStreamActivity.cs` | Validate real FPS event statistics; current transactional arena wallet; skill momentum |
| `StreamSession.cs` | Fixed-time session clock, viewer-time integral, result freeze, local signal and quality |
| `AudienceProgression.cs` | Long-term ranked requirements, earned reach capacity independent of current badge, organic baseline, post-stream reputation; tier can demote |
| `AudienceModel.cs` | Actual simulated watchers, joins/leaves, returning followers, optional donations, unique follows / unsubscribes; separate deterministic RNG streams |
| `ChatFeed.cs` | Local Russian questions and short causal messages from active watchers. No external API or repeated fake chat |
| `OfflineWebCatalog.cs` / `.Pages.cs` | Explicit fictional local browser catalog, RU search, real profile facts and app routes read-only |
| `ParcelGame.cs` | Dormant initial activity used by former prototype; not selected in current default FPS runtime; never expose both by accident |
| `../Persistence/DeskMatCatalog.cs` / `DeskMatOwnership.cs` | Eight real priced decorative SKUs, starter inventory, historical prices and one shared physical delivery pipeline |
| `../Persistence/InteriorRules.cs` | Stable five independently selectable six-option palettes and Russian names |
| `../Persistence/CareerProfile.cs` | Versioned immutable-to-consumers durable profile, ledger invariants, bounded history, physical order state |
| `../Persistence/CareerStore.cs` | DataContract JSON envelope + SHA256, atomic file replace, file lock, stale revision, backup recovery |
| `../Persistence/CareerService.cs` | Command entry points, save-before-publish, idempotency, exact localized failures |
| `ECONOMY_2026.md` | Retailer / official payment source evidence and explicit gameplay assumptions |
| `SIMULATION_TESTS.md` | Executed test results and limitations, including pacing |

## Safety and money invariants
The account balance is starting 1,850 ₽ + actual net withdrawals − actual microphone and purchased mat prices. All bought mats stay owned; free equip only after delivery/install. Pending funds are actual voluntary gross tips − platform fees − transfer fees − transferred cash. Arena credits never touch either RUB balance. There is no wage for a click, kill, viewer, elapsed time, win or answer. Zero earnings are intended, repeat attempts and improving quality are the recovery path. The exact fee-aware target for the microphone from untouched 1,850 ₽ starting savings is 172 ₽ pending; `MinimumPendingForPrice` recalculates from actual cash after voluntary cosmetic purchases. All fees use integer-ruble rounding.

The arena wallet is a copy inside an unfinished session. Its actual earned credits, upgrades and cosmetic choices commit along with the stream result; an interrupted session reverts to the last durable state, including the same seed. Cosmetic unlocks at 3/7/15 wins have no skill or economic effect. Loading does not add money, refill viewers or duplicate a delivery.

## Save compatibility
Before adding a required field, provide a migration/default or advance the supported schema. Optional DataMember additions (arena, cosmetic, follower churn) support earlier prototype v1 saves; unknown removed curtain-open and legacy lamp fields are ignored/compatibly consumed; curtain color is a separate optional field. Do not remove stable purchased SKU IDs from the catalog without a migration. Always validate new fields and include in `CareerProfile.Copy` / `ApplyFinished` if needed. No personally identifying data, cloud accounts or external payments.

## Reproduce pure tests
```sh
dotnet build Assets/StreamerLife/Simulation/Tests~/Compatibility/DomainCompatibility.csproj -c Release
dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release
dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --long
dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --cohorts
dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --mat-cohort
```
The tilde folder is ignored by Unity import. The small test entry delegates to StreamChecks.cs (timing, quality, career/stress), PersistenceChecks.cs (actual saves, wallets, retries, room finishes), ArenaChecks.cs (upgrade and cosmetic bounds), BrowserChecks.cs (all local addresses/actions, actual history/order, no mutation), DeliveryChecks.cs (shared mic/mat pipeline and QA-only short real purchase seed), and BalanceCohorts.cs (extended synthetic difficulty and cosmetic trade-off). Tests operate on temporary isolated profiles, not real saves. They exercise deterministic domain/ledger behavior, not a Unity render or actual Windows playthrough. Actual licensed Unity Editor and Windows visual/interaction tests remain required before release.
