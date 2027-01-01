# Engawa market resolution study

The [native comparison](comparison-native.png) places the current 16 px art at 2x beside the redrawn 32 px art at 1x. Both use nearest-neighbour sampling, identical canvas dimensions, identical floor placements, and identical scale markers. The [enlarged comparison](comparison-enlarged.png) doubles both panels for inspection. The 33 and 36 px markers show the measured Memao sizes in source pixels. At the game's current 2x character scale those markers are 66 and 72 world pixels tall.

The chiller, produce display, and checkout each occupy 2 × 1 cells. Their 64 px wide canvases are 86, 52, and 52 px tall. Place the footprint at the bottom of the canvas and anchor at the centre of the lower edge. Mount the register to a countertop by the same bottom-centre anchor. The [redrawn vignette](study-native.png) includes an optional paper bag and loose price cards.

Assemble the chiller from shell, stock, and glass in that order. Assemble the produce display from shell, stock, and trim in that order. Empty and stocked composites are included.

Run `python -B art/commissions/04-market-resolution-study/build.py` from the repository root with Pillow installed. The study uses explicit pixel shapes at 32 px per cell. It lives alongside the existing game artwork as a review sample.
