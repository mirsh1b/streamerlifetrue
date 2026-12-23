# Apartment runtime performance checkpoint

Measured on Linux/.NET 8, Release managed compiler, warm-up + median of five runs, using the actual pre-change seat algorithm (source c059d49), actual current algorithm, and actual CareerService profiles. This is **not** a Unity native CPU/GPU or Windows FPS benchmark. The pure geometry callback is analytic, while native gameplay still supplies the same PhysX queries. The revised path has the same verified waypoints and sample positions (≤ 0.00001 m).

| Managed test | Before | After |
| --- | ---: | ---: |
| Clear seat route, clearance calls | 10 | 3 |
| Clear seat route, 50k | 40.928 ms / 848 B per route | 7.921 ms / 80 B per route |
| Collision detour, 12k | 30.326 ms / 1056 B | 14.208 ms / 1024 B |
| Direct camera path, 500k samples | 6.787 ms | 2.986 ms |
| Detour camera path, 500k samples | 8.496 ms | 5.092 ms |
| Same snapshot extraction with/without revision gate, 1.6m | 57.211 ms | 30.078 ms |
| Actual profile snapshot reads in that trace | 1,600,000 | 3,556 |
| Stationary hint ray calls at 60 Hz, 60s | 3,600 | 600 |
| Unchanged HUD, 60 Hz 60s, control visits | 14,400 | 4 |

Steady-state cached path sample and snapshot read tests allocate 0 B per iteration, not a claim about all of Unity. Actual mouse/translation or saved room state recasts immediately; only stationary hint presentation is throttled, to 90 ms. **Real E always uses a new real first-hit ray.** Movement collision/substep/grounding and gameplay session time remain unchanged. On actual saved desk/mat/mic installation changes the existing environment reflection refresh is requested once; never by idle frames/camera/mic tween. New careers with equal revision numbers still re-project correctly.

## Reproduce

From repository root, .NET 8 SDK:

```text
dotnet run -c Release --project Assets/StreamerLife/Player/Tests~/PlayerChecks.csproj
dotnet run -c Release --project Assets/StreamerLife/Player/Tests~/PerformanceChecks.csproj
```

Measured test checkpoints: 1912 player assertions, 4030 performance correctness assertions. No Unity execution claimed. Timings depend on CPU/JIT, so tests assert behavior and actual work counts, not fixed wall-time ratios.

## Native performance evidence / budget

The opt-in development build `-probeApartmentPlayer <NEW absolute directory>` captures actual rendered performance windows for walk idle, physical monitor idle, direct monitor idle, active live and carried idle. It records frame median/p95, actual marker native samples and allocated-in-frame bytes when available. Run only on an isolated career. WARP results are compatibility/CPU evidence, not hardware GPU FPS. Compare identical resolutions, product and light states, game versions and render devices. No invented performance numbers for missing counters.

Stable marker names:

* STL.Flow.Update / STL.Flow.LateUpdate
* STL.Player.Walk / STL.Player.InteractionRay / STL.Player.SeatPlan / STL.Player.SeatTravel
* STL.Room.Presentation / STL.Room.ParcelSweep
* STL.HUD.Project / STL.Career.Tick
* Unity Memory: GC Allocated In Frame

Budget: unchanged room should not reapply appearance every frame; stable walking hints re-probe only within 90 ms (actual input immediately refreshes); real commands, scene collision, per-frame animation and simulation remain deterministic. Inspect native CPU p95 and GC/frame for regressions before adding content. Aim for 16.7 ms at 60 Hz or usable 33.3 ms at 30 Hz on real target hardware, but report measured CPU/GPU separately; no FPS promise. Main thread owns all Unity objects, Physics, input and authoritative career. This small, measured main-thread workload is not a suitable parallel job; moving it to workers would introduce synchronization and unsafe Unity access. Consider Jobs/Burst only for future measured, independent, pure-data workload large enough to amortize scheduling.

