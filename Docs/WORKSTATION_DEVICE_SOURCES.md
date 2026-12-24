# Physical studio hardware: optional source recipe
This branch contains an artist-side source recipe, **not** a published Windows build or an assertion that the hardware is already in the in-game shop. No runtime or CI network fetch is introduced.

`Assets/StreamerLife/Workstation/SOURCE_GEAR.json` names six specific CC0 inputs with publisher pages, author, byte size, hashes, derivatives, direct download links and known origin. The original three-key scene controller is separate from those inputs. The owner’s private avatar is neither required nor used by this recipe.

With Python, NumPy, SciPy and Pillow installed, use a separate scratch cache and a clean worktree:

    python Assets/StreamerLife/Workstation/Authoring~/recover_public_gear.py /path/to/public-gear-cache --fetch
    python Assets/StreamerLife/Workstation/Validation/check_equipment_models.py

To work offline, download the six files from the listed publishers, save them in the cache as `<asset>.glb`, and omit `--fetch`. A server may send its download page instead of GLB; do not skip the hash check. The recipe reads **only the six named, fingerprinted inputs**, normalizes scale, produces the three cameras and three tower cases, isolates the fan rotor, packs the physical mask/normal/color maps and schedules no external actions. Ten fan positions are calibrated across two cases. Regenerated source meshes/materials and fan layout are validated locally. Prior to shipping, review them in the actual Unity Editor, install devices through the game shop and check a Windows Player frame.

The original, locally recovered set matched every one of 79 recooked geometry/material/image/layout outputs (before .meta). The test counts triangles across all alternative models; it is **not** a per-frame scene cost.
