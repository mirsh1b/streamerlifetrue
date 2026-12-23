# Unity QA / launch gate

## Test inputs
- Real Unity **6000.7.1f1** with activated licence, HDRP 17.7.0. No user save needed.
- Configure a fresh clone using Tools → Streamer Life True → Configure HDRP project; open `Assets/StreamerLife/Scenes/Apartment.unity`.
- Tests in `Assets/StreamerLife/Tests/EditMode` and `PlayMode` use unique temporary career directories. Isolated composition does not read or write normal PlayerPrefs. PlayMode starts from an empty test scene; do not run the test while a real career is playing.
- The standalone .NET domain and launcher harnesses are automatically checked by Source integrity Actions. They do not prove Unity execution.

## Licensed local commands (Windows, PowerShell)

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$project = (Get-Location).Path
& $unity -batchmode -nographics -projectPath $project -executeMethod StreamerLifeTrue.PlayerBuild.PrepareProject -quit -logFile "$project\Logs\prepare.log"
& $unity -batchmode -nographics -projectPath $project -runTests -testPlatform EditMode -testResults "$project\Logs\edit-tests.xml" -logFile "$project\Logs\edit-tests.log"
```

With a supported GPU, use the Unity Test Runner for PlayMode tests in focused Game View, then start the game normally. The actual interaction test skips in an unfocused headless session rather than pretending to pass the physics/input path. Tests require actual HDRP setup.

## First candidate acceptance
- Scene composition: no startup errors/missing resources; stable camera/audio singleton; physical seat and free stand position; real collider ray blocked by walls, one interaction per frame.
- Career: start from no profile, first stream, complete local FPS duel, respond to a chat question, volume test, real result, wallet/fees, purchase and physical delivery/installation when funds suffice, reload each order state. No double credit.
- Controls: stand and sit five times from both valid routes; pause/focus behavior; 1280×720 and 1920×1080 with text scale. Mini arena is an isolated RenderTexture, not another apartment.
- Visual: real Game View screenshots from doorway/desk, permanently closed blackout cloth, lamp state, regular/updated mic exact camera, surfaces/UV seams, UI legibility and arena. Offline asset previews do not count as Unity screenshots.
- Build: Windows x64 actual Mono executable and full Data directory, third-party notices, source SHA/manifest. Run on actual Windows with GPU; cross-build alone is not acceptance.

**Status:** Unity tests authored; actual Editor/PlayMode must be executed with owner's valid activation and suitable renderer. Do not list unrun tests as passed.
