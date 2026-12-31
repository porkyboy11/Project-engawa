# Project Engawa — prototype action plan

**Baseline:** 2026-12-31 · Draft 0.5 · Milestone 4.0 living household; no full town yet.

This is the current prototype brief. The [earlier timber-route idea](design.md) and its experiment concern a possible future medieval fantasy game, not the first playable milestone. Keep them for reference. The working title is **Project Engawa**; the town name is undecided.

**Current work:** [Spend a morning with the family](../README.md#spend-a-morning-with-the-family), [paint the coast](paint-your-town.md), [furnish a house](furnish.md) or [set up local audio](audio.md). See [Aki and the missing mug](../README.md#aki-and-the-missing-mug), the [kitchen walkthrough](../README.md#try-the-kitchen) and the [art folder guide](art-and-assets.md).

## 1. What we are testing

You inherit a furnished cottage by the beach in a small contemporary Japanese town. You arrive with little money, basic clothes, no job and no established local relationships. The twenty residents already have homes, responsibilities and histories. Can you come to understand them by living alongside them? Can changing something physical, like moving a cup or buying the last loaf of bread, change someone's plans in a way you can understand?

The longer-term ambition is a fantasy life sim with a living economy, generated history, relationships, companions and construction. This town tests the foundations. It does not need to simulate a continent or establish the final setting.

### Design rules

- Residents live independently of the player. A job is a commitment to weigh, not a script that takes over a character.
- The player and residents use the same physical actions. Objects have a location, goods have quantities and acquiring something has consequences.
- Distinguish what happened, who witnessed it, what each person believes, and what the camera shows. People can be wrong.
- Relationships have context, direction and history. Make their effects discoverable through behaviour and dialogue, not just a score.
- Handcrafting a room or a new item that uses existing capabilities should not require writing code.
- **Scope:** the following gameplay decisions are the agreed direction. Engineering details, numerical tuning values and milestone sequencing are proposals to validate, not finished features.

## 2. Agreed prototype experience

### Town, player and camera

- Handcrafted, compact, contemporary rural Japanese coastal town. Include homes, a church, graveyard, supermarket, bar and beach. Give every building a usable interior on the same continuous map. Single storey; no door teleports or interior loading screens.
- Simple original three-quarter top-down pixel art. Prioritise readable actions and placement over polish. Shelves may use static graphics regardless of stock. Decorative foliage need not be interactive.
- Twenty NPCs **plus** the player. Handcraft households and occupations; generate personal details and coherent histories from a seed. Include children and family ties.
- Continuous eight-directional WASD movement. Stop, turn or reverse immediately, even mid-tile. Use a small foot collision box, wall sliding and normalised diagonals. The grid is for tracking items, placing furniture, possible future building and planning routes, not for locking people to tile centres. Mouse movement is a later option, not required now.
- Default camera follows the player. Observation mode supports free pan, zoom, selecting and following an NPC through buildings, and returning to the player. Keep a visible indicator of the current mode and follow target. Following does not grant control or transfer knowledge.
- Dollhouse visibility for the prototype. Keep roof and wall presentation independent of physical collision and sight so a more restrictive camera policy can be substituted later.
- Real time with pause, visible clock and speed controls. One game day lasts **60 real minutes at 1×**. Conversations pause the world. Opening and closing a conversation must preserve any existing pause or speed setting.

### Controls and clock

Proposed default map, editable in a basic settings panel. Store bindings per user, separate from saves. Detect conflicts, support cancel/reset and apply changes without restarting. Context menus should list valid actions or explain why an action is unavailable.

| Action | Default |
| --- | --- |
| Move / interact | WASD / E |
| Left / right hand | Q / R |
| Select / context menu | Left / right click |
| Character / journal | Tab / J |
| Pause / resume | Space |
| Speed 1× / 2× / 4× / 8× | 1 / 2 / 3 / 4 |
| Observation / return to player | O / Home |
| Zoom / free pan | Wheel / middle drag |
| Close or cancel | Escape |

Use named Godot InputMap actions feeding simulation commands. A future click-to-move controller can issue the same movement commands. Keep camera and settings responsive while world time is paused. Proposed clock display: weekday, date, time, pause state and selected speed, with clickable controls.

### Physical world

- No abstract personal inventory. Each person has a left and right hand, at most one held item per hand, plus head, torso, outerwear and footwear slots. Clothing can be equipped and removed. A held item cannot silently disappear when another is acquired.
- Handholding is a shared action between two people, occupying a hand on each side. Coordinate their movement. Either may release. A parent can hold a child's hand and carry an umbrella in the other.
- Cups can be picked up, put down, offered, filled, poured between, emptied and drunk from. Model liquid type and volume separately from container capacity. Water only at first, with unlimited usable taps at sinks and the bar. No fluid physics.
- Cupboards, refrigerators and shop shelving have actual contents accessible via an interface. Taking an item moves it into a free hand. Provide several placement positions on a tile or surface. A table should visibly hold multiple small items.
- Keep ownership separate from possession. A customer's hand can hold unpaid merchandise. Physical bags, furniture disassembly and dynamic stock artwork are future possibilities, not requirements.
- Define the hand rules explicitly: opening a door, operating a tap and opening a cupboard are one-handed actions in the first pass; simple proximity interactions may be hand-free. Yen is a balance, not a held object. A character may temporarily place a held item only on a valid surface, and must remember that location if they intend to retrieve it. If all valid slots are occupied, the action fails visibly and safely rather than deleting or teleporting the item.

### Inhabitants, work and money

- Five needs: hunger, thirst, sleep, fun and social contact. Residents physically seek and use food, water, beds, recreation and company. Do not consume distant goods or meet needs through inaccessible objects.
- Personal knowledge includes places and individual objects. Check likely locations when information is missing. Discovering an empty cupboard invalidates an expectation, notifies only relevant observers and does not reveal the missing object's new location.
- Employment commitments include days, start/end, workplace, responsibilities and breaks. Consider travel time, urgency, competing obligations and individual preferences. A worker may be late, take lunch, continue working or prioritise something else. Track attendance and wages.
- Use yen, personal balances, transfers, fixed prices, finite shop stock, checkout and pocket money. Allow a child to buy ice cream. External stock and funds enter through explicit events. No full regional economy yet.
- Social choices should reflect roles, past events and personal interpretations. Conversations and a personal journal should help players learn about residents without reading a developer database.
- When no plan can satisfy a need, residents must bound their search, remember the failed expectation, abandon or defer the goal and pursue another activity. They must not repeatedly inspect unchanged empty storage or acquire knowledge from reservations.

## 3. Proposed technical foundation

### Tools and project boundaries

Target Windows PC, **Godot 4.8 stable .NET** and **C# targeting .NET 10**. Use a standalone simulation library with no Godot dependency. Keep the initial implementation single-threaded and straightforward; introduce further optimisation only after profiling.

| Proposed path | Responsibility |
| --- | --- |
| `src/Simulation/` | Authoritative world state, clock, actions, navigation, needs, decisions, perception, history, money and saves |
| `src/Game/` | Godot project, tilemaps, editable content, sprites, camera, input, UI, audio and diagnostics |
| `src/SimulationRunner/` | Headless scenarios, fast-forwarding, replay and reports without a Godot process |
| `tests/Simulation.Tests/` | xUnit tests of rules, scenarios and regressions |
| `tests/Game.IntegrationTests/` | Godot startup, input, scene and visual checks |
| `docs/`, `tools/` | Design decisions, research notes, launch and diagnostic utilities |

At setup, reconcile the old root `project.godot` and README with the new layout. Avoid two competing game entry points. Use a solution, repository `global.json`, nullable checking and formatting rules. Pin SDK policy separately from runtime selection; `global.json` alone does not choose Godot's hosted runtime. Keep machine-specific paths out of tracked settings.

**Data flow:** author maps and definitions in Godot → run a small headless conversion/validation step → generate versioned, engine-independent JSON → load the same generated data in client and runner. Tile coordinates, footprints, interaction points and persistent object IDs have one authoritative source. Sprite offsets are visual-only. Player input and NPC decisions issue commands to the same action executor. The core validates and commits changes, emits events, and supplies read-only presentation state. Rendering and UI never independently award money, consume items or decide outcomes.

### Environment and navigation

- Trial values: 32×32 pixel tiles, roughly 32×48 character sprites, four initial facing sprites for eight movement directions, approximately 192×192 tiles and 12 buildings. Test at cottage scale before locking art or map dimensions.
- Use TileMapLayer for terrain and floors, reusable scenes/resources for rooms, doors, furniture and interactive objects. Separate roofs, occluders, visual layers and physical footprints. Sort sprites by their feet. Define interaction points, such as the space in front of the refrigerator.
- Build a core-owned grid from map data. Plan paths using eight-way A* with diagonal costs and corner constraints. Track static blockers, dynamic doors/furniture and temporary occupants separately. Handle waiting, yielding, replanning and contention. The headless runner must not depend on Godot navigation nodes.
- Persist continuous positions in tile units, independently of pixel rounding; floor each coordinate to find the occupied cell. A route can use tile waypoints without forcing movement to finish on them. Off-camera people still use the same world. Test invalid furniture layouts and blocked approaches during content validation.

### Time and state

- Trial rate: 20 logical ticks per real second at 1×, 72,000 per day, or 50 ticks per game minute. Derive calendar time from integers. Speed controls advance more ticks, not different rules. Avoid losing simulation time under load; cap catch-up work and measure achieved speed.
- Schedule decisions and commitments when due; update needs by elapsed time. Render independently. Preserve separate pause reasons for dialogue and manual pause. Use seeded random streams and stable ordering. Test replay before promising determinism.
- Keep immutable definitions separate from durable entity instances. Each physical object has exactly one location: ground, surface slot, container, hand or equipment slot. Reject cycles, capacity violations, double claims and invalid transfers. Keep individual identity where memory or ownership matters.
- Action definitions specify participants, preconditions, reach, duration, reserved resources, interruption policy, effects and observable events. Revalidate before committing, and clean up reservations on cancellation. A finite pour never transfers more than available supply or destination capacity.
- Long-term plans use believed facts. Reservations are short-lived, attached only to an imminent exclusive action, and never reveal an unavailable item to a remote character. A resident travelling to buy the last loaf continues until they plausibly observe the shortage.
- Use bounded search, retry backoff and alternative goals. Doorways support yielding, waiting and stepping aside; busy public buildings should use two-tile entrances. Paired handholding movement may pass single-file through a narrow door. Every reservation has expiry/cleanup and cannot permanently block navigation.

### Behaviour, knowledge and social life

1. Observe accessible surroundings and update personal knowledge. Walls, closed doors and opaque storage limit perception independently of the camera.
2. Weigh needs, personal preferences, travel, commitments and consequences. Retain an intention long enough to avoid switching endlessly between competing goals.
3. Plan a short sequence using **believed** facts and general knowledge, e.g. find cup → go to sink → fill → drink. Start with constrained plans rather than exhaustive search.
4. Execute through shared physical actions against actual world state. A failed expectation becomes an observation. Replan, wait or search a different likely location; avoid infinite retries.
5. Record relevant evidence: subject, believed fact, source, last confirmation and contradiction. Keep significant events for memories while bounding routine trace data. A person told a rumour knows the claim, not necessarily the truth.

The first autonomous resident must also communicate failure without requiring the developer inspector: a short hesitation, gaze toward the expected location, question mark/thought bubble or context line may be used, but it must be grounded in the resident's actual belief.

Keep structural ties, directed role evaluations, emotions, commitments and remembered events distinct. A sibling can be a trusted craftsperson and an unreliable borrower. Start with greetings, shared activities, offers, requests, shopping and work interactions. Let an authored conversation expose a consequence rather than force it. A journal distinguishes observations from hearsay.

Research anchors: *Comme il Faut 2* for contextual history; *The Ensemble Engine* for multi-person rules and separating motivations from state changes; *Versu* for overlapping practices, reactions and role evaluations; James Ryan's *Curating Simulated Storyworlds* for revealing relationships through play. Investigate Felt/story sifting before selecting any narrative-curation system.

### Persistence, diagnostics and version control

- Start with validated, versioned JSON snapshots. Preserve RNG state, clock, positions, active tasks, possessions, contents, placements, finances, commitments, knowledge, relationships and meaningful history. Save safely via temporary files and replacement, with rolling backups. Test continuation after reload, not just successful parsing.
- Provide separate player, observation and developer views. Developer inspectors should show goals, reasons, alternatives, failures, current plan, knowledge versus reality, object location, ownership and reservations. Add overlays for paths, interaction points, perception, room regions and obstacles.
- A local diagnostic bundle should eventually capture build version, seed, snapshot, recent commands/events, decisions, logs and a viewport image. Keep saves, personal settings and diagnostic reports out of Git. Turn reproduced bugs into regression tests.
- Git: small focused commits, verified `main`, short-lived branches for substantial work, milestone tags. Track source art and scene/resource metadata, ignore generated imports and builds. A private GitHub remote and CI are later opt-in steps; no publishing or account setup implied.

## 4. Milestones and acceptance checks

Each milestone is a proposed checkpoint. Verify the result before expanding scope.

### 0 — Engineering foundation

- [x] Reconcile earlier files without losing the timber experiment. Set up solution, SDK/runtime policy, Godot client, core, runner, tests and documented launch commands.
- [x] Configure Git exclusions, formatting, a headless content conversion/validation fixture and a minimal repeatable test fixture. Verify package restoration and record the first implementation baseline.
- **Pass:** a clean checkout builds, runs tests, validates one authored room with an object and interaction points, and launches a graphical client and headless runner using the same generated world data.

### 1 — A cottage by the sea

- [x] Build a beach, road, furnished cottage and neighbouring building with entrances, cutaways and collision. Add smooth eight-way movement, follow/free cameras, clock, speed controls and editable bindings.
- [x] Preview optional four-direction character sheets with distance-based walking and directional idle poses. Keep the original traveller available without external art.
- [x] Replace forced tile steps in the sandbox with responsive continuous walking, preserving grid collision and door interaction. Keep `TileWalker` separate for discrete movement experiments.
- **Later art direction:** male and female base dolls with clothing drawn over the body, sharing a foot pivot and pose timing. Flattened sheets are temporary. Character generation and any authoring tool are deferred.
- **Pass:** walk from bed to beach to another interior without a load or crossing a wall. Confirm saved keybindings, diagonal speed, pause, clock and camera return. Observation mode cannot move or interact through the player, and returning requires fresh movement input.

### 2 — The physical world

- [x] Implement reusable object definitions, hands, equipment, storage, surface slots, context menus, food, cups, taps and liquid transfer.
- **First pass:** `PhysicalWorld` rechecks item identity, possession, reach and available slots on each immediate action. One free hand operates a tap or cupboard. Both hands may be occupied while drinking or pouring. Water is measured in integer millilitres. No automatic temporary placement, ground drops, nested containers, timed actions or dialogue queue yet. Worn items appear in the HUD. Actual hunger and thirst are part of Milestone 3.
- **Pass:** take a cup, fill it, drink, pour and put it down. Verify remaining volume and identity. A person with both hands occupied can complete a hand-free or valid one-handed task without losing possessions; full surfaces fail gracefully. No third held object, duplication or unexplained loss.

### 3 — First autonomous resident

- [x] Add one NPC, navigation, interaction points, hunger, thirst, perception, basic planning, failed-plan recovery, NPC camera follow and a decision inspector.
- **First pass:** Aki starts at the beach with memories of the items initially on the home table. Inspection is deliberate and requires reach; stored items also require an open cupboard. The routine selects a need and tries at most two places, with a game-hour cooldown after failure. No continuous sight, attribution, social reaction, broader town search or save/load yet. A* respects static obstacles; Aki can detour or hesitate for the player and then pass rather than permanently block a doorway. Inspecting the world with the camera does not affect memory.
- **Pass:** move the resident's cup unseen. They check the expected location, visibly communicate confusion, discover it missing and seek a viable alternative without magically knowing where it went. Remove every available cup and run for several hours: no endless search loop or magical solution.

### 3.5A — A paintable coast

- [x] Author ground and garden in `world/town.tscn`. Preview dual-grid edges for grass, dirt and water; use rectilinear roads and decking. Keep the square cells authoritative for collision and pathfinding. Export a portable snapshot for the independent runner. Move the two cottages and start markers in the Inspector.
- **Pass:** paint a tree or water on the player's route and movement stops; replace with hydrangeas and walk through. Block the middle of Aki's fence opening and he can take a detour. Check undo/redo updates coast edges and saves no transient visuals.

### 3.5B–D - Hydrangeas at Dusk and visual authoring

- [x] Wind, reactive grass and bushes, foreground cutaways, shadows, sea shimmer, a clock-driven sky and light from the windows. Leave clear routes and open lawn. Use the independent Ornaments layer for sparse details without adding obstacles.
- [x] Drifting mist, rain and reflective road puddles that dry without changing collision. Auto weather is a scheduled demonstration, not a forecast or climate model.
- [x] Place, duplicate and furnish single-storey cottages in the Godot editor. Export the same sites, furniture and interaction squares that F5 reads. Allow negative paint coordinates and keep unpainted gaps outside Map Size impassable. The current bounded snapshot spans at most 512 cells per axis.
- **Deferred:** streamed chunks, stacked physical floors with stairs and separate cutaways, arbitrary construction and an in-game editor.

### 3.6 - Audio

- [x] Optional local music with rests, ambience by time and location, spatial footsteps by material, doors, successful actions, UI cues and a persisted mixer. Missing files are silent. No authored acoustic zones or sound propagation through walls yet.

### 3.7 - Recreation

- [x] Short leisure routines score familiar places using individual preferences, recent visits and distance. Aki takes a physical almanac to a reading spot, remembers his page and puts the book away. Mio looks for shells and counts flowers. Players can also read or watch the tide. These are two authored profiles, not a general hobby system or collectible shells.

### 4 — A living household

- [x] Prototype shared resources, a parent and child, sleep, fun, social activity, ownership, basic conversation, handholding and save/load.
- **Scope:** Aki and Mio share a finite pantry and cups. Aki can agree to lend a specific mug; permission does not transfer ownership or update Mio's memory. No general lending economy or deep relationship model yet. Saves require matching simulation content and movement settings. The inspector is not perception.
- **Pass:** a household lives for several days unaided. Test two people competing for a cup, full hands, a blocked doorway, a parent/child and another resident meeting at an entrance, handholding through a door and reloading mid-action.

### 5 — The town

- [ ] Complete all interiors and outdoor locations. Populate twenty residents from household templates, seed personal details and assign occupations.
- **Pass:** all residents can travel between their relevant locations. Test multiple seeds and report unreachable targets, long waits and unmet needs.

### 6 — Working life

- [ ] Add flexible shifts, lunch breaks, wages, wallets, fixed-price transactions, stock, restocking and transfers.
- **Pass:** an employee earns wages and buys food to bring home. A child can receive pocket money and buy ice cream. Check insufficient funds, a cashier at lunch, abandoned unpaid goods and a contested last item; reservations must not reveal stock remotely.

### 7 — Social lives

- [ ] Deepen personal history, traits, directed evaluations, contextual reactions, shared practices, paused conversations and a journal.
- **Pass:** two people respond differently to the same event for discoverable reasons. A third party does not learn a private event without a plausible source.

### 8 — Evaluation

- [ ] Run multi-day and multi-seed scenarios, profile behaviour and rendering, verify saves and investigate anomalies. Compare what the simulation did with what a player understood.
- **Pass:** document what happened, what residents believed and what the player understood, alongside failures and trade-offs, then decide what to keep, revise or defer before expanding the game.

## 5. First regression scenarios

| Scenario | Expected result |
| --- | --- |
| Monday 08:00, five real minutes at 2×, then three paused | Monday 12:00; no advancement while paused |
| Open and close dialogue during a manual pause | Still paused; prior speed retained |
| Move a cup behind a closed door while observing its owner | Camera access does not update the owner's belief |
| Two people reach for the last cup | Exactly one obtains it; the other recovers |
| Pour 100 ml into a vessel with 40 ml free | Only 40 ml transfers; no missing water |
| Inspector follows a resident into a house | Roof display changes, not collision, perception or player control |
| Purchase with insufficient funds | No partial charge, ownership change or duplicated goods |
| Reload a seeded scenario during an action | No repeated payment or effect; compare future state with uninterrupted run |
| Both hands occupied while opening a door or using an available hand-free interaction | Valid action succeeds or waits without dropping either held item |
| Only cup removed for several hours | Resident abandons/retries with bounded backoff and continues other activities |
| Resident travels for last loaf, player buys it first | Resident learns shortage only on plausible discovery; no remote reservation omniscience |
| Parent and child handholding meet an entering resident | They yield or pass single-file; no overlap or permanent blockage |
| Player opens observation mode during movement | Player stops; camera moves only; returning needs fresh input and journal stays unchanged |
| Dialogue queues a cup transfer while paused | Conversation closes without time advance; one transfer occurs after resume if still valid |
| First morning with no job or relationships | Player can learn cottage supplies, meet a resident and discover a viable next step without a mandatory tutorial |

## 6. Tool audit and deferred work

On 2026-12-31 a disposable Godot 4.8 .NET project compiled against a separate .NET 10 library and ran headlessly and graphically. Synthetic W input reached Godot; a rendered PNG was captured and inspected. The permanent client now also launches headlessly and graphically, and the generated room file is consumed by both client and runner. This verifies a toolchain, not the game. SDK 10.0.405 is installed alongside 8 and 11. Godot was launched via its full executable path. Git works locally. The VS Code C# extension and Obsidian are installed.

Foundation verification is now scripted in `tools/verify-foundation.ps1` and covered by xUnit, including a local Godot headless smoke test when Godot is installed. CI runs the engine-independent build, tests, content compiler and runner. Install matching .NET export templates before producing a distributable build. Photoshop is sufficient; no separate pixel editor or Blender integration is required.

Deferred: combat (eventual preference: turn-based), multiple floors, mouse pathing, shelf fullness artwork, detailed plumbing/fluids, general furniture disassembly, generational history, large-scale trade, settlement construction and the wider fantasy setting. Revisit them after evidence from the town prototype.
