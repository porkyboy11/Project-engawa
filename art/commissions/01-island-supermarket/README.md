# Project Engawa · Island supermarket

This standalone art pack uses the Hydrangeas at Dusk palette and the three-quarter view of Engawa's cedar counters, chairs, cupboards and kitchen fixtures. Warm timber frames the public displays. Cooler enamel and glass distinguish refrigeration, and galvanized steel marks the stockroom.

- [Labelled contact sheet](contact-sheet.png) shows all four directions at game scale.
- [Empty and stocked states](stock-states.png) compares the south-facing displays at native size.
- [Native-resolution fit check](native-review.png) compares existing furniture with the new fixtures. The [enlarged view](review-detail.png) uses nearest-neighbour scaling.
- [Waterfront proposals](locale-review/waterfront-comparison.png) previews a separate pass on all 12 waterfront brushes.

## Placement and states

The [manifest](manifest.json) lists dimensions, the footprint, placement origin, visual overhang and PNG paths for every orientation. Each 16 px source cell maps to a 32 × 32 world cell at 2× nearest-neighbour scale. Use the image-edge coordinates in the manifest for alignment. The pixels above the placement origin are visual height. Register art is a separate countertop prop with a suggested one-cell surface allocation.

Run the aisle as start, middle and end. The one-cell endcap faces the cross aisle and can be used independently. The fixtures use N, E, S and W fronts, with width and depth swapped for side directions. Counter modules, a corner and a lower service module share the same cedar finish.

Goods align with the empty PNG at offset (0, 0). Composite the merchandise over the empty sprite or use the included stocked PNG. Rear views of the wall shelf, upright chiller and stockroom rack show enclosed backs and use the empty file for either inventory state. The stock layers are visual sets for each fixture and direction.

## Character scale

The local Memao pack is the character scale target. The ten south-facing standing frames measure 33–36 source px from visible top to the game's foot anchor, with 16–24 px visible widths. That works out to 66–72 px of visible standing height in-game at 2×. The comparison uses original measurement markers with those bounds. The existing traveller and Mio appear only in the original furniture reference panel. Runtime collision dimensions belong to integration.

## Rebuild

Run from the repository root with Python and Pillow installed.

```powershell
python -B art/commissions/01-island-supermarket/build.py
python -B art/commissions/01-island-supermarket/waterfront_review.py
```

The supermarket sprites are under `sprites/`. The generation scripts use deterministic pixel drawing. The review sheets read the repository's original reference PNGs for comparison. The waterfront review copies preserve the original 192 × 176 atlas cells, 32 × 32 swatches, brush order and (96, 160) foot pivot. They fit beside the published game assets as review material until integration.
