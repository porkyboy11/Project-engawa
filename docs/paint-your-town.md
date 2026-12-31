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
| Ground | Grass, dirt path, sand, water, asphalt, wood decking | Only water blocks movement. Erasing returns to grass. Paint straight roads three squares wide for automatic kerbs and a dashed line. |
| Garden | Tree, fence, hydrangea, wild grass | Only the tree's base square and the fence block movement. Each square holds one garden brush, independent of its ground. Erase at the trunk or foot, not the leaves. |

**Fencing a garden:** Use the second Garden brush for every direction. Draw along a row, then straight up or down from the last square. Corners, ends, T-junctions and crossings appear automatically. Diagonally touching squares stay separate. Right-click one square to open a gap for a path; the neighbouring ends will cap themselves.

The brush layers store **what** you painted. The artwork above them is generated, so toggling a layer's eye isn't a way to erase its contents. Use the eraser. Keep the layer names, transforms and TileSets intact. The game uses square collision cells even where the shore looks curved. Water is impassable sea, **not** a decorative puddle.

## Moving things and making more space

Select the top **Town** node. The Inspector on the right exposes **Map Size**, **Blue Cottage**, **Red Cottage**, **Player Start** and **Aki Shore** in grid squares. X increases east, Y increases south, starting at (0, 0) in the upper left. Try changing Map Size X from 44 to 52 for a strip of new grass to the east. The sea and road won't extend themselves. Paint the new area. Keep strokes inside the map; a yellow warning on Town points out stray paint. Shrinking does not delete strokes: undo or enlarge again to recover them.

Each house has a 10 × 8 footprint starting at the specified top left. Its doorstep is four squares right and eight down from that point. Moving a cottage brings its interior and belongings with it, but leaves the garden and paths behind. There are still only two houses and a single floor. This version doesn't add or furnish buildings in the editor.

If **F5** shows a layout message, read the coordinates, press **F8**, then erase the obstruction or move the marker. Check both layers. Avoid blocking the doors, the two start markers or the last way through a fence. **Ctrl+Z** works in the editor even after saving. Saving an edit changes the starting map, not the state of a running game. For a longer experiment, keep a backup copy of `town.tscn` outside the game folder.

## Standalone simulation and development

`world/town.tscn` is the source. F5 reads it directly. For the separate .NET runner or a commit, run the following from the repository root after saving:

```powershell
& ./tools/run-godot.ps1 -Headless -ExtraArgument @('--import')
& ./tools/run-godot.ps1 -Headless -ExtraArgument @('--script', "$PWD/tools/export-town.gd")
dotnet run --project src/ContentCompiler
```

Alternatively `pwsh -File tools/verify-foundation.ps1` builds, imports, exports, validates and runs the full suite. `content/authored/town.json` is an **export**, not a second map to edit. The compiler combines it with the authored rooms and supplies into `content/generated/world.json`. Commit both snapshots with the scene. Some regression tests drive precise routes on the original starting map: intentional changes to spawns, furniture, water or those routes can require updating the tests. A failing recorded walk doesn't necessarily mean your new map is invalid.
