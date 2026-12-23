# Domain tests (before FPS integration)

23 Dec 2026: .NET 8.0.419, source also compiled against .NET Standard 2.1 / C# 9 with no warnings/errors. The harness executes the same production pure C# classes and saves in isolated temporary directories. This is **not** a Unity Editor/Windows rendering test.

`dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --long`

Results: 23,903 executed checks passed.
- Identical deterministic session details with 30/60/120 fps subdivisions.
- 180 seed first-session comparison: good average 2.60 vs poor 0.70 concurrent viewers; good 174/180 and poor 180/180 had zero donation. Good total gross 240 ₽ over 180 runs. No guaranteed money.
- Actual service workflow: confirmed creation, explicit early finish, automatic full finish, abandoned stream restart using stable seed, stale writer blocked, legitimate earned funds and withdrawal, single purchase, reload at door / carried / installed states, backup recovery and refused unconfirmed reset.
- Six 720-episode long scenarios (~30h active simulation) completed. Good seed cohorts obtained microphone in 25/34/40 streams; ordinary 55/55; poor never obtained it. One prolonged weak block drove reputation down to 5.6 and demoted the channel; recovery followed strong subsequent sessions. Growth was too rapid at the high end (approximately 34 thousand followers by 30 stream-hours; strong/ordinary cases hit Legend exactly at 25 stream-hours); **not final calibration**. Rebalance follower acquisition and long-term audience growth.
- Existing legacy-free simulated conveyor activity is not a claim of a polished playable Unity entry point. User's next FPS activity replaces it, so repeat the shared checks with FPS records.
