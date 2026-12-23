# Extended hardcore pacing validation — 23 December 2026

**Executed** on pure .NET CLR; not a Unity playthrough, real-human test or observed Russian streamer earnings. The real-market anchors are documented in ECONOMY_2026.md. Probabilities remain game design assumptions, not statistical claims.

## Reproduce

```sh
dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --cohorts
```

108 isolated careers × 720 full 150-second streams = 77,760 simulated episodes (30 active game hours per career); each models 90 virtual broadcast minutes. Fixed deterministic cohort seeds, actual StreamSession/actual profile ledger and earned arena credits. Additional 1,000 deliberately short-exit attempts. No scripted donation, audience, promotion or purchase.

Input fixtures:
- Expert: base aim 83%, strong audio/chat, earns legitimate arena upgrades; modest per-session skill variability.
- Learner: base aim 39% rising with active practice toward 68%, additional earned aim/wide-pulse modules, increasingly good audio/chat. No direct ruble reward for these modules.
- Casual: base aim 46%, often misses chat/audio opportunities, doesn't spend on skill aids.
- Setback: expert with 35 deliberately poor/idle releases at episodes 250–284, then returns to competent play.
- Idle: no shots, quiet sound, no responses, no shortcuts.
- Each fixture posts real timed, internally consistent synthetic FPS event records. Actual ContourRound geometry and its UI are separate tests; these input rates do not claim empirical human skill distributions.

A profile buys the microphone only after pending real simulated voluntary donations + existing savings can cover current price including transfer fee; the fixture assumes physical installation once actually paid (save/physical order is separately tested).

## Observed distribution (conditional quantiles exclude censored failures)

| Cohort | n | Mic success by 30 active h | Mic p10 / p50 / p90 active h | Legend success by 30 active h | Legend p10 / p50 / p90 active h |
|---|---:|---:|---|---:|---|
| Expert | 24 | 24 | 1.0 / 1.7 / 3.0 | 24 | 25.0 / 25.6 / 26.9 |
| Learner | 24 | 24 | 1.8 / 2.9 / 4.4 | 24 | 27.1 / 28.3 / 29.5 |
| Casual | 24 | 24 | 3.3 / 10.5 / 15.6 | 0 | — |
| Setback | 24 | 24 | 1.0 / 2.0 / 2.9 | 22 | 27.4 / 28.8 / 29.5 |
| Idle | 12 | 0 | — | 0 | — |

| Cohort | Gross tips p25 / p50 / p75, ₽ over whole run | Median simulated ₽/virtual-hour | Episodes with no tips | Mean followers at end | Mean unique unfollows during career | Mean final rep |
|---|---|---:|---|---:|---:|---:|
| Expert | 85,465 / 94,955 / 99,510 | 87.9 | 6,566 / 17,280 | 3,354 | 0.6 | 100 |
| Learner | 59,885 / 64,830 / 69,885 | 60.0 | 7,848 / 17,280 | 2,308 | 0.9 | 100 |
| Casual | 1,200 / 1,710 / 2,140 | 1.6 | 16,646 / 17,280 | 71 | 2.6 | 36.3 |
| Setback | 56,260 / 60,765 / 65,820 | 56.3 | 8,079 / 17,280 | 2,217 | 2.5 | 100 |
| Idle | 0 / 0 / 0 | 0.0 | 8,639 / 8,640 | 1 | 0.2 | 0 |

Gross tips are **not spendable cash** (service and transfer fees apply), virtual-hour rates are ratios of fictional gross over virtual time compression, not forecasts of anyone's income.

## Judgment and limits

A learning player with practice and genuinely earned in-arena upgrades reached Legend at median 28.3 active broadcast hours. Actual desktop/setup/walking time adds to that, so approximately 30+ gameplay hours is consistent with the owner's target, rather than a scheduled unlock. Every expert stayed above the 25-hour active minimum. The poor block delayed median Legend by 3.2 active hours compared with experts and two cases did not qualify within 720 streams; gross income also fell markedly. Casual players could eventually buy equipment but did not reach Legend without improving. Idle did not reach even the first microphone (one tip across 8,640 releases, no guarantee). No need to weaken the requested hardcore pacing in these fixtures; an actual player test is still essential.

**Exploit probe**: 1,000 × 29.5-second synthetic perfect-shot releases, real domain clock, no valid round earned, no new followers, no tip money, no arena credits, reputation fell to 0; no timed farming shortcut. Exact stable-seed crash settlement, wallet idempotency, invalid round, and stale writer tests are in PersistenceChecks and ArenaChecks.

Execution: 104.09 seconds pure CLR for the extended cohort suite on this machine, 294,491 assertions passed including the preceding focused smoke checks. This timing is not a Unity FPS or Windows rendering benchmark.

## Optional premium desk mat: paired economy regression

`dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --mat-cohort`

12 matched Learner seeds, 720 full streams each, once with existing free starter mat and once after **actually buying** the highest-price 1,599 ₽ large decorative mat from starting savings, picking up, installing, then using otherwise identical inputs and seed schedules. No aim/earning bonus. The premium purchase leaves 251 ₽ initially, so subsequent mic purchase requires more earned support; no fabricated reward.

| Scenario | Mic by 30 active h | Mic p10 / p50 / p90 active h | Legend by 30 active h |
|---|---:|---:|---:|
| Original starter, no extra spending | 12 / 12 | 1.8 / 2.9 / 4.4 | 12 / 12 |
| 1,599 ₽ mat first | 12 / 12 | 9.3 / 10.1 / 11.1 | 9 / 12 |

Actual trade-off: approximately seven extra active hours to mic on the median paired cohort, with no permanent hard lock for competent learners. This is intentionally hard and optional; player UI should clearly show cash left and the cosmetic nature of the item, not sell it as a skill/income boost. Same overall 30-hour target applies when the user chooses the primary equipment path. 110,125 focused + paired assertions passed; scripted-input model, not human rendered play.
