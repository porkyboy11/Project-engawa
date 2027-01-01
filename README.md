# Project Engawa

Project Engawa is a life-simulation prototype set in a contemporary Japanese coastal town. You inherit a cottage by the beach. Aki and his daughter Mio live next door; Hana and her grandmother Sachi share another cottage farther east. Twenty residents are the longer-term goal.

**Milestone 5.4 · Authorable households and family ties.** The reference town has four residents with separate memories across two households. Use [Build & Buy](docs/furnish.md) to furnish homes, add residents and set up [family ties](docs/population-and-families.md). Residents can visit authored destinations, but shops don't trade yet. Next up is a separate twenty-resident simulation test.

- **[Master design & technical document](docs/Project-Engawa.md)** — the vision, design decisions, current build, limits and acceptance checks for what comes next.
- **[Repository map](docs/repository-map.md)** — where to start, which files to edit, what gets generated and how to verify a change.
- **Make something:** [paint the coast](docs/paint-your-town.md) · [furnish a cottage](docs/furnish.md) · [browse the art palettes](docs/art-and-assets.md#locale-tilesets) · [set up local audio](docs/audio.md).

## Local setup

Use Godot 4.8 stable .NET, .NET SDK 10 and Git. Import `src/Game/project.godot`, build, double-click `world/town.tscn` in FileSystem and press **F5**. Edit that scene directly, not its instance under `movement_sandbox.tscn`. **F6** runs only the open scene, so it won't load the player or the simulation when editing the town.

From the repository root, build locally, verify in a disposable checkout, then launch:

```powershell
dotnet build ProjectEngawa.sln
pwsh -File tools/verify-reference.ps1 -CheckIsland
pwsh -File tools/run-godot.ps1
```

The launcher looks for `ENGAWA_GODOT_PATH`, PATH or the default Windows installation. Set `ENGAWA_GODOT_PATH` to the Godot .NET executable for integration tests on a nonstandard installation. `verify-reference.ps1` uses the original town from commit `29731d6` and a fixed two-room test house. It needs a Git checkout containing that commit. `-CheckIsland` also imports and launches a copy of your saved town. The separate `verify-foundation.ps1` **exports the current scene and rewrites tracked snapshots**; use it only when intentionally rebuilding them. The original sprites are included; a fresh checkout is silent without the optional recordings.

Walk north with **W** through the blue cottage entrance. Walk south past the fence to the beach. The red cottage is east along the road; Hana and Sachi's farmhouse-fronted cottage is farther east and north. **O** toggles observation (WASD or middle drag to pan, wheel to zoom); **Home** returns to your character. Cycle through the four residents in the inspector. **Space** pauses; **1–4** change the calendar speed without speeding up walking. **Esc** opens key settings. Bindings save locally.

**WASD** moves freely, including between tile centres. Release to stop, or change direction immediately. Doors are automatic thresholds; tap **E** while standing just above or below a doorway for a short alignment assist. WASD cancels the assist. To experiment with pace, adjust **Movement → Walking Speed** on the sandbox root before running (default 4 tiles per second).

To preview another character, open `scenes/movement_sandbox.tscn`, select the root node and set **Character Preview → Player Appearance** in the Inspector before running. **1–10** select [optional local sheets](docs/art-and-assets.md#local-character-preview); **0** or a missing sheet uses the original traveller. No download is needed to play.

## Spend a morning with the family

- Press **O**, **Follow Aki**, then **4** for 8×. On an undisturbed morning, watch around **08:42**: Aki takes Mio home through the gates. Switch to Mio in the inspector to compare their plans and memories. Watch a little longer to see Aki fetch his tide almanac. It is a real object: if you take it, he can't read it.
- Walk up to either neighbour and click them or use **Talk**. Conversation pauses time. Try **Hold hands** when both of you have a spare hand and the other person is free. **Let go** ends the walk; a tired, hungry or thirsty companion can also leave. To ask about borrowing the coral mug, bring it to Aki, then put it back on his table when you're done.
- Stand on sand to watch the tide, hold the almanac to read it, or stand at the bedside marker in the blue cottage to sleep. Walking ends the activity. The weather selector previews **Clear**, **Rain** and **Mist**. **Auto** includes morning mist, an afternoon shower and drying road puddles. The weather is cosmetic.
- **Save** writes the current local slot (`user://household-v2.json`, with the previous v2 save kept as `.bak`). The 4.0 `household-v1.json` is **not overwritten**, but it cannot load into the changed town; keep its original world snapshot if you want to revisit it. **Load** replaces the current session only after validation. A new run starts a fresh morning until you load. Keep the same layout, supplies and walking speed to resume a save. Mixer and control settings are independent.

### Visit the second household

From the road, head east past the red cottage, then north to the farmhouse-fronted home. Hana and Sachi use their own cups, food and sleeping places, and do not learn about Aki's missing mug just because you looked at it. Press **O** to observe either resident, or speak to them in person near the shore. Sachi is recorded as Hana's grandmother. Their family tie can shape their conversations without sharing memories or granting access to each other's belongings. Both can accept a walk if awake, available and able to spare a hand.

## Aki and the missing mug

Press **O**, then click **Follow Aki** or click Aki on the beach below the red cottage. The inspector compares Aki's belief about the coral mug with its actual location. Drag or use WASD to release follow; **Home** restores the player camera. **Space** pauses everyone. Higher speeds accelerate the residents and calendar, not your walking controls.

1. For a normal morning, watch at 2× or 4×. Starting at 08:00, Aki gets thirsty at about 08:12 and hungry around 08:30. Aki searches the home table, uses the sink, drinks, puts the cup back and returns to the shore.
2. Restart at 1×. You have about 31 real seconds before Aki sets off. Walk east along the road and into the red cottage. Take the coral mug from the table and step clear. Press **O** and follow. Aki still expects it at home until inspecting the table. Watch for the question and the cupboard search. Slow down to 1× to see the reaction.
3. For a harder test, also take the spare blue cup from the cupboard under the red cottage sink. Aki defers an unsuccessful search for an hour of game time rather than checking every frame. Try returning a cup before the next search. Run `dotnet run --project src/SimulationRunner` to compare the three six-hour scenarios without Godot.

Perception here means deliberate, in-reach inspections, not continuous vision or recognising who took an item. Aki only searches home. People can pass one another after a brief yield if a path is blocked. The character preview setting **Neighbour Appearance** defaults to 4, with a teal-shirted original fallback when local sheets are absent.

## Try the kitchen

1. Walk north into the blue cottage and stop beside the table. Press **E**, or click the table with either mouse button. Choose **Take Blue cup**. The table menu uses a free hand automatically.
2. Walk to the little sink along the back wall. Press **E** and fill the cup. Leave one hand free to turn the tap or open the cupboard.
3. Return to the table for the coral mug. Click the hand holding the blue cup (or press **Q** for left, **R** for right). Drink once, then pour twice: 250 ml minus 50 ml leaves 200 ml, but the mug only fits 180 ml. The blue cup should keep 20 ml, even after you put it down and pick it up again.
4. Try eating a rice ball or wearing the straw hat from the cupboard under the sink. Hands and worn items appear in the HUD, not as layers on the character yet. The hand menus also let you choose which hand to use for pickup.

Walking or **Esc** dismisses the action menu. Item actions are immediate and unavailable during pause or observation. A full surface or occupied hand won't silently displace an item. Table and cupboard slots are assigned first-free. Save before quitting and use **Load** to resume.

### Authoring supplies

Edit [supplies.json](src/Game/content/authored/supplies.json) for portable items. Edit furniture in `world/town.tscn`. Run `pwsh -File tools/verify-foundation.ps1` to export the saved scene and compile supplies. Don't edit `content/generated/world.json` by hand.

- **definitions** give reusable items a name, an `art` filename stem in `assets/original/seaside/`, and capabilities: `capacityMl` for water, `edible`, or `wear` (`Head`, `Torso`, `Outerwear`, `Feet`).
- **fixtures** reference existing furniture by `roomId` and `objectId`. Assign up to four surface slots, up to 48 storage slots, or a tap. An item seed with `count` greater than one expands to individual IDs in consecutive slots, not a stack in a hand.
- **items** are individual instances with unique IDs and an optional owner. Choose a fixture and zero-based `slot`; set `stored: true` for a cupboard rather than a surface. Moving an item doesn't change its owner. There is no theft or payment system yet.

## Working conventions

- Keep `main` usable. Make small, focused commits; use short-lived branches for larger changes.
- Commit source art, scenes, resources and Godot-generated `.uid` sidecars with their associated files. Move assets in Godot's FileSystem dock to preserve references. Keep generated `.godot/`, `bin/`, `obj/` and builds out of Git.
- Use `snake_case` file names for content and scenes; use normal C# naming for types and members. Keep editable content separate from simulation rules and avoid relying on frame rate or the active map for world updates.
- Record assumptions alongside experiments. Before committing, run the relevant checks and `git diff --check`. Playtest changes that affect what the player sees or controls.
