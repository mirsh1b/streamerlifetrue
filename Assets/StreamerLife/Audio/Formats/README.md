# Original local audio-workshop material

The 16 short mono PCM WAV clips in `Resources/StreamerFormatAudio/` are new, original
mathematical signal synthesis for this game, not ripped voices, music, copyrighted recordings,
real microphone input, internet calls or text-to-speech dependencies. The voice-like electronic
test fragments are non-verbal; all accessibility captions describe the actual audible test.
Each is 3 seconds, 24 kHz, 16-bit. They are part of this game's authored source under the same
permissions as its original code. `WorkshopAudioMetrics.json` stores SHA-256 and exact PCM
waveform bins and numerical readouts; the simulator only inspects the actual local clips.

Reproduce the original PCM and its JSON with
`python3 Authoring~/make_workshop_audio.py Resources/StreamerFormatAudio`, then check with
`python3 Authoring~/validate_workshop_audio.py Resources/StreamerFormatAudio` (requires NumPy).

The 8 A/B pairs have genuinely distinct fault mechanisms: excessive background noise or
loss of a quiet reference tail; pre-monitor clipping or too-low gain; overlap or delayed cue;
loss of the control band or strong intrusive high-pitched energy. The clipping percentage is
measured **before** limiting the playback level, explicitly identified in the readout.
Every file has actual peak below 0.621 FS and smooth start/end; Unity importer retains the
PCM/sample rate without normalization. One comparison speaker uses existing Master/UI audio
mixer, hard mute and isolated fallback gain; pause/focus loss stops, does not auto-resume.
Metrics are not a real microphone meter. No optional sound is required to answer.
