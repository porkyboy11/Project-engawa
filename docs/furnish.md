# Place and furnish a cottage

Open `res://world/town.tscn` in Godot 4.8 .NET. Use **F8** to stop the game before editing. The three starting homes are **PlayerCottage** (blue), **FamilyCottage** (red) and **ThirdCottage** (farmhouse). Select one and tick **Preview Interior** in the Inspector to see the room, furniture footprints and interaction markers. The cutaway is only for editing; it does not remove the roof in play.

## Furnish with the mouse

![Engawa Build & Buy panel in Godot with Bench selected](images/build-and-buy.png)

Open the **Engawa Build & Buy** bottom panel in Town's 2D view and switch on **Furnish**. If the panel isn't visible after reopening the project, check **Project → Project Settings → Plugins** for **Engawa Build & Buy**. Turn Furnish off or close the panel to go back to painting terrain.

1. Pick a thumbnail or search by name or category. Hover over a house to see the floor. Click to place an object. **Shift-click** repeats it; **Shift-drag** paints several in one undoable stroke.
2. Press **R** to rotate. Enable **Footprints** and **Access** to check occupied squares and approaches. Green is clear. Yellow means you can place it but access may suffer. Red marks an impossible placement such as water, overlapping furniture or a wall crossing.
3. **Right-click** or **Esc** cancels. In **Inspect**, select a piece, then double-click or press **M** to move it. **I** samples a template and facing. **Ctrl+D** makes a copy, **Delete** removes it, **Ctrl+Z** undoes a change, and **Ctrl+Shift+Z** redoes it.
4. To try a public water source, choose **Fountain** and place it on land beside a path. Stand at the approach with a cup in hand and press **E** to fill it. A **Kitchen Sink** outside also provides a cupboard. Decorative painted basins and benches are still scenery.

Inside a house, the object moves with the building. Outside, it belongs directly to Town. Moving a piece preserves its ID; if the receiving area already uses that ID the move is refused. Required household fixtures and assigned beds are protected. Changing an inherited item's properties keeps the preset link; **moving an inherited piece out of its house or deleting it makes that house local**. Undo restores the link. Moving a piece within the house doesn't require this conversion.

The saved game still checks the original world layout. Stable object IDs don't migrate a saved day across layout edits. Keep the matching scene if you need to resume that day.

## Make another house

**Start furnished:** drag `res://world/presets/seaside_house.tscn` directly onto **Town**. This plaster-fronted house has a kitchen and sleeping area divided by shoji screens. The preview is on by default. Right-click the instance and enable **Editable Children** to adjust existing pieces, or use **Make Local** on a copy to restructure it independently. Rename each copy for a unique automatic room ID. For a blank house, follow the steps below.

![Furnished house with an opening in the wall between the kitchen and sleeping area](images/seaside-house.png)

1. Paint a clear, connected patch of dry ground. Allow **10 × 8 cells** plus a doorstep four cells right and eight down from the top-left corner. Leave a path to the road. For a test on the starting map, paint grass from `(44, 12)` to `(56, 20)` and place the new house at `(46, 12)`, south of the farmhouse.
2. Select **Town**. Drag `res://world/cottage.tscn` from FileSystem onto **Town** as a direct child. Name it `HillHouse` and leave **Room Id** empty to get `hill_house`. Alternatively **Ctrl+D** a furnished house, then clear or change its explicit Room Id. Each house needs a unique ID.
3. Move the root in the 2D view. Positions snap to 32-pixel cells; `(46, 12)` is `(1472, 384)` pixels. Choose blue or red **Roof**, or supply **Facade Art** (176 × 160 pixels with matching door alignment). Keep Node2D rotation, skew and scale at their defaults. Use furniture facing to turn an object.
4. Tick **Preview Interior**. Select the cottage root each time you want to click an **Add** button. The tool selects the new child; drag it into place. **Ctrl+Z** undoes additions. To remove a piece, select its child in the Scene tree and delete it.
5. Check the warnings below. Untick **Preview Interior**, save with **Ctrl+S**, then **F5** and walk inside. The new house does not automatically get residents or supplies.

## Mix a roof and a frontage

Select the **house root**, not a wall or a roof in a decorative palette. Turn off **Preview Interior**, then enable **Use Facade Kit**. Choose **Roof Style** and **Front Style** independently. Turn the kit off to restore the previous **Facade Art** or standard roof. Changing these finishes does not move the entrance or change collision.

![Three roof colours and three fronts on the harbour cottage shell](images/facade-kit.png)

### Resize a building and place its entrance

