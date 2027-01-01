# Paint your first corner of Engawa

Open **Godot 4.8 .NET** and the project at `src/Game/project.godot`. Stop the game with **F8** if it is running. In the **FileSystem** dock, double-click **`res://world/town.tscn`**. Choose **2D** at the top. Scroll to zoom and drag with the middle mouse button to pan. You can also use **Ctrl+Shift+O** and search for `town.tscn`.

![Godot editor showing the two paint layers and a magnified key to the brushes](images/town-brushes.png)

## Try a little garden

1. In the **Scene** tree on the left, click **Garden**. At the bottom, use **TileMap → Tiles**, not TileSet or Terrains. Choose the pencil (**D**). In **Base Tiles**, click the **third square** from the left: the purple hydrangea. The small **+** control above the palette enlarges the swatches.
2. Click a clear patch of lawn to the right of the blue cottage's path. The brush is just an icon; a full-sized bush should appear in a moment. Try a few more. Different positions give different flower colours. Right-click to erase. **Ctrl+Z** undoes a stroke; **Ctrl+Shift+Z** redoes it.
3. Select **Ground** in the Scene tree. Pick the **second square**, dirt, and drag a path through the lawn. The borders curve automatically. Paint **sand** beside the sea to reclaim a little land, or **water** to cut a cove. Keep a dry route to Aki, the little figure down on the beach.
4. Press **Ctrl+S**, then **F5** (Run Project). Use WASD and walk through your hydrangeas. Press **O** to look around, **Home** to return. Stop with **F8** before editing again. No terminal commands are needed to play the saved layout. The editor figures mark starting positions; they don't run the simulation.

For a navigation experiment, put **one** fence post on the path directly above Aki, leaving the adjoining gaps open. Watch him at 4× when he gets thirsty. He should walk around it. Undo the fence when you're done.

## Brush key (left to right)

