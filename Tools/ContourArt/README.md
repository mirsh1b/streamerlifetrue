# Virtual sports-arena participants

Only the generic CC0 sporting participant is loaded from `Volna/RivalAthlete`. The user's virtual-camera presenter, local model files and computer camera are never accessed here. This change affects how rivals look and walk; it does not change the simulator, scoring, reaction time or precision zones.

**Input**: [Man in T-Shirt and Jeans (rigged)](https://grab3d.com/models/characters/man-in-t-shirt/) by Grab3D; SHA-256 `fd28741177f5dda9942aa444b3035d11d07d80f7b70044445ececb1586d98d5f`. The public source is CC0 and the author discloses an AI-assisted base mesh / textures with Blender cleanup. The URL, source hash and redistribution disclosure also ship in the Player's required notices via `Computer/ARENA-ASSETS.json`. Do not replace the source with an unknown likeness or branded uniform.

**Authoring** (Blender 4.3, Python with NumPy, SciPy and Pillow). Use an empty temporary directory outside the checkout for intermediates:

    blender -b -t 2 --disable-autoexec -P Tools/ContourArt/reduce_rival.py -- source.glb TEMP
    python Tools/Avatar/pack_studio_actor.py TEMP/rival-lod0.glb TEMP/lod0.studioactor
    python Tools/Avatar/pack_studio_actor.py TEMP/rival-lod1.glb TEMP/lod1.studioactor
    python Tools/ContourArt/bake_rival.py source.glb TEMP
    python Tools/ContourArt/verify_rival.py

No GLB downloader, runtime importer or new Unity package. Two mesh levels (4,900 and 1,340 triangles) share one instanced HDRP material, a 768-pixel fictional club jersey atlas, a 512-pixel tangent normal and a 256-pixel packed mask. One skin renderer per participant swaps mesh at 15 m; the static data is shared even between the spectator and player arenas. The 24-bone native walk comes from the licensed model; 16 poses plus one resting pose use measured displacement, not time spent stationary. A lookup of real shoe-sole heights prevents a half-blend from sinking the feet. No GPU or FPS performance claim follows from the mesh counts.

**Source checks**: `verify_rival.py` uses both shipped LOD meshes, their actual weights, poses, directional interpolation, feet and Unity texture/material IDs, independently of the original GLB. To test the full native result, run the existing Windows desktop probe `-probeStreamerDesktop -streamerDesktopCaptureDir <new-directory>`. Check the real `arena-probe.png` and physical monitor capture, the seated view, active opponent count, ground contact at rest/in motion and material readability across maps. A Blender authoring preview or a managed compilation is not a Player capture.
