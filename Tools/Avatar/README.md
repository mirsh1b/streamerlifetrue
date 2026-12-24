# Local virtual-camera presenters
This is a **local, data-only** studio avatar facility, not an OS webcam or a portrait image. The application reads no microphone/device and never retrieves a model. No private or third-party likeness is shipped in this commit.

## Neutral public-source option
Source: **Man in T-Shirt and Jeans**, Grab3D, [publisher and license](https://grab3d.com/models/characters/man-in-t-shirt/), CC0 1.0. Publisher reports an AI-assisted Meshy base with Blender cleanup and rigging; retain this disclosure where platforms request it. Use the **rigged GLB**, not the static, light or FBX variant:
https://grab3d.com/dl/man-in-t-shirt-rigged/man-in-t-shirt-rigged.glb
Pinned SHA-256: fd28741177f5dda9942aa444b3035d11d07d80f7b70044445ececb1586d98d5f, 13,316,320 bytes. Check the fingerprint before conversion. Use a temporary directory outside the repo for authoring.

    blender -b -t 2 --disable-autoexec -P Tools/Avatar/reduce_studio_glb.py -- neutral.glb reduced.glb
    python Tools/Avatar/pack_studio_actor.py reduced.glb Presenter.studioactor
    dotnet run --project Tools/Avatar/Checks/ActorChecks.csproj -c Release -- Presenter.studioactor

Dependencies: Blender 4.3 or compatible importer; Python 3, NumPy, SciPy and Pillow. The Blender step reduces the source's 300,000 triangles to 34,000 and preserves 24 weighted bones. Incoming animations are discarded. Skin poses and idle/head motion are game code, not bundled motion capture. The seated pose fits the pelvis to the actual 49.2 cm chair cushion using the weighted clothing geometry. Ankles are positioned from the shoe sole height with two-joint leg IK; this avoids sinking the shoes under the floor. It chooses a supported pelvis offset and torso pitch from the actual upper-arm and forearm lengths; each wrist reaches its own physical keyboard/mouse point with room to bend the elbow. Finger direction, the back of each palm and the keyboard/mouse contact offset are measured once from the selected model’s weighted vertices. The same anatomy frame is used for both portable first-person hands. There is no facial-morph or lip-sync claim.

## Optional personal override
With a legitimately acquired, embedded rigged GLB of your own (one humanoid skin, no external texture URI), run the same packer outside the checkout; reduction is optional for already-small meshes. In your own Windows installation put the result at **Game/Avatar/Presenter.studioactor**, next to the folder containing the actual game executable: i.e. if the EXE is in `Game/`, the file is in `Game/Avatar/`. The game never looks in Downloads or the user's photo directory. The one fixed optional file is data, not an AssetBundle; truncated data, external paths, invalid triangles and dimensions are rejected. To remove it, close the game and delete that one file. A trusted build may contain a neutral template under Unity Resources `StudioAvatar/Presenter.bytes`; a malformed personal file never promotes itself over that fallback.

The secondary display depends on the installed catalogue slot, not merely an order or free upgrade; portable builds with no equipped camera render no invented feed. A missing optional cooked model leaves stock hardware functional and uses an explicitly original 3D model for each upgraded camera, PC and console. Purchased cameras show an original three-dimensional interim host if no licensed skinned presenter is installed. These are not claimed as the imported CC0 meshes or a specific likeness. The main player camera omits the portrait layer; only the separate in-game studio camera enables it.
