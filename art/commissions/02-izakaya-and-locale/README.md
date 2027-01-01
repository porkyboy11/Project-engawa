# Engawa bar and izakaya · Asset commission 02

Standalone artwork for an island pub, with warm cedar, red lacquer, brass and cool steel. The bar and kitchen share the 16 px source grid of the earlier supermarket commission.

- [Izakaya preview](izakaya-preview.png) and [native-size composition](izakaya-native.png)
- [Bar and izakaya contact sheet](izakaya-contact.png) and [all fixture elevations](izakaya-orientations.png)
- [Coastal and garden flora](flora-contact.png)
- [Locale audit](locale-review/audit.csv) and [market comparison](locale-review/street-comparison.png)
- [Manifest](manifest.json)

## Placement

Render the transparent sprites at 2× nearest-neighbour for the 32 px world grid. Floor fixtures have a suggested physical footprint and a separate image origin and overhang. Countertop, wall and hanging props use attachment points in the manifest and have zero suggested ground collision. The equivalent placement tile allocations are listed for planning. A visual north overhang is part of the sprite height.

Taps are separate props for the bar modules. Mount them by the base anchor on the worktop. Use the fixture fronts and the corresponding north, west and east views for customer and staff layouts. The casks, beer keg, bar stools and serving pieces can be placed independently. Stockable fixtures include separate aligned contents and a precomposited stocked state. Wall menus and ornaments are supplied in their illustrated front views.

The 33–36 px standing markers in the room preview come from the previously measured Memao dimensions. Original Engawa room textures and a table appear in the composition for comparison.

## Locale audit and proposals

The CSV covers 149 brushes across the remaining locale sheets, including the newer compact Engawa street and garden sets. The 12 waterfront revisions are in commission 01. Each audit row lists its painted bounds at source resolution and the decision. Changes target oversized handheld objects and furniture, duplicate props with inconsistent dimensions, and vegetation with simpler silhouettes than the grove set. The small market stands are 44 × 44 source pixels. The new market crates are 16 px wide. Buildings, full-sized trees and landmarks use their existing large silhouettes.

Five locale categories have staged atlas revisions. Each proposed PNG and swatch preserves the original sheet dimensions, cell order and foot pivot. The comparison sheets place the current sprite on the left and its proposal on the right. The new planting sprites keep the locale atlas canvas and pivot, with suggested placement widths in the manifest.

## Rebuild

From the repository root, run `python -B art/commissions/02-izakaya-and-locale/build.py` with Pillow installed. The scripts use the repository drawing helpers and the original reference textures. Outputs are confined to this commission directory.