**Building Width** (6–24) and **Building Depth** (6–20) include the outer walls. A 14 × 10 building has a 12 × 8 room. **Entrance X** counts from zero at the left edge of the south wall; choose 1 through width minus 2. If you set it to 9 on that building, keep the outside step `(9, 10)` clear relative to the building origin, and leave `(8, 7)` empty on the interior grid. Resizing keeps furniture in its original local cells. Move any pieces flagged outside the new floor before playing.

Open **Window Columns** and **Solid Columns** to override individual front bays using the same numbers as Entrance X. For example, try windows at `2` and `6`, solid panels at `3` and `5`. The entrance wins conflicts, then solid panels. Custom dimensions, door positions or overrides use native modular artwork instead of stretching **Facade Art**. Return to 10 × 8, Entrance X 4 and empty overrides to use a fixed facade again.

![Examples of modular buildings, including narrow and deep footprints](images/modular-exteriors.png)

**Floor Style** and **Wall Style** change the interior independently. The default size, door and finishes retain the original rug interior. **Building Name** and **Purpose** describe the location; selecting supermarket or bar does not create a functioning business, staff or stock.

![Wood, tatami and dark wood with three wall finishes](images/modular-interiors.png)

## Furniture and reach

The default room has an **8 × 6** floor inside the walls. The first floor square is one square in from the top left. Keep the inner entrance clear: `(Entrance X − 1, Building Depth − 3)`, or `(3, 5)` on a default cottage.

For a simple divider, select the house, click **Add Partition**, then move the segment into place. Repeat along a row or column, leaving at least one empty square to walk through. The preset uses column `4` with a gap at `(4, 3)`. Diagonally touching corners do not form a doorway. Sealing a room stops people walking into it. These spaces share one roof, one floor and one house ID.

| Add button | Footprint | Use |
| --- | --- | --- |
| Bed | 2 × 3 | Aki's bed; player rest in the player's cottage |
| Futon | 2 × 2 | Mio's bed; also usable in the player's cottage |
| Table | 2 × 2 | Four surface slots by default |
| Kitchen Sink | 1 × 1 | Tap and cupboard, four storage slots by default |
| Pot | 1 × 1 | Decoration with a solid footprint |
| Partition | 1 × 1 | Solid interior wall segment. Leave a gap for a doorway. No interaction marker needed. |
| Chair | 1 × 1 | One seat |
| Bench | 2 × 1 | One seat; the separate painted street bench remains decorative |
| Counter | 2 × 1 | Four surface slots |
| Cupboard | 1 × 1 | Twelve storage slots; no tap |
| Wardrobe | 2 × 1 | Eight storage slots; not restricted to clothing |
| Fountain | 1 × 1 | Fresh water for a held vessel, no cupboard |

![Furniture illustration showing a wardrobe, cupboard, counter, chair and bench](images/functional-furniture.png)

Stand on a chair or bench's interaction marker to **Sit down**, or hold the almanac to **Sit and read**. Walking stands you up. Residents can choose seats at home and check occupancy when they arrive. Use **E** near a counter to set down a held item, or beside a cupboard or wardrobe to open it and store things. These don't replace a resident's required home table and kitchen sink.

The circle marks where a resident stands. Gold is automatic; blue is a custom **Interaction Offset** relative to the furniture's top-left cell. `(-1, 0)` means immediately left; `(-1, -1)` means automatic. Orange means the requested square was unavailable and the tool chose another one. Leave a free adjacent square for every object except partitions and a route to it from the entrance.

An overlap or a footprint crossing an exterior wall needs fixing before play. A blocked approach is different: the object stays in the room and may be unusable. Check the warning icon on the cottage to see why. **Load Player Interior**, **Load Neighbour Interior** and **Clear Furniture** replace the current contents; use undo if needed.

## Move in a household