| Layer | Brushes | What happens |
| --- | --- | --- |
| Ground | Grass, dirt path, sand, water, asphalt, wood decking | Water blocks movement. Erasing restores grass inside Map Size, empty space outside unless Garden is painted. Use asphalt for roads and wood decking for crossings. |
| Garden | Tree, fence, hydrangea, wild grass | Only the tree's base square and the fence block movement. Each square holds one garden brush, independent of its ground. Erase at the trunk or foot, not the leaves. |
| Ornaments | Small trees, flowers, grasses, stones and garden details | Decorative only. These can overlap Garden without replacing it. They do not extend the map or change collision. |
| LocaleArt → Surfaces, Scenery, Details | [Floor finishes and scenery palettes](art-and-assets.md#locale-tilesets) | Decorative only. Paint over playable ground, not instead of it. A painted table has no slots; a painted house has no room. |

### Add Town Details without replacing a palette

Drag `res://world/art/town_details.tscn` from **FileSystem** onto **Town → LocaleArt** in the Scene tree. Select the new **TownDetails** layer, leave its transform untouched, and paint with **TileMap → Tiles**. It uses the same grid as the original scenery. You do not need to replace `Scenery`, `Details` or their TileSets.

The garden set includes a stone lantern and basin, a potted maple, hydrangeas, cosmos, a bamboo screen, stone steps and a cluster of seaside rocks and grasses. These are decoration: the steps don't change elevation and screens don't block movement. Paint on existing ground. Use the Garden fence brush for a solid barrier.

Switch the TileSet source to **Town Details · Street** for the red postbox, vending machine, timber bench, lamp post, bus stop sign, shelter, bicycle and noticeboard. These are visual props, not services or collision objects.

![Godot scale test with a traveller, three facade combinations and the Town Details brushes](images/town-details.png)

### Give residents a place to visit

Drag `res://world/destination.tscn` onto **Town** as a direct child. The marker's position is the upper-left corner of its editor rectangle. The rectangle and label disappear in play. Paint the ground first: moving a marker beyond the coast won't create land.

For a first experiment, mark a quiet bank beside a pond:

![Godot test garden showing two public fountains and a functional bench next to a path](images/public-place.png)

1. Set **Destination ID** to `willow_pond`, **Display Name** to `Willow Pond` and **Kind** to `garden`. Keep the ID stable. The display name can contain spaces.
2. Set **Area Size** to `(6, 4)` and add **Arrival Offsets** `(1, 1)` and `(4, 2)`. These are relative to the marker. Put the dots on walkable ground beside the water. Someone taking a walk can follow the points in order. Keep consecutive points within 16 cells of each other, counting horizontal plus vertical steps.
3. Choose **Activities** from `rest`, `walk`, `watch`, `sit` and `read`. For `sit`, place a functional seat nearby and keep its approach open. For `read`, someone must bring a book. The marker supplies neither.
4. Leave **Is Public** and **Familiar** checked for a well-known outing. Untick **Familiar** to let people discover the place individually. Turning **Is Public** off excludes it from autonomous outings; it doesn't put up a physical fence.
5. Check the warning icon, save and press **F5**. Use **O** to inspect the residents. Try adding a second destination with kind `shore` and compare their choices over a day.

Keep each ID unique, including across all building room IDs. A duplicate or a destination with no usable offsets or activities is omitted with an editor warning. A location can have up to 32 arrival points. The area guides placement; the simulation uses those points for visits. Public, church, bar, restaurant and supermarket buildings also provide a destination at their interior entrance. They don't sell goods or employ staff yet.

### Try a bend, bridge and fishing pier

![Godot test layout: a kerbed turn beside a cedar footbridge and a T-shaped pier](images/shore-crossings.png)

On **Ground**, paint a three-cell-wide strip of asphalt east, then turn north. Overlap the two strokes by a full **3 × 3** square. Leave the outside corner filled; the artwork rounds it, not the movement grid.

For a little wooden bridge, paint a water channel and then draw **wood decking** (sixth brush) from bank to bank. For a pier, stop in the water and widen the tip into a T. Here are three small paint patterns; `.` is dry land, `R` asphalt, `W` water and `D` decking.

```text
Road bend    Bridge       Pier
....RRR.     ..WWWW..     ...D....
....RRR.     ..WWWW..     WWWDWWWW
RRRRRRR.     .DDDDDD.     WWWDWWWW
RRRRRRR.     ..WWWW..     WDDDDDWW
RRRRRRR.     ..WWWW..     WWWWWWWW
```

Decking **replaces** the water cell. It's a real walking surface, not decoration on top of an impassable tile. Paint water back to remove a crossing. Erasing the deck instead restores grass or void. Use the Ground brush, not a similar-looking decorative floor finish in LocaleArt.

**Fencing a garden:** Use the second Garden brush for every direction. Draw along a row, then straight up or down from the last square. Corners, ends, T-junctions and crossings appear automatically. Diagonally touching squares stay separate. Right-click one square to open a gap for a path; the neighbouring ends will cap themselves.

The brush layers store **what** you painted. The artwork above them is generated, so toggling a layer's eye isn't a way to erase its contents. Use the eraser. Keep the layer names, transforms and TileSets intact. The game uses square collision cells even where the shore looks curved. Water is impassable sea, **not** a decorative puddle.

## Moving things and making more space

Select **Town** to edit **Map Size**, **Player Start** and **Aki Shore** in grid squares. Leave a free square beside Aki for Mio. X increases east, Y increases south from (0, 0). **Map Size** is the guaranteed grass rectangle. Try changing X from 44 to 52 for a strip of new grass to the east. The sea and road won't extend themselves.

You can also paint outside Map Size, including negative X or Y (up and left of the upper-left corner). The canvas grows automatically to include every painted Ground or Garden cell. Unpainted space outside Map Size is empty canvas, not grass: paint a Ground tile, or only a Garden tile (it gets grass underneath), and the map extends to hold it. Fences connect across the old Map Size border too. Shrinking Map Size only removes that guaranteed grass; strokes outside it stay painted and keep the map large, so erase them (or undo) to shrink further.

The whole canvas can span at most **512 × 512 tiles**, including Map Size. If strokes stretch wider or taller than that, Town shows a yellow warning and the game or export refuses until you erase or move the farthest paint. Markers and houses must sit inside the resulting painted bounds.

Exporting and running normalize the canvas: the upper-left corner of the painted bounds becomes (0, 0), and the start markers, beach and cottages shift with it. Your editor coordinates never move. Unpainted gaps outside Map Size stay empty and impassable (`.` in `town.json`). Painting a distant island will not create a land bridge.

Drag a cottage in the 2D view. The default footprint is 10 × 8 with its doorstep four squares right and eight down from the top left. For a custom building the step is at `(Entrance X, Building Depth)`. Moving a cottage brings its interior and belongings with it, but leaves the garden and paths behind. [Resize a building, add a cottage or rearrange furniture](furnish.md). Changing the layout can invalidate a saved day.

If **F5** shows a layout message, read the coordinates, press **F8**, then erase the obstruction or move the marker. Messages from the game count squares from the upper-left of the painted bounds, while the Inspector keeps editor coordinates. Check both layers. Avoid blocking the doors, the two start markers or the last way through a fence. **Ctrl+Z** works in the editor even after saving. Saving an edit changes the starting map, not the state of a running game. For a longer experiment, keep a backup copy of `town.tscn` outside the game folder.

## Standalone simulation and development

`world/town.tscn` is the source. F5 reads it directly. For the separate .NET runner or a commit, run the following from the repository root after saving:

```powershell
& ./tools/run-godot.ps1 -Headless -ExtraArgument @('--import')
& ./tools/run-godot.ps1 -Headless -ExtraArgument @('--script', "$PWD/tools/export-town.gd")
dotnet run --project src/ContentCompiler
```

Alternatively `pwsh -File tools/verify-foundation.ps1` builds, imports, exports, validates and runs the full suite. `content/authored/town.json` is an **export** in normalized coordinates, not a second map to edit. Its `interiors` replace the base rooms from `rooms.json`. The compiler combines the result with `supplies.json` to produce `content/generated/world.json`. Commit both snapshots when they change alongside the scene. See the [repository map](repository-map.md) for the two loading paths.

Some regression tests drive precise routes on the starting map. Intentional changes to spawns, furniture, water or those routes can require updating the tests. A failing recorded walk doesn't necessarily mean your new map is invalid.
