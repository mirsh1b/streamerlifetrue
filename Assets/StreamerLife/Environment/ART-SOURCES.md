# Apartment art: sources, modifications, and attribution

One furnished 4.80 × 5.60 m studio. Interior coordinates are in metres, +Y up, +Z looking from the seat to the monitor. The workstation module owns the desk, chair, and hardware; this environment owns only the room around it. Artwork in this directory is not taken from Streamer Life Simulator 2.

## Selected source assets
- **Glam Velvet Sofa**, Eric Chadwick; © 2021 Wayfair, LLC. [Original and author credit](https://github.com/KhronosGroup/glTF-Sample-Assets/tree/main/Models/GlamVelvetSofa), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Adaptation: geometry and UVs for Unity coordinates; remove product presentation and optional light; convert velvet, feet and leg materials to HDRP. Attribution applies to the model and baked texture derivatives; no endorsement implied.
- **Wood Floor**, Dimitrios Savva ([Poly Haven](https://polyhaven.com/a/wood_floor)); CC0 1.0.
- **Beige Wall 001**, photographed by Dimitrios Savva, processed by Rico Cilliers ([Poly Haven](https://polyhaven.com/a/beige_wall_001)); CC0 1.0.
- **Potted Plant 04**, James Ray Cock ([Poly Haven](https://polyhaven.com/a/potted_plant_04)); CC0 1.0. Scan of a small zebra haworthia in a ceramic pot. Retained as true cut-out leaf geometry at full silhouette on the wall shelf.

The Poly Haven material and model files are [CC0](https://polyhaven.com/license), not just free to download. Derivatives use channel-packed mask maps; input maps are from the artist, not generated substitutes. Assets marked CC BY retain their attribution when this content is redistributed. Keep this file and the credits shipped with the game together.

## Spatial contract (root-local, metres)
|Anchor|Position|Purpose|
|---|---|---|
|Spawn|(-1.10,0,-2.05), yaw +24°|Clear standing start; faces desk|
|Desk|(.65,0,1.80), yaw 0°|Workstation floor-centre origin; front is -Z|
|Seat|(.65,0,1.00)|Seat character's **floor** anchor|
|Stand|(0,0,.65)|Safe dismount left of chair|
|DeliverySpot|(-2.00,.76,-1.85)|Top of low entry console; parcel belongs to gameplay|
|Door|(-1.10,0,-2.80)|Closed entry door; no city navigation|
|Window|(2.40,1.60,1.50)|Position behind permanently closed opaque blackout curtains; no exterior content|
|Lamp|(.25,1.08,1.66)|Local warm desk-light position, not lamp geometry|

ApartmentFactory.Build(Transform parent) returns an ApartmentLayout. It supplies the anchors above and an ApartmentLighting controller accepting SetEvening(evening, immediate). Stand and seat positions do not include eye height.

## Additional kitchenette and storage scans/models
All five following model and texture sets are CC0 1.0 from Poly Haven. Adaptations include resting-pose extraction, coordinate and size fitting, packed HDRP material conversion and texture filtering for the in-room viewing distance. The source rig is not required for these static props.
- [Electric Stove](https://polyhaven.com/a/electric_stove), Kuutti Siitonen. Working surface only; cold cooktop, not an interactive cooking system.
- [Vintage Electric Kettle](https://polyhaven.com/a/vintage_electric_kettle), SV Garip.
- [Pot Enamel 01](https://polyhaven.com/a/pot_enamel_01), Kuutti Siitonen.
- [Modern Ceiling Lamp 01](https://polyhaven.com/a/modern_ceiling_lamp_01), James Ray Cock.
- [Drawer Cabinet](https://polyhaven.com/a/drawer_cabinet), Ulan Cabanilla. Free-standing cabinet by the far wall; the small delivery console is a separate fitted item.

## Architectural finishes
- [Rough Linen](https://polyhaven.com/a/rough_linen), colormass (photography), Rico Cilliers (processing), CC0. Re-dyed neutral while preserving actual thread structure.
- [Dirty Carpet](https://polyhaven.com/a/dirty_carpet), Rohit Seervi, CC0. Desaturated and adapted to a muted flatwoven rug.
- [American Walnut Veneer](https://polyhaven.com/a/american_walnut_veneer), Jenelle van Heerden, CC0. Used on the door, console, picture frame and shelf.

## Window decision
Opaque blackout drapes are sewn shut across the opening in this vertical slice. No toggle, no save field, no exterior geometry or outdoor photograph. Natural-looking daytime and evening light is provided by the apartment fixtures.

Kitchen still life: [Wooden Bowl 01](https://polyhaven.com/a/wooden_bowl_01) and [Food Apple 01](https://polyhaven.com/a/food_apple_01), both by Oliver Harries, CC0. Rescaled at true tabletop size with HDRP surface conversion. Prep card and studio print are original art.

## Wall finishes
ApartmentLayout.SetWallPaint(0…5) applies a catalog choice to the two paintable wall mesh groups only; ApartmentLayout.WallPaintIndex reports the current choice. Zero restores the exact authored split finish (sage accent / warm side walls). The other five are warm white, stone grey, sage, slate blue and matte charcoal. Bump, plaster scan, UVs and roughness stay intact. The dark finish is charcoal with about 4.4% diffuse reflectance at the sampled plaster median, not a featureless zero-black surface. The simulation owns both save index and value validation; this renderer never persists a separate choice. Call after constructing/loading a room.

Storage detail: [Wicker Basket 02](https://polyhaven.com/a/wicker_basket_02), Kuutti Siitonen, CC0. The woven model is sized and placed on the existing cabinet shelf and uses native PBR maps.

## Floor stains and ceiling paint
ApartmentLayout.SetFloorFinish(0…5) and SetCeilingPaint(0…5) are independent from each other, wall paint and the workstation finish. They return their original per-renderer property block at zero. The floor uses five offline, luminance-preserving stain variants from the credited CC0 Poly Haven Wood Floor photograph, plus the original. Each keeps the same knots, board seams, original normal, roughness and UV scale. The fine ceiling surface reuses a low-intensity normal from the credited Beige Wall photograph; changing its paint does not replace ceiling geometry or the light fittings. No new shader/material instances are allocated on a switch. The new neutral physical art print is titled «ЗВУК / ФОРМА» (an in-world study, not game branding).

## Closed curtain dyes
ApartmentLayout.SetCurtainFinish(0…5) and CurtainFinishIndex refer only to the color, **never** an open/closed state. The original, warm white, linen grey, midnight blue, graphite and matte black share the opaque sewn mesh, measured coverage, roughness and normal map. For alternate colors, a single dye-ready version of the credited Rough Linen photograph retains its real weave; the modifier is scoped to the Blackout batch and does not change the kitchen dish towel.
