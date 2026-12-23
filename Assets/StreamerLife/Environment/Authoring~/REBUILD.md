# Apartment authoring and review

The project ships all runtime geometry, converted images and serialized HDRP materials.
A player, developer who opens the Unity project, or offline build machine **does not**
download third-party content or require Blender. The steps below are only for artists
who want to edit the source. Never replace the artwork with a flat room photograph.
Consult ../ART-SOURCES.md for the source licenses, author names and changes. Retain the CC BY sofa attribution in builds.

## Source and build

From the repository root, with Blender 4.3.2, Python 3.9+, NumPy and Pillow:

    A=Assets/StreamerLife/Environment
    T="$A/Authoring~"
    R="$A/Resources/ApartmentArt"
    C=LocalArtCache
    python3 "$T/fetch_sources.py" "$C"
    python3 "$T/fetch_sources.py" "$C" --verify-only
    python3 "$T/convert_surfaces.py" "$C" "$R"
    python3 "$T/refine_finishes.py" "$C" "$R"
    python3 "$T/small_prop_maps.py" "$C" "$R"
    python3 "$T/make_print.py" "$R"
    python3 "$T/make_hdrp_materials.py" "$A"
    blender -b --factory-startup --python-exit-code 1 -P "$T/assemble_art.py" -- "$C" "$R"
    python3 "$T/write_meta.py" "$A"
    python3 "$T/validate_studio.py" "$A"
    OPENBLAS_NUM_THREADS=1 python3 "$T/validate_blackout.py" "$A"
    python3 "$T/validate_surfaces.py" "$A"

The optional 28,034,848-byte original source cache (61 files, SHA-256 pinned) lives **outside**
Assets. If an upstream file changes or disappears, the downloader stops rather than
trusting a different asset. The poster and prep card reference DejaVu Sans by default;
DEJAVU_FONT_DIR can point at an alternate local directory containing the same regular/bold font files.

## Geometry, rendering and lights

- The packed APT1 file stores little-endian positions/normals/UVs and triangle indexes, in actual Unity metres. The Blender importer changes handedness exactly once. Exceptions in the runtime reader identify malformed files. Surfaces are per material and per spatial group, not one draw per prop component.
- 4.8 × 5.6 m interior, +Y up, +Z seated gaze. Workstation, computer UI, and player are bound by the bootstrap, not duplicated in the room. The living and kitchen ceiling fixtures plus a cabinet strip illuminate the interior; there is no desk lamp or associated control. The narrow boxed realtime reflection is refreshed on demand, never once per frame.
- The window is completely behind the fixed blackout curtains. Side returns meet the wall; a pelmet closes the top. Do not add a curtain toggle, transparent plane, outdoor photography, external geometry, or a simulated exterior sun.
- For an offline DCC geometry/material check, run the supplied preview script with STL_RELOAD_PACKED=1. It reconstructs the **actual packed Unity triangles** and materials rather than using a separate concept scene. The architectural camera choices are entry, kitchen, window, seat; game-entry reproduces the standing lens; game-seat reproduces the normal physical sitting lens, including the display-height-dependent fit; game-seat-focus reproduces the opt-in close focus. The oblique desk-detail is an art-inspection camera, not gameplay. Set STL_CYCLES_DENOISE=1 only in a Cycles build that supports OpenImageDenoise. Example (room only):

      STL_RELOAD_PACKED=1 STL_CYCLES_DENOISE=1 blender -b --factory-startup --python-exit-code 1 -P "$T/preview_cycles.py" -- "$R" room-review.png entry evening 1152 32

  Optional last argument: workstation author's compatible Blender importer. STL_STUDIO_MIC=1 selects its upgraded microphone. STL_MIC_POSE (0…1) and STL_DESK_FINISH (0…5) select the actual hero asset state. STL_DESK_MAT is the real SKU (mat_starter or mat_small_/mat_desk_ plus ink, wave, grid or amber). STL_MONITOR_LAYOUT may reference a raster export from the real computer UI for DCC proof only. The runtime monitor uses the live canvas and does not read that file.
- A DCC preview is not a Unity Game View screenshot. A managed compile is not a Windows player build. Final visual QA requires running the project with its pinned Unity editor/HDRP, checking entry and seated exposures, flicker, normal map direction, raycast distances, curtain occlusion, and local cubemap update after the lighting changes.

## Optional decode microbenchmark

Copy benchmark-decoder.cs.txt to Program.cs in an empty .NET 8 Console project and pass the resource directory as its argument. It decodes the exact 11 room packs with and without a 32 KiB buffer, considers all vertex floats and indexes, checks both sums match, then alternates strategies through eight measured iterations. It measures **managed data decoding**, not Unity scene construction, GPU upload, frames per second or Windows startup time. The runtime keeps only the buffered reader.

## Optional wall finish and real Game View checks

Run validate_paint.py on the environment folder to check that six indices are stable and distinct and that only the actual two painted wall batches use the tint. A single offline (not Unity) Cycles preview may set STL_WALL_PAINT to 0…5. Set STL_WALL_SWEEP to an output folder to render all six physical finishes from one unchanged camera with identical light and samples.

