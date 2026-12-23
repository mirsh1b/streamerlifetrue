# Update 02: additional local broadcast source formats

Ownership is split: `IFormatActivity`, the deterministic decks, review and questions here are
pure state owned by the actual StreamSession (not the monitor page). The common career retains
its single 150-second broadcast, actual audience/wallet and one settlement; each optional
activity lasts 72 active seconds, then the common chat and early finish remain available.
No format starts a new timer, scene, wallet or network request. No mandatory title/goal,
financial gate or repeated forced grind is introduced.

The `sound_workshop` source uses four 18-second windows. Both A/B options must be examined
by playing the clip or using the equally effective **Без звука** button. Waveforms are the
48 measured bins of real local PCM (see Audio/Formats); the chosen interpretation is locked
for that window. Eight meaningful variants (two scenarios x four categories) and seeded order
and side assignment give different actual choices, not just renamed tasks. No answer is made
when leaving early; only actually expired windows count missed.

`result_review` is enabled only with real previously stored `contour` event records. No video
or fictional replays. Every chosen moment carries its persisted source stream/event ID.
`channel_questions` can show an empty source forever. The domain, never the UI, supplies
an eligible actual active viewer ID; returning wording only reflects actual identity memory,
not unproven knowledge of a specific past event. Old records with missing recap do not
become invented achievements.

`ActivityDeskView` registers exactly three IDs through DeskFormatBridge, occupies the existing
688x448 monitor source pane and preserves the shared real chat/mixer/timer. Keyboard selection
uses the existing DeskWidgets navigation. Suspended focus or leaving the page stops the one
comparison AudioSource immediately; resume does not auto-play a clip.

Verification available without Unity:

    dotnet run --project 'Assets/StreamerLife/Computer/Formats/Tests~/FormatChecks.csproj' -c Release
    dotnet run --project 'Assets/StreamerLife/Computer/Formats/Tests~/FormatHistoryChecks.csproj' -c Release
    python3 Assets/StreamerLife/Audio/Formats/Authoring~/validate_workshop_audio.py Assets/StreamerLife/Audio/Formats/Resources/StreamerFormatAudio

The second test invokes the existing Campaign/CareerStore in a fresh temporary directory,
records actual accepted Contour domain events and checks the resulting stored diary/reload.
The pure question tests use explicitly injected identities to verify that the activity never
creates its own audience; real active-viewer filtering must be checked by the actual domain.

Native `-probeStreamerDesktop` development-only journey (when the integrator runs it): actual
new isolated profile, actual ContourRound simulation fixture (real ray/pulse outcomes), real
monitor buttons in all formats, audio import sample counts, muted A/B route, stale/double
choices, active-time pause and previous-source IDs. The question path tries a bounded number
of real broadcasts; if no viewer asks, it logs an explicit NOT_EXERCISED marker rather than
fabricating a viewer or claiming a passed answer UI. Native Game View/capture and audio-device
listening remain separate visual/audio acceptance work; managed source check is not execution.
