# Place and furnish a cottage

Open `res://world/town.tscn` in Godot 4.8 .NET. Use **F8** to stop the game before editing. The two starting homes are **PlayerCottage** (blue) and **FamilyCottage** (red). Select one and tick **Preview Interior** in the Inspector to see the room, furniture footprints and interaction markers. The cutaway is only for editing; it does not remove the roof in play.

## Make a third house

1. Paint a clear, connected patch of dry ground. Allow **10 × 8 cells** plus a doorstep four cells right and eight down from the top-left corner. Leave a path to the road. For a test on the starting map, paint grass from `(44, 1)` to `(56, 11)` and place the new house at `(46, 2)`.
2. Select **Town**. Drag `res://world/cottage.tscn` from FileSystem onto **Town** as a direct child. Name it `HillHouse` and leave **Room Id** empty to get `hill_house`. Alternatively **Ctrl+D** a furnished house, then clear or change its explicit Room Id. Each house needs a unique ID.
3. Move the root in the 2D view. Positions snap to 32-pixel cells; `(46, 2)` is `(1472, 64)` pixels. Choose blue or red **Roof**, or supply **Facade Art** (176 × 160 pixels with matching door alignment). Don't rotate, skew or scale houses or furniture.
4. Tick **Preview Interior**. Select the cottage root each time you want to click an **Add** button. The tool selects the new child; drag it into place. **Ctrl+Z** undoes additions. To remove a piece, select its child in the Scene tree and delete it.
5. Check the warnings below. Untick **Preview Interior**, save with **Ctrl+S**, then **F5** and walk inside. The new house does not automatically get residents or supplies.

## Furniture and reach

The room has an **8 × 6** floor inside the walls. The first floor square is one square in from the top left. Leave the inner entrance at room cell `(3, 5)` clear.

| Add button | Footprint | Use |
| --- | --- | --- |
| Bed | 2 × 3 | Aki's bed; player rest in the player's cottage |
| Futon | 2 × 2 | Mio's bed; also usable in the player's cottage |
| Table | 2 × 2 | Four surface slots by default |
| Kitchen Sink | 1 × 1 | Tap and cupboard, four storage slots by default |
| Pot | 1 × 1 | Decoration with a solid footprint |

The circle marks where a resident stands. Gold is automatic; blue is a custom **Interaction Offset** relative to the furniture's top-left cell. `(-1, 0)` means immediately left; `(-1, -1)` means automatic. Orange means the requested square was unavailable and the tool chose another one. Leave a free adjacent square for every object and a route to it from the entrance.

A red outline means the piece is out of bounds, overlaps an earlier piece, or has no usable marker. The child stays in the scene, but play/export will reject the layout until you fix it. Check the yellow warning icon on the cottage. **Load Player Interior**, **Load Neighbour Interior** and **Clear Furniture** replace the current contents; use undo if needed.

## Keep identities stable

- Keep `engawa_cottage_kitchen` and `next_door` and their stocked `table` and `kitchen_sink` IDs. Keep `bed` and `futon` in `next_door`. The family relies on these specific objects, not whichever bed happens to be nearest.
- Generated IDs include `table`, `table_2`, `kitchen_sink`, `kitchen_sink_2` and so on. An explicit custom name gets the type prefix if missing. IDs follow names and the order of duplicates, not positions. Give important fixtures stable names before adding supplies.
- The scene is authoritative. [Export and compile](paint-your-town.md#standalone-simulation-and-development) before using the standalone runner. `town.json` includes `interiors`; you do not need to copy the furniture into `rooms.json`. Portable goods come from `supplies.json`.
- Moving a house moves its room and belongings, not its garden. Changes to simulation content can invalidate a saved day. Keep a copy of the original scene if you want to return to it.
