# Project Engawa

Project Engawa is a small technical prototype for a living contemporary Japanese coastal town. You inherit a cottage by the beach and live alongside twenty residents whose needs, commitments, possessions, knowledge and relationships continue without you.

**Status:** Milestone 3.5A. [Paint your own coastline and garden in Godot](docs/paint-your-town.md). Two furnished cottages, working kitchens and one autonomous neighbour, Aki. Hunger and thirst are active; saves and the rest of the town are still to come. Read the [prototype plan](docs/Project-Engawa.md) and [art folder guide](docs/art-and-assets.md). The earlier [fantasy design brief](docs/design.md) remains for reference.

## Local setup

Use Godot 4.8 stable .NET, .NET SDK 10 and Git. Import `src/Game/project.godot`, build, double-click `world/town.tscn` in FileSystem and press **F5**. Edit that scene directly, not its instance under `movement_sandbox.tscn`. **F6** runs only the open scene, so it won't load the player or the simulation when editing the town.

From the repository root, build, import, test and launch:

```powershell
pwsh -File tools/verify-foundation.ps1
pwsh -File tools/run-godot.ps1
```

The launcher looks for `ENGAWA_GODOT_PATH`, PATH or the default Windows installation. The verification script also runs the content compiler and standalone runner. The old health check remains a separate scene.

Walk north with **W** through the blue cottage entrance. Walk south past the fence to the beach. The red cottage is east along the road. **O** toggles observation (WASD or middle drag to pan, wheel to zoom); **Home** returns to your character. **Space** pauses; **1–4** change the calendar speed without speeding up walking. **Esc** opens key settings. Bindings save locally.

**WASD** moves freely, including between tile centres. Release to stop, or change direction immediately. Doors are automatic thresholds; tap **E** while standing just above or below a doorway for a short alignment assist. WASD cancels the assist. To experiment with pace, adjust **Movement → Walking Speed** on the sandbox root before running (default 4 tiles per second).

To preview another character, open `scenes/movement_sandbox.tscn`, select the root node and set **Character Preview → Player Appearance** in the Inspector before running. **1–10** select [optional local sheets](docs/art-and-assets.md#local-character-preview); **0** or a missing sheet uses the original traveller. No download is needed to play.

## Aki and the missing mug

Press **O**, then click **Follow Aki** or click Aki on the beach below the red cottage. The inspector is a developer view: it compares Aki's belief about the coral mug with its actual location. Drag or use WASD to release follow; **Home** restores the player camera. **Space** pauses both people. Higher speeds accelerate Aki and the calendar, not your walking controls.

1. For a normal morning, watch at 2× or 4×. Starting at 08:00, Aki gets thirsty at about 08:12 and hungry around 08:30. Aki searches the home table, uses the sink, drinks, puts the cup back and returns to the shore.
2. Restart at 1×. You have about 31 real seconds before Aki sets off. Walk east along the road and into the red cottage. Take the coral mug from the table and step clear. Press **O** and follow. Aki still expects it at home until inspecting the table. Watch for the question and the cupboard search. Slow down to 1× to see the reaction.
3. For a harder test, also take the spare blue cup from the cupboard under the red cottage sink. Aki defers an unsuccessful search for an hour of game time rather than checking every frame. Try returning a cup before the next search. Run `dotnet run --project src/SimulationRunner` to compare the three six-hour scenarios without Godot.

Perception here means deliberate, in-reach inspections, not continuous vision or recognising who took an item. Aki only searches home. People can pass one another after a brief yield if a path is blocked. The character preview setting **Neighbour Appearance** defaults to 4, with a teal-shirted original fallback when local sheets are absent.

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