**Shortcut: [Autocomplete resident](#autocomplete-a-resident)** can create an entry from just a name or suggest a whole neighbour. To fill in the fields yourself:

1. Select an **extra cottage** directly under Town. The original three homes keep their existing residents. Start with the furnished preset above, or include `table`, `kitchen_sink` and a separate bed or futon per person. Leave a clear bedside square for each arrival.
2. In **Household (extra cottages)** set **Starting Food** (0–36; zero means an empty pantry). Try 18 for two residents for a few days. Expand **Residents**, add an element, choose **New ResidentSpec** if empty and expand it.
3. Try `yui` as **Resident ID**, `Yui` as **Display Name**, `bed` as **Bed ID**, and `garden` as **Interest**. Add another with `taro`, `Taro`, `futon`, `shore`. Appearance 0 uses original art; 1–10 can use optional local sheets with built-in shirt colours as fallback. Larger hunger and thirst numbers mean a more urgent need.
4. Fix yellow warnings before saving. IDs start with a lowercase letter and use lowercase letters, digits and underscores. Duplicate and reserved IDs get temporary suffixes in the export; give copies explicit, unique IDs so changing scene order cannot change identity. Display names can repeat.
5. **Ctrl+S**, then **F5**. Press **O** and cycle past Sachi to find your new neighbours. Each starts beside their own bed with a cup on the table. The first resident owns the food; everyone assigned to that home can use it. Changes to occupants and supplies change save compatibility. No occupations or kinship are inferred.

### Autocomplete a resident

With the Engawa editor plugin enabled, select an extra furnished cottage under **Town**. In the Inspector, expand **Household (extra cottages)** and click **Autocomplete resident…** above Residents. No need to add a blank slot first.

![Godot resident suggestion dialog](images/resident-autocomplete.png)

- Pick **+ New resident** or an existing entry. An unfinished entry is selected first if there is one. Enter a name, or leave it blank for a suggestion. The preview finds a unique ID and an unassigned bed or futon in this cottage. It doesn't add furniture or food.
- Choose **Child**, **Teen**, **Adult** or **Elder** for a new resident. Tick **Suggest age** if you want an age from that stage. For an existing resident, change stage in their ResidentSpec instead; autocomplete protects their current stage and any age you already wrote.
- For a new entry the four detail boxes start ticked. Untick to use the normal defaults. For an existing ResidentSpec they start unticked, even if you've kept the defaults. Tick only the details you want to replace. Existing names, IDs and bed choices are protected. Correct invalid or duplicate assignments in Residents first.
- **Another suggestion** changes the suggested details, not the scene. **Apply** writes the preview as an ordinary editable ResidentSpec. **Cancel** discards it. **Ctrl+Z** undoes a move-in or edit in one step. Set **Starting Food** separately, then save the scene. As with editing Residents by hand, roster changes can make an old saved day incompatible.

### Residents and family ties

[Family editor example](images/family-editor.png) · [In-game inspector example](images/family-inspector.png) (disposable test family)

For each ResidentSpec, **Life Stage** sets the routine. **Age** is optional (0 means unspecified); time passing does not change it. **Occupation** is a description, not a shift, wage or workplace. The stage and age are independent of whether someone is another person's child. You can have an adult daughter and an elderly parent.

**Vary Leisure** and **Vary Needs** opt this resident into repeatable variations using Town's **Population Seed**. Leave them off for fixed details. A seeded start isn't another press of the editor's autocomplete button: it keeps IDs, chosen interests, names, homes, occupations, appearance, family ties and beds. A change to the seed is a world change, not a way to reroll a saved day.

Select **Town → Population** in the Inspector to connect two residents. Choose **From**, **Link** and **To**, check the reverse wording, then **Add tie**. **Parent**, **Grandparent**, **Sibling**, **Partner** and **Caregiver** are direct facts. Enter a relationship only once; the other end is automatic. Pick by home and ID when names repeat. Don't use a temporary ID suffix from a duplicated cottage. Give each resident a unique permanent ID before making links. The original four keep their existing connections. Use **Remove** to delete an authored link; Ctrl+Z reverses the edit.

Scroll through **Resident census** to check home membership, spare beds and food. The player isn't counted. Pantry estimates use three meals per person per day, not a guarantee or automatic restock. In play press **O** and cycle through the inspector to see how the two people describe the link from opposite sides.

**Example:** For an aunt raising a niece, create an adult and a child in the same cottage. Give the adult a **Caregiver** link to the child. Don't add a parent link. They can chat and, if they meet by the shore with free hands and no urgent needs, walk home together. The game won't invent missing relatives. An adult can also be both parent and caregiver; add each role explicitly. Relatives living apart can recognise each other at public meeting points but won't automatically use each other's supplies.

## Keep identities stable

- Keep `engawa_cottage_kitchen`, `next_door` and `third_cottage` and their stocked `table` and `kitchen_sink` IDs. Keep `bed` and `futon` in both resident homes. Each resident relies on a specific object, not whichever bed happens to be nearest.
- Generated IDs include `table`, `table_2`, `kitchen_sink`, `kitchen_sink_2` and so on. An explicit custom name gets the type prefix if missing. IDs follow names and the order of duplicates, not positions. Give important fixtures stable names before adding supplies.
- The scene is authoritative. [Export and compile](paint-your-town.md#standalone-simulation-and-development) before using the standalone runner. `town.json` includes `interiors`; you do not need to copy the furniture into `rooms.json`. Portable goods come from `supplies.json`.
- Moving a house moves its room and belongings, not its garden. Changes to simulation content can invalidate a saved day. Keep a copy of the original scene if you want to return to it.
