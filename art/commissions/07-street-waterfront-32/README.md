# Engawa streets and waterfront · 32 px edition

This pack redraws the market stalls and streetscape, the full waterfront brush group, and the eight compact Engawa street fixtures at 32 source pixels per placement tile. Render at 1× with nearest-neighbour filtering. Weathered timber, stitched and scalloped awnings, weathered enamel and salt-stained boat hardware use the same detail scale as the supermarket and izakaya.

- [Assembled market quay](review/market-quay.png) and [native-size preview](review/market-quay-native.png)
- [Market and street brushes](review/street.png), [waterfront brushes](review/waterfront.png), and [compact street fixtures](review/engawa_street.png)
- [Manifest and atlas geometry](manifest.json)

The produce, fish and fruit stalls, their small crates, and the waterfront fish crate have aligned empty, contents and stocked PNGs. Composite contents directly over the empty PNG. Standalone sprites use a bottom-centre ground anchor, and the manifest includes suggested visual footprints in 32 × 32 cells.

The staged atlas sheets preserve the original brush order and use 384 × 352 source-pixel regions, each with a foot anchor of (192, 320). Use a palette configured for those dimensions at 1×. The matching 32 px swatch sheets are thumbnails. The market quay is a review composition and samples the existing meadow textures.

Run `python -B art/commissions/07-street-waterfront-32/build.py` from the repository root with Pillow installed. All PNGs and review sheets are generated inside this commission directory.
