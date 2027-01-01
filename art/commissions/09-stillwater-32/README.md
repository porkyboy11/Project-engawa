# Stillwater | Engawa garden terrain

[Native garden study](stillwater.png) · [Surface samples](materials.png) · [Eight bamboo forms](bamboo.png) · [Placement data](manifest.json)

Use standard alpha blending for the textured margins. Paint moss first, followed by earth, stone and then gravel. Each material needs one layer at the transition. Stacking identical edge tiles increases their opacity. The thicket and spray have new silhouettes and anchors. Use the current manifest for all eight bamboo forms.

Paint at 32 × 32 px, 1× nearest neighbour. Each PNG in tiles/ repeats independently. For longer stretches, repeat a whole 128 × 128 px patch from repeats/ every four tiles.

[Quick paint sheet](quick-paint.png) has one row per material in manifest order. Each column is the sum of the covered corner bits NW 1, NE 2, SW 4, SE 8. Column 0 is clear and 15 is solid. Paint over a filled background.

For larger patterns, use the corresponding sheet in corners/ with the same columns. Pick row (x mod 4) + 4 × (y mod 4) using world tile coordinates and nonnegative remainders. Keep the pattern aligned across strokes. Use column 15 for interiors on this sheet.

Lay rake rings over gravel and place an existing rock near the centre. The two ring sizes span three or five cells. The six individual steps sit on transparent 32 px squares. Bamboo and rock PNGs use ground anchors. All anchor coordinates in manifest.json are measured from the top left.

Rebuild with Python, Pillow and NumPy using `python -B art/commissions/09-stillwater-32/build.py` from the project root. This artwork uses the project's terrain contours, foliage and drawing helpers. The standalone sheets are for later integration.

