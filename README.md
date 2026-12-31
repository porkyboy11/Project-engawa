# Project Engawa

Project Engawa is a small technical prototype for a living contemporary Japanese coastal town. You inherit a cottage by the beach and live alongside twenty residents whose needs, commitments, possessions, knowledge and relationships continue without you.

**Status:** Milestone 2 kitchen prototype. Two furnished cottages, a road, a beach, two hands and a working tap. No residents, needs or saves yet. Read the [prototype plan](docs/Project-Engawa.md) and [art folder guide](docs/art-and-assets.md). The earlier [fantasy design brief](docs/design.md) remains for reference.

## Local setup

Use Godot 4.8 stable .NET, .NET SDK 10 and Git. Import `src/Game/project.godot`, build and press **F5**. The map is assembled at runtime; an empty 2D editor view is expected.

From the repository root, build, import, test and launch:

```powershell
pwsh -File tools/verify-foundation.ps1
pwsh -File tools/run-godot.ps1
```

The launcher looks for `ENGAWA_GODOT_PATH`, PATH or the default Windows installation. The verification script also runs the content compiler and standalone runner. The old health check remains a separate scene.

Walk north with **W** through the blue cottage entrance. Walk south past the fence to the beach. The red cottage is east along the road. **O** toggles observation (WASD or middle drag to pan, wheel to zoom); **Home** returns to your character. **Space** pauses; **1–4** change the calendar speed without speeding up walking. **Esc** opens key settings. Bindings save locally.

**WASD** moves freely, including between tile centres. Release to stop, or change direction immediately. Doors are automatic thresholds; tap **E** while standing just above or below a doorway for a short alignment assist. WASD cancels the assist. To experiment with pace, adjust **Movement → Walking Speed** on the sandbox root before running (default 4 tiles per second).

To preview another character, open `scenes/movement_sandbox.tscn`, select the root node and set **Character Preview → Player Appearance** in the Inspector before running. **1–10** select [optional local sheets](docs/art-and-assets.md#local-character-preview); **0** or a missing sheet uses the original traveller. No download is needed to play.

## Try the kitchen

1. Walk north into the blue cottage and stop beside the table. Press **E**, or click the table with either mouse button. Choose **Take Blue cup**. The table menu uses a free hand automatically.
2. Walk to the little sink along the back wall. Press **E** and fill the cup. Leave one hand free to turn the tap or open the cupboard.
3. Return to the table for the coral mug. Click the hand holding the blue cup (or press **Q** for left, **R** for right). Drink once, then pour twice: 250 ml minus 50 ml leaves 200 ml, but the mug only fits 180 ml. The blue cup should keep 20 ml, even after you put it down and pick it up again.
4. Try eating a rice ball or wearing the straw hat from the cupboard under the sink. Hands and worn items appear in the HUD, not as layers on the character yet. The hand menus also let you choose which hand to use for pickup.

Walking or **Esc** dismisses the action menu. Item actions are immediate, unavailable during pause or observation, and reset when you restart. A full surface or occupied hand won't silently displace an item. Table and cupboard slots are assigned first-free.

### Authoring supplies

Edit [supplies.json](src/Game/content/authored/supplies.json) alongside [rooms.json](src/Game/content/authored/rooms.json), then run `dotnet run --project src/ContentCompiler` from the repository root. Don't edit `content/generated/world.json` by hand.

- **definitions** give reusable items a name, an `art` filename stem in `assets/original/seaside/`, and capabilities: `capacityMl` for water, `edible`, or `wear` (`Head`, `Torso`, `Outerwear`, `Feet`).
- **fixtures** reference existing furniture by `roomId` and `objectId`. Assign `surfaceSlots` or `storageSlots` (up to four of each) or a `tap`.
- **items** are individual instances with unique IDs and an optional owner. Choose a fixture and zero-based `slot`; set `stored: true` for a cupboard rather than a surface. Moving an item doesn't change its owner. There is no theft or payment system yet.

## Working conventions

- Keep `main` usable. Make small, focused commits; use short-lived branches for larger changes.
- Commit source art, scenes, resources and Godot-generated `.uid` sidecars with their associated files. Move assets in Godot's FileSystem dock to preserve references. Keep generated `.godot/`, `bin/`, `obj/` and builds out of Git.
- Use `snake_case` file names for content and scenes; use normal C# naming for types and members. Keep editable content separate from simulation rules and avoid relying on frame rate or the active map for world updates.
- Record assumptions alongside experiments. Before committing, run the relevant checks and `git diff --check`. Playtest changes that affect what the player sees or controls.
