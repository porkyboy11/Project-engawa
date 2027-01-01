# Engawa · Island supermarket master list

This commission completes the supermarket section of the master list with 46 original asset types. The shared palette reflects a small family-run island market. Warm cedar trims the shop fixtures, seafoam enamel marks the sales floor, and cool steel distinguishes the cold cases and stockroom.

- [Assembled market preview](review/market-preview.png) and [native fit check](review/native-fit.png)
- [Displays](review/displays.png), [checkout](review/checkout.png), [backroom](review/backroom.png), and [signs and decor](review/decor.png)
- [Aligned stock layers](review/stock-layers.png)
- [Machine-readable manifest](manifest.json)

## Scale and placement

A 16 px source tile is one 32 × 32 world placement cell. Use nearest-neighbour sampling at 2×. The manifest gives the physical floor footprint separately from the visible height, the upper-left footprint position in each canvas, and image-space anchors for the mount points. Countertop objects and wall fixtures allocate zero floor cells. The original Engawa furniture and the measured 33–36 px Memao standing-height markers provide scale comparisons.

The gondola is 3 × 1. Either long side can present a stocked face. Wall units, refrigerated displays, and checkout furniture include directional views as listed. The south-front configuration is the default for fixed signs and compact stockroom props. The door is a visual assembly designed for a one-cell opening whose collision and animation will be assigned during integration.

## Stock and appearance

The empty fixture and its merchandise overlay share the same canvas and origin. Overlay the merchandise at (0, 0) or use the precomposed stocked PNG. Closed cabinets and freezer lids have their own variants. Side and back views show only what is visible from that direction. The merchandise PNG represents a full decorative arrangement for the listed fixture. Game inventory can later swap this layer to reflect stock.

## Rebuild

Run `python -B art/commissions/03-market/build.py` from the repository root with Pillow installed. The generator uses the existing commissions' native pixel drawing helpers and reads the original furniture textures only for the scale comparison. All assets and review sheets are generated inside this directory. The files are staged for later integration.
