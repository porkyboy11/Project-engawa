# Engawa island supermarket · 32 px edition

All 46 supermarket assets are drawn at 32 source pixels per placement tile. Import at 1× world scale and sample with nearest-neighbour filtering. The placement footprints, overhangs in world pixels and available facings match the earlier market pack. The seafoam chiller, fruit stand, checkout and ivory register use the approved resolution-study drawings directly.

- [Assembled market](review/market-preview.png) and [native-size view](review/market-native.png)
- [Displays](review/displays.png), [checkout](review/checkout.png), [backroom](review/backroom.png), and [decor](review/decor.png)
- [Stock layers](review/stock-layers.png) and [directional views](review/directions.png)
- [Manifest](manifest.json)

## Stock and placement

Use the ready-to-place empty or stocked PNG for each fixture. To compose your own arrangement, draw the shell, the merchandise, and the front trim or glass in the order listed in the manifest. Every layer has the same size and origin. Some fixtures have no separate front layer. Refrigerated case backs are closed in the rear views where shelving would be hidden.

The manifest gives the footprint separately from canvas dimensions and overhang. Use its top-left placement origin or base anchor for floor sprites. Mount countertop, wall and hanging props by their attachment anchors. The position of a fridge door or a price strip belongs to the artwork. Collision and inventory behavior belong to later integration.

## Rebuild

Run `python -B art/commissions/05-market-32/build.py` from the repository root with Pillow installed. The generator reads the earlier market layout and anchor metadata, draws detail directly into 32 px-per-cell canvases, and reuses the study drawing functions. The outputs live in this commission folder.