In a licensed Unity Editor/Windows player, at the same camera and time, take actual game captures before/after choosing each paint with an independent desk finish. Verify:
1. Index 0 returns the original two-tone wall, all five other finishes cover shell side and accent only. Ceiling, wall print, trim, desk, furniture and curtain color must remain unchanged except reflected light.
2. Walk close enough to see the photographed plaster grain in charcoal and white; no pink shaders, blown ceiling disks, transparent cloth or missing texture. Look at the curtain near sill height and from both grazing side angles.
3. At night, both ceiling fixtures keep the desk readable. The powered dark computer screen should produce a much weaker neutral glow, without any desk lamp. At day's start, the room remains lit despite fully opaque curtains. Wait for on-demand reflection before comparing.
4. Save, relaunch, enter and leave the seat. Both the original selection and dark finish remain independent of the desk. A color change should not allocate new material instances; inspect actual player if measuring draw calls, performance and exposure.

## Floor/ceiling and contact regression
After generating OakFloor_Color.jpg from the original photographic source, run:

    python3 "$T/stain_oak.py" "$R"
    python3 "$T/write_meta.py" "$A"
    OPENBLAS_NUM_THREADS=1 python3 "$T/validate_finishes.py" "$A"
    OPENBLAS_NUM_THREADS=1 python3 "$T/validate_contacts.py" "$A"

The five 1024² floor albedos are physical stain/whitewash variants of the same photograph, not a change to the UV coordinates or to a screenshot. Use STL_FLOOR_FINISH and STL_CEILING_PAINT individually (0…5). STL_SURFACE_SWEEP renders six matched example pairings; this does not constrain the 36 independent in-game pairings. Game View check: set a dark floor with a bright ceiling, then reverse them, restore each independently and reload. Door/desk/other timber should never tint with the floor.
The contact gate projects actual under-surface vertices onto real support triangles for the sofa, rug, basket, console, shelf plant, bowl and kettle.

## Curtain finishes
After refining Linen_Color.jpg, run dye_linen.py on the resource directory. Then run validate_curtain_dyes.py and validate_blackout.py on the environment directory. Use STL_CURTAIN_FINISH (0…5) or one STL_CURTAIN_SWEEP output directory for matched offline views. The default tint remains untouched; restore game index zero to recover it exactly. Dyes change only the Blackout renderer, not its mesh, opacity or the kitchen towel. A real licensed PlayMode test should inspect two renderers sharing the same Linen material before and after each dye's property-block change.

## Reviewing native player evidence without touching it
After the explicit Development Player apartment probe returns two real PNGs, use `python3 "$T/inspect_player_capture.py" <fresh-capture-folder> --player-log <Player.log>`. Requires Pillow. The tool only reads the native receipt/PNGs/log; it rejects a stale or repeated backbuffer, missing/mostly-black render or substantial magenta areas. Explicitly skipped configurations exit 2, not success. Do not feed a Blender preview to this procedure or claim the metrics certify fidelity. Always inspect the original unaltered frames and report the graphics device (including software WARP).

For the blackout centre seam, coverage alone is insufficient: two opaque panels can intersect while still blocking every sight line. Run validate_curtain_seam.py on the environment folder after packing. It samples 3,237 actual interior rays across both sides of the real overlap and requires space between the inner surfaces; the separate 495-ray test checks that no eye can see the window. Keep the leading edges tailored and layered rather than allowing full-amplitude pleats to collide.

## Reflection refresh regression

`dotnet run --project "$T/LightTransitionChecks.csproj" -c Release` executes the same
transition state used by the runtime light rig, including delayed frames, suspension,
mid-fade changes and one settled-state request. It is not a GPU test. The on-demand
cubemap uses explicit HDRP settings: 128px faces, room-scale .075–7.6m clip, box projection,
no layer 30 (isolated in-game arena). In native Game View, change a finish during a fading
lighting transition. Once the actual light settles, nearby reflective materials must update
again; the render must not keep a cached mid-fade light or old desk finish.

## Indoor-light calibration from the first actual Windows player

The genuine 0.1.0 Windows D3D11 software-WARP window capture from source
`d5b3d147` (not a Blender image) revealed a severely dark room: 53.6% of non-menu
pixels were below 12/255 display luminance, with the original floor/curtain/chair
sample medians 2.4/8.8/14.6. Two oversized ceiling shadows were caused by opaque
opal-shade proxies blocking the light mounted just below their shells. Both point
sources now sit inside measured diffusers; only the opal meshes omit opaque shadow
casting, while the separate metal/cable housing retains shadows. A broad low-energy
ceiling and wall return approximate reflected interior light, scaled by the selected
finishes' linear reflectance. Neither is an external sun or a desk lamp. Manual fixed
EV preserves consistent exposure in dark/bright paint tests; bloom is very restrained,
motion blur disabled in the apartment. The mini-arena keeps its own volume.

Run `OPENBLAS_NUM_THREADS=1 python3 "$T/validate_lighting.py" "$A"` for the
independent relative illuminance estimate against actual room triangles. The model
integrates ideal Lambertian area sources, tests direct visibility, and intentionally
makes **no** claim about HDRP exact output. The night desk estimates improved from
7.9 to 43.7 lx and floor from 10.5 to 42.2 lx with the latest no-lamp recipe; exposure
was raised by ~1.45 stops. These lux estimates refer to unobstructed surfaces and are
not lighting-compliance measurements or rendered Game View values.

`STL_LIGHT_RECIPE=legacy|rebalanced` and `STL_PREVIEW_ASPECT=1.3333333333` allow
matched offline light review at the 4:3 window aspect. Cycles already traces bounce,
so the offline comparison changes the lamp recipe and exposure rather than doubling
HDRP's diffuse approximation. Do not compare the absolute Cycles brightness with
WARP as if they were one renderer. Next native development capture: same camera and
time, inspect entrance and seated view against real HDRP; check black/white finishes,
ceiling highlights, shadows, normal maps, and absence of lost desk/curtain details.
