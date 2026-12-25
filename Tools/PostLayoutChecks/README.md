# Post-layout domain regression replay

This standalone managed test exercises the real production career, persistence,
broadcast and Contour simulation behind the desktop acceptance scenarios in
`StreamerDesktopProbe.Partnership.cs`, `.Incoming.cs`, `.Condition.cs`,
`.Lifecycle.cs` and `.LiveLeave.cs`. It was introduced after RC3's Windows run
stopped at window usability; the remaining scenarios had not yet run in Unity.

From the repository root, with the .NET 8 SDK:

```sh
dotnet run --project Tools/PostLayoutChecks/PostLayoutChecks.csproj --configuration Release
```

The project compiles the existing production C# files in place. It has no external
packages, no Unity or Windows requirement, and does not connect to the network.
Deployment-specific save path resolvers are not compiled into this test. All
career slots are newly created synthetic fixtures under a unique temporary
directory, removed at exit. It never opens a player's actual save, registry,
configuration or local avatar.

Expected final line: `PASS 49 exact domain operations from previously unreached desktop fixtures, not native UI`.

The core checks cover:

- Two real co-streams and their arena pulses unlock an optional commercial offer;
  schedule and reschedule persist; disclosure is valid only during a broadcast;
  actual round completion pays the one base amount, no unsolicited bonus.
- A local friend alone does not invent an incoming invitation. An authored
  message and advancing game time lead to an invitation; its acceptance persists
  without starting play or paying anything. The explicit joined practice round
  produces a real receipt for that exact ticket with no monetary reward.
- Exhaustion does not block starting a free broadcast. The private warning
  never appears in chat, eating retains the same broadcast, and sleep plus a
  second meal restore the host. Answer-cooldown overlap is logged only if it
  occurs for the generated career, as in the native probe.
- Replacing a profile removes the prior history/friends. Leaving the physical
  desk while live retains the same session; an absence provides no additional
  followers, subscriptions or donations. Returning, switching to the game,
  settling once and loading the persisted completed-stream count all work.

These checks were compiled and initially passed against the RC3 domain source
(`daa801f34518f861fa2b71002ca3b8555b8e0ccb`), unchanged in the working RC4
assembly. They are a companion to, not a substitute for, the actual visible
Windows acceptance probe. This executable does not create a Unity scene, click
windows, exercise real input/focus/rendering, capture a webcam, or qualify a
release.
