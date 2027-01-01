# Engawa izakaya · 32 px edition

The 33 bar and izakaya assets are drawn at 32 source pixels per placement tile and use 1× world scale. The pack carries forward the earlier footprints, directions and attachment points. Amber brass, reddish lacquer and dark timber are shaded against cool steel and glass. Wear is concentrated around tap fittings, barrel hoops, shelf lips, and the edges of counters.

- [Assembled izakaya](review/izakaya-preview.png) and [native-size view](review/izakaya-native.png)
- [Taps, barrels and shelving beside the earlier artwork](review/hardware-comparison.png)
- [Contact sheet](review/contact-sheet.png) and [directional views](review/directions.png)
- [Empty, stock overlay and stocked views](review/stock-layers.png)
- [Manifest](manifest.json)

## Stock and placement

Bottle shelves, glass shelves, the yakitori grill and the bottle crate have separate contents. Use their ready-to-place empty and stocked PNGs, or composite the layers in the manifest's stock layer order. The shelf lips or grill fronts, where supplied as trim, go above the contents. Each layer shares the fixture's full canvas and origin. Closed back elevations use a single PNG.

A floor footprint is separate from sprite height. Use the top-left placement origin or base anchor for floor objects. Attach taps and other countertop props by the bottom anchor. Mount the paper lantern and noren by their top anchors. All coordinates are in 32 px source space. The room preview uses numerical Memao scale markers and original Engawa artwork.

## Rebuild

From the repository root, run `python -B art/commissions/06-izakaya-32/build.py` with Pillow installed. It uses the earlier commission's layout and placement metadata, draws new native pixels, and generates transparent PNGs and review sheets in this folder. The previous artwork appears only in the before-and-after sheet.
