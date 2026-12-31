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
| Ground | Grass, dirt path, sand, water, asphalt, wood decking | Water blocks movement. Erasing restores grass inside Map Size, empty space outside unless Garden is painted. Paint straight roads three squares wide for automatic kerbs and a dashed line. |
| Garden | Tree, fence, hydrangea, wild grass | Only the tree's base square and the fence block movement. Each square holds one garden brush, independent of its ground. Erase at the trunk or foot, not the leaves. |
| Ornaments | Small trees, flowers, grasses, stones and garden details | Decorative only. These can overlap Garden without replacing it. They do not extend the map or change collision. |
| LocaleArt → Surfaces, Scenery, Details | [Floor finishes and scenery palettes](art-and-assets.md#locale-tilesets) | Decorative only. Paint over playable ground, not instead of it. A painted table has no slots; a painted house has no room. |

**Fencing a garden:** Use the second Garden brush for every direction. Draw along a row, then straight up or down from the last square. Corners, ends, T-junctions and crossings appear automatically. Diagonally touching squares stay separate. Right-click one square to open a gap for a path; the neighbouring ends will cap themselves.

The brush layers store **what** you painted. The artwork above them is generated, so toggling a layer's eye isn't a way to erase its contents. Use the eraser. Keep the layer names, transforms and TileSets intact. The game uses square collision cells even where the shore looks curved. Water is impassable sea, **not** a decorative puddle.

## Moving things and making more space

Select **Town** to edit **Map Size**, **Player Start** and **Aki Shore** in grid squares. Leave a free square beside Aki for Mio. X increases east, Y increases south from (0, 0). **Map Size** is the guaranteed grass rectangle. Try changing X from 44 to 52 for a strip of new grass to the east. The sea and road won't extend themselves.

You can also paint outside Map Size, including negative X or Y (up and left of the upper-left corner). The canvas grows automatically to include every painted Ground or Garden cell. Unpainted space outside Map Size is empty canvas, not grass: paint a Ground tile, or only a Garden tile (it gets grass underneath), and the map extends to hold it. Fences connect across the old Map Size border too. Shrinking Map Size only removes that guaranteed grass; strokes outside it stay painted and keep the map large, so erase them (or undo) to shrink further.

The whole canvas can span at most **512 × 512 tiles**, including Map Size. If strokes stretch wider or taller than that, Town shows a yellow warning and the game or export refuses until you erase or move the farthest paint. Markers and houses must sit inside the resulting painted bounds.

Exporting and running normalize the canvas: the upper-left corner of the painted bounds becomes (0, 0), and the start markers, beach and cottages shift with it. Your editor coordinates never move. Unpainted gaps outside Map Size stay empty and impassable (`.` in `town.json`). Painting a distant island will not create a land bridge.

Drag **PlayerCottage** or **FamilyCottage** in the 2D view. Each house has a 10 × 8 footprint with its doorstep four squares right and eight down from the top left. Moving a cottage brings its interior and belongings with it, but leaves the garden and paths behind. [Add a cottage or rearrange the furniture](furnish.md). Changing the layout can invalidate a saved day.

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
