# Starter room: measured art handoff

The actual authorized Warm Dorm geometry has been adapted into an enclosed 4.2 × 4.2 × 2.5 m room (3.8 × 3.8 m clear interior). Geometry from the original east/south walls, slab, bed/mattress, wardrobe, casement, drawers, writing table and storage is retained. No original texture atlases, computer, keyboard, chair, posters or commercial logos ship. The comfort apartment and real interactive PC remain separate; no city or view outside the window.

**Factory**: StarterDormShell.Create(parent) creates exactly one root, no Player, camera, computer, audio listener or career. Static material batches use the established APT1 renderer; source bake script and independent binary validator are in Authoring~. New geometry: north/west/ceiling, entry leaf + handle, closed blackout and returns, hanging folded blanket + gusseted pillow, parcel shelf, ceiling diffuser and compact fridge with a fitted door, handle, seals, interior shelves. Dorm-specific PBR maps, light bindings, game flow and hardware/player transitions are separate checkpoints. Do not describe the house as playable until those are verified.

Canonical Unity-local anchors (x,y,z metres; floor at 0):
- Spawn (−.35,0,1.20), yaw 164°; entry door (−.35,0,1.95), yaw 180°. Clear opening .90 m. Do not put a transition trigger over an entire wall.
- Workstation mount (+1.48,0,−.14), yaw +90°; shared existing workstation only. Reparent/move its common root so attached application/streams are not replaced. Parcel support (+.61,.752,+1.66) physically present at exact elevation.
- BedSide (+.035,0,−.47), player facing west, actual mattress centre (−.79,.39,−.74). FridgeDoor hinge (−1.369,0,+1.095); door closed at yaw 0°, open toward +X. FridgeShelf (−1.55,.563,+1.35). Geometry is queryable; a game input animation/persistence owner must guard actions and avoid double consumption.
- ClosedWindow (+.54,1.40,−1.90). No open state. Initial curtains and four surfaces have stable renderer names for finish adapters.
- Actual solids include four walls, floor, ceiling, entry, bed, cabinet, writing table and functional hollow fridge/door. Use .255 m player radius plus .018 skin margin.

Validation: run 'python3 Assets/StreamerLife/Environment/StarterDorm/Authoring~/validate_dorm.py Assets/StreamerLife/Environment/Resources/StarterDorm'. Covers all packed finite/nondegenerate triangles, correct indices/normals, 1,768 directions from inside with no escape to infinity, 81 rays through the original window hitting opaque curtain, capsule-route samples. These are serialized-geometry checks, not a Windows frame. Licensed source information is included in distributed ThirdPartyNotices.txt. New/legacy housing persistence should remain in CareerService, not this art loader.
