# Project Engawa · Master design and technical document

**1 January 2027 · Milestone 5 underway: authorable families and caregiver walks.** The reference town has four residents in two households plus the player. The twenty-resident town, work and economy remain planned.

This is the reference for **what we are making, why it works this way, what exists and what still needs proving**. For controls and a playable walkthrough see the [README](../README.md). For file locations, build commands and handoffs see the [repository map](repository-map.md).

[The experiment](#the-experiment) · [Design principles](#design-principles) · [Milestone ledger](#milestone-ledger) · [Playing a day](#playing-a-day) · [Art and sound](#art-and-sound) · [Technical design](#technical-design) · [Verification](#verification) · [Remaining work](#remaining-work) · [Open decisions](#open-decisions)

![The player outside the blue cottage at dusk while Aki and Mio talk on the beach below the road](images/engawa-household-dusk.png)

*Day 1, 19:04, captured from the playable build. “Found any shells, Mio?” “A pink one!” Their meeting is simulated; the lines are authored. There is no pink shell in Mio's hand. The book Aki reads, on the other hand, really can go missing.*

## The experiment

You inherit a furnished cottage beside the sea in a small, contemporary Japanese town. Across the garden fence is a family with its own breakfast to make, a favourite place to sit and reasons to leave the house. You can learn their rhythms without accepting a quest. Eventually, you should be able to change those rhythms without the game needing a special script for the occasion.

**Can a player understand another person's life well enough to anticipate, interrupt or help with it?** That is the test. A resident who successfully eats for three days proves that a routine works. A player who notices why that resident has gone back to the cupboard, and knows how to help, tells us something about the game.

The **target** is a compact, handcrafted town with twenty residents **in addition to** the player. The player arrives with basic clothes, little money, no job and no established local ties. Homes, a supermarket, a bar, a church, a graveyard and the beach give people reasons to cross paths. The current build has no money or employment yet. The town has no final name.

The coast lets us test ordinary cause and effect before attempting a larger world. The [earlier fantasy brief](design.md) and [timber experiment](../experiments/timber_route.gd) are research, not competing requirements. Even if the setting changes, we want to keep useful art, authoring tools and independently tested simulation rules.

## Design principles

| Decision | Why we chose it | What would break the promise |
| --- | --- | --- |
| Residents have lives off camera. | Learning someone's routine is rewarding only if it exists when we look away. | Spawning a shopkeeper at the till because the player entered. |
| Make the same physical rules available to everyone. | We can reason about another person's options from our own experience. | An NPC drinks from a distant tap while the player needs a cup and a free hand. |
| Give objects an identity, a location and, where relevant, an owner. | Borrowing, loss, scarcity and return need to mean different things. | Replacing a missing family mug with an equivalent icon, or treating possession as ownership. |
| Separate reality, evidence, belief and presentation. | A mistaken expectation can tell a story. An unexplained response to a secret event feels like cheating. | A camera cutaway, path query or future shop reservation tells a resident who took something. |
| Use the grid to describe space, not to dictate walking. | Precise placement and reliable planning should coexist with immediate control. | Releasing a movement key still pulls the player to the next tile centre. |
| Let a plan fail and let life continue. | A missing cup is interesting. An afternoon spent checking the same empty shelf is not. | Infinite polling, disappearing goods or teleporting through a blocked door. |
| Let people disagree about each other. | A sister can trust her brother with her child but not with borrowed money. | A single friendship score deciding every favour, irrespective of role or evidence. |
| Make the cause visible in play. | A hesitation, a glance and a different route can explain a setback without a spreadsheet. | The only way to understand an action is to open a developer inspector. |
| Let the creator author places visually. | Moving a table or planting a hedge is a design decision, not a programming task. | Maintaining the same coordinates in a scene, a JSON file and a C# switch. |

These are design constraints, not a claim that all the examples are implemented. **Depth should earn its place.** Model water in millilitres because it changes what fits in a mug. Do not simulate plumbing just to fill it. A shell can remain a line of dialogue until someone needs to keep, give or lose it.

### The missing mug is our reference story

1. **Reality:** the player takes `neighbour_cup` from the red cottage. It moves to one hand. Its owner remains Aki (`neighbour`).
2. **Belief:** Aki and Mio start with separate memories of the home table. An unseen removal updates neither. The observer can see the discrepancy but cannot correct it.
3. **Discovery:** Aki walks to the expected place. An in-reach inspection contradicts his memory. He can question the absence and check the cupboard. He has not learned who took it or where it is now.
4. **Recovery:** if the spare is there, he uses it. If neither cup is there, he defers the search and can still eat. A later inspection can discover a returned cup.
5. **An alternative:** show the mug to awake Aki and ask to borrow it. That conversation can change his expectation without telling Mio. Returning it to the home table clears the reminder, not everyone's uncertainty.

The future last loaf of bread is the same design problem at town scale. Someone setting off for the supermarket should not reserve it from home or learn instantly that the player just bought it.

## Milestone ledger

**Complete** means the named prototype case works within the limits below. **Planned** means agreed direction, not available in the current build. **Proposed** is a possible implementation or playtest, not a commitment. Numerical baselines are tuning values unless part of a stated design rule.

| Milestone | State | Delivered or intended result | Boundary |
| --- | --- | --- | --- |
| 0 · Foundation | Complete | Godot .NET client, independent C# core, compiler, runner, tests and CI | No distributable build implied |
| 1 · Cottage | Complete | Seamless interiors, walking, clock, pause, speeds, camera and remapping | One physical floor; no click-to-walk |
| 2 · Physical world | Complete | Two hands, clothing slots, surfaces, cupboards, food, vessels, water and contextual actions | Immediate item actions; no ground drops, nested bags or automatic temporary placement |
| 3 · First resident | Complete | Aki plans, walks, eats, drinks, remembers and recovers from a missing mug | Local inspections, not general vision or attribution |
| 3.5A · Paintable coast | Complete | Ground/Garden brushes, dual-grid borders, connected fences and an expandable canvas | A bounded rectangle with impassable gaps, not world streaming |
| 3.5B · Living landscape | Complete | Wind, reactive vegetation, foreground cutaways, foot and landscape shadows, sea motion | Visual response, not plant growth or physical wind |
| 3.5C · Atmosphere | Complete | Time-of-day colour, windows, mist, rain and drying reflective puddles | Scheduled visual demonstration, not a climate model |
| 3.5D · Authoring | Complete | Place, duplicate and furnish cottages, preview interiors, snap, undo and validate | Originally a fixed shell; extended by 5.2B/C |
| 3.6 · Sound | Complete | Optional music, ambience, spatial steps, doors, action cues and mixer | Recordings local; no acoustic simulation through walls |
| 3.7 · Recreation | Complete | Two leisure profiles, recent-visit preferences, a real almanac, reading progress and shore activities | No general hobby or collecting system |
| 4.0 · Household | Complete | Aki and Mio share finite supplies, sleep, talk, walk together and resume from a save | One named family, one hand link, one specific loan and one save slot |
| 5 · Town | In progress | Four default residents, authorable households, modular buildings, indoor/outdoor objects and public destinations | Twenty residents, working occupations and wider crowd handling remain |
| 5.2B · Hybrid buildings | First pass complete | Adjustable rectangular shells, south entrance, window overrides, floor/wall finishes, names and purposes | One floor and one exterior door. Purposes are metadata; no operating businesses |
| 5.2C · Furniture | First pass complete | Chairs, benches, counters, cupboards and wardrobes | One occupant per seat. No new autonomous shopping or cupboard-search behaviour |
| 5.2D · Build & Buy | Editor | [Place furniture](furnish.md#furnish-with-the-mouse), rotate it, move it through the house boundary and inspect access. Public fountain and garden fixtures | Godot authoring only. Saved games require their matching layout |
| 5.3 · Destinations | Simulation | [Mark places](paint-your-town.md#give-residents-a-place-to-visit), advertise public buildings, remember visits and use local seats and water | No workplace schedules, trading or general crowd reservations |
| 5.4 · Population | First pass | [Author residents and family ties](furnish.md#residents-and-family-ties), vary starting details, meet relatives and walk home with a caregiver | One linked pair at a time; no ageing, job simulation or directed trust |
| 6 · Working life | Planned | Shifts, breaks, wages, yen, stock, checkout and replenishment | No live economy yet |
| 7 · Social lives | Planned | Directed relationships, memories, obligations, meaningful interactions and journal | Today's short exchanges are not a relationship model |
| 8 · Evaluation | Planned | Multi-day, multi-seed and human playtests; decide what to retain | Begin testing comprehension now |

## Playing a day

### First morning

At **08:00** the player starts outside the blue cottage. The kitchen has a blue cup, a coral mug and an onigiri on the table; the cupboard has a straw hat, another onigiri and a spare cup. Walk north to try breakfast or south to meet the family. Nothing requires taking a stranger's property to see another person make a decision.

The red cottage belongs to Aki and his daughter Mio. Aki starts close to thirsty and hungry. On an undisturbed morning he goes home for water and breakfast, then returns to the shore. From about **08:42** the household can attempt a walk home together if both are available and in place. This is a scheduled opportunity with physical conditions, not an emergent appointment or a guaranteed cutscene.

Farther east, **Hana and her grandmother Sachi** share the farmhouse-fronted third cottage. They have their own table, cupboard, cups, finite pantry, bed and futon. Hana favours the garden; Sachi favours the shore. They can chat when they meet, but remember only their own inspections. Their grandparent tie does not grant a caregiver role or initiate a walk home. The cottage's grass extension is deliberately sparse, not a completed town street.

The present loop is **look after yourself → notice someone's routine → choose whether to join in → see the consequence**. Walk, use the kitchen, wear the hat, read the book, watch the tide, sleep at home, greet a neighbour or offer a hand. The longer loop of earning, shopping, maintaining friendships and building a life is still ahead.

### People and needs

| Need | Current response | Limit to remember |
| --- | --- | --- |
| Hunger | Take and eat a particular food item. Eating consumes it. | The family pantry is finite. No shopping or restocking. |
| Thirst | Find a vessel, fill it at a reachable sink, drink and try to put it away. | Only water; taps are unlimited. Absence of a cup matters. |
| Fatigue | Aki and Hana use beds; Mio and Sachi use futons; the player can sleep at a home bed or futon marker. | Residents navigate to their assigned bedside; the sprite is drawn on the bedding. No contested-bed system. |
| Boredom | Aki reads or rests by the sea; Mio looks for shells or counts flowers; Hana and Sachi prefer different garden/shore visits. The player can read or watch the tide. | Visits, preferences and distance affect choices. Scenery activities do not create loot. |
| Loneliness | Nearby family members can chat. The player can greet them. A familiar meeting place can attract a lonely resident. | No remote lookup of a companion's whereabouts, gossip network or relationship graph. |

All five people have the same five needs. The player makes their own choices; there is no autonomous player routine. At present, reaching 100 on a need does not implement injury, starvation or death. A long run with meals is evidence about routines, not proof of survival balance.

Aki can fetch the almanac from a remembered place, carry it to a reading spot, advance his page and attempt to return it. Mio has different leisure weights and visit lengths. The player has separate reading progress. The system tracks personal progress, not a magic bookmark shared between readers.

### Controls and observation

| Default | In play |
| --- | --- |
| WASD · E | Walk freely; interact with a nearby fixture or request short doorway alignment. Movement cancels the assist. |
| Q / R · mouse | Left/right hand menu; click a fixture or nearby person. Disabled item choices explain why. |
| Space · 1 / 2 / 3 / 4 | Manual pause; 1× / 2× / 4× / 8×. The player still walks at a comfortable real-time speed. |
| O · Home | Toggle observation; return to the player. Select or follow any resident; WASD or middle drag pans, wheel zooms. |
| Esc | Close the current interaction or open key settings. Remapping supports conflict checks, cancel and reset. |
| On-screen controls | Talk, hold hands, let go, borrow, read, rest and watch the tide when applicable. Save, Load, weather preview and optional Sound. |

Observation stops player locomotion and physical interaction, not the clock. Returning requires fresh movement input. The dollhouse view may remove roofs and compare a belief with the actual mug location. It does not change collision, teach anyone a fact or give control of a resident. Character and journal screens are **not** bound to Tab/J in this build.

## Art and sound

**Hydrangeas at Dusk** uses three-quarter top-down pixel art, legible faces and building fronts, restrained planting, clear paths, warm window light and a cooler coast. Group detail where someone might tend a garden. Leave enough lawn and sand for a moving figure to be readable. If a character vanishes behind vegetation, improve the cutaway before adding another layer of leaves.

New artwork uses **32 × 32 source pixels per placement tile** and renders at 1× world scale with nearest-neighbour sampling. Sprite canvases can extend beyond their physical footprints. Record the footprint and visual anchor with the art. The [market resolution study](../art/commissions/04-market-resolution-study/comparison-native.png) shows the reference scale.

The playable town uses three cottage facades, furnished cutaways, dual-grid terrain, cedar fences and an independent 18-brush ornament layer. The third cottage reuses the original farmhouse texture; Hana and Sachi have distinct original placeholder sprites recoloured from our Aki figure by `art/source/household_newcomers.py`. Their feet cast shadows, but do not yet push foliage (the breeze shader has only three character uniforms). The [locale catalog](images/locale-tilesets.png) adds 145 decorative brushes and 32 surface materials with four variants each. Five cottage textures fit the playable shell. The [hillside lane](images/hillside-lane.png), [grove](images/flowering-grove.png) and [showcase](images/locale-showcase.png) are authoring examples, **not additional playable districts**. A painted supermarket has no interior, cashier or stock until those are separately authored and simulated.

Auto weather uses morning mist, a 14:00–15:00 shower and drying road puddles until 17:00. Clear, Rain and Mist are preview overrides. Time of day drives light; pause-aware real seconds drive wind and water so 8× does not turn the garden into a storm. A shallow reflection is still road. Sea is still impassable.

Sound should tell us what happened and where. The camera listens to spatial steps, doors and action sounds. The player's location and time of day mix the ambience. Music leaves quiet intervals. The original 55-clip collection stays local; a checkout with no clips plays silently. See [audio](audio.md) and [art and asset rules](art-and-assets.md). Worn equipment is shown in the HUD today. Shared-pivot base bodies and layered clothing are a later art goal, not a delivered character creator.

## Technical design

### Responsibility and data ownership

Target: **Windows PC, Godot 4.8 stable .NET, C# / .NET 10**. Keep the simulation single-threaded and engine-independent until measurement justifies changing it. [ADR-001](decisions/ADR-001-godot-csharp-simulation-boundary.md) records the trade-off: the cost of an explicit conversion step buys a world we can inspect, advance and test without rendering it.

| Question | Authority | Not authoritative |
| --- | --- | --- |
| What did the creator place? | Saved town scene, cottage children and authored supply definitions | Preview sprites, screenshots or an old export |
| Where can someone stand? | `TownLayout`, room footprints and `CoastalMap.CanEnter` | Painted shadows, transparent pixels, camera cutaways |
| Who holds a particular object? | `PhysicalWorld` and the item's single `ItemPlace` | Hand buttons, table icons or someone's recollection |
| What does a resident expect? | Their `ItemMemory`, intentions, recent experience and explicit interactions | A query of every live item or the developer inspector |
| What advances the day? | `SimulationClock` and `Household` | Frame count, animation loops or whether someone is visible |
| What should be shown or heard? | Godot reads simulation state and successful actions | Presentation must not grant items or satisfy needs |

### Content flow

```text
Godot authoring: world/town.tscn + cottage children
  ├─ F5: Town.snapshot() + compiled world.json → WithTown → current session
  └─ tools/export-town.gd → content/authored/town.json (normalized export)
       + authored/rooms.json (base) + authored/supplies.json (definitions and seeds)
       → ContentCompiler / WithTown → content/generated/world.json → standalone runner
```

`WithTown` replaces base rooms with the scene's `interiors` and resolves fixtures, including defaults for additional tables and sinks. The base file still needs to parse. F5 reads the scene and **compiled** supplies, so a new path appears immediately after saving but a changed item seed needs compilation. The runner never opens Godot. Export and compile before comparing the two or committing layout changes. Never hand-fix a generated snapshot to silence a test.

**Stable identifiers:** player `traveller`, Aki `neighbour`, Mio `mio`, Hana `hana`, Sachi `sachi`; homes `engawa_cottage_kitchen`, `next_door` and `third_cottage`. Furniture IDs are local to a room; portable item IDs are world-wide. `neighbour_cup` is one specific mug, not the definition `mug`. `count: 36` is authoring shorthand for 36 separate pantry items in successive slots, not a hand-sized stack. Each resident profile assigns its home, bed, leisure and permitted household owners. Both resident homes need `table`, `kitchen_sink`, `bed` and `futon`. Renaming them is a content change, not just relabelling a node.

### Space and movement

- **World:** 32 displayed pixels per grid cell; native terrain is 16 px at 2×. X increases east, Y south. Feet determine depth. A person's position is continuous in tile units; flooring X/Y gives their occupied cell. `FreeWalker` normalizes diagonals, checks a half-tile-wide foot box at crossed edges and slides along walls. `TileWalker` is a separate discrete experiment.
- **Terrain:** Ground codes are `G` grass, `P` path, `S` sand, `W` water, `R` road, `D` decking and `.` void. Garden uses `T` tree base, `F` fence, `B` bush, `L` tuft and `.` empty. Water, void, trunks and fences block walking. Four neighbouring corners select a rounded tile on a half-cell-offset display grid. Three-wide asphalt elbows get curved kerbs and dashes; water-facing decking gets cedar planks and rails with sea drawn underneath. The physics grid stays square. [Paint examples](paint-your-town.md#try-a-bend-bridge-and-fishing-pier).
- **Extent:** Map Size supplies default grass. Ground or Garden strokes extend the bounds, including north and west; Garden alone implies grass. Unpainted gaps beyond Map Size stay void. Runtime and export subtract the minimum corner from paint, sites and markers. Editor positions stay put. The rectangular snapshot is limited to **512 cells per axis**; decorative layers do not enlarge it.
- **Houses:** outer width 6–24, depth 6–20; subtract two on each axis for the interior. Door `(entranceX, depth − 1)`, outside step `(entranceX, depth)`, local indoor approach `(entranceX − 1, depth − 3)`. Defaults remain 10 × 8 and column 4. Validate the site against its actual room, including collision, door clearance and reachability. [Painting](paint-your-town.md) · [Building guide](furnish.md).
- **Furniture:** `FurnitureCatalog` assigns surface and storage capabilities. Chairs and benches have one place each. The walker stays at the adjacent interaction marker; the seated sprite uses the furniture cell. Occupancy and retries persist in v2 saves. Residents choose seats at home and check availability on arrival.
- **Partitions:** each wall segment occupies one solid cell without an interaction marker. A gap is an open doorway. Disconnected floors are advisory in the editor. The export marks affected rooms with `allowBlocked`; strict content stays strict. The resulting spaces share one room ID, roof and floor. Solid overlap, invalid footprints and missing required household fixtures are still errors.
- **Outdoor objects:** `outdoorObjects` uses normalized town coordinates and the same template IDs as indoor furniture. `__outdoors` is reserved for physical references and seats. It creates no house or roof. A fountain provides a tap, a sink adds storage. Residents learn a tap at its approach, then can return with a physical vessel. A blocked tap preserves the vessel and its contents.
- **Destinations:** public familiar places start known. Other public places must be discovered near an arrival. Static location knowledge never provides a list of current visitors, available seats or items. Inspecting a resident reads their own plan. Recent visits and an unfinished trip are part of the saved day.
- **Routing:** bounded eight-way A* uses cardinal cost 1, diagonal cost √2 and no cutting through closed corners. At cottage entrances, autonomous residents yield to a linked resident pair, then to the nearer traveller, breaking ties by stable ID. A blocked resident can walk aside within four cells and replan to the original goal. This does not guarantee progress in a packed corridor, prevent overlap elsewhere or steer the player.

### Clock and coordination

The session begins at Day 1, 08:00. At 1× there are 20 ticks per real second and 50 ticks per game minute: **72,000 ticks or 60 real minutes per day**. At 2×, 4× and 8× a day takes 30, 15 and 7½ real minutes. Fractional progress carries between frames. Manual pause, dialogue, settings and developer pause are distinct reasons. Ending one must not cancel another or change speed.

`Household` advances one shared tick at a time: player needs/activity, a possible caregiver walk and trail sample, then the roster in stable order (originals, then authored residents), following and local conversation opportunities. Running one person for a whole afternoon before the others would change who gets a contested cup. The current order is stable but not a fairness policy for twenty people. Player movement uses real frame time while the world is running. Do not infer fully deterministic input replay from deterministic scenario tests.

### Physical actions and hands

`PhysicalWorld.Preview` checks an item command without changing anything. `Execute` repeats the checks against the current world. A successful item action updates state, advances `Revision` and emits `Committed`; failures explain themselves and leave goods alone. A menu opened before someone else took the last item is not a reservation. Hand links and shared activities have their own simulation methods, not fake inventory objects.

| Action | Contract |
| --- | --- |
| Take, remove clothing, switch hands | Destination hand must be free, including free of a hand link. Worn slots are Head, Torso, Outerwear and Feet. |
| Place or store | Use the first free surface or open storage slot at a reachable fixture. A full destination never displaces something else. |
| Open/close cupboard, fill, drink, pour | A cupboard needs one free hand; filling needs a vessel and the other hand free. Drinking needs no extra hand. Pouring requires the specified two vessels. |
| Eat or drink | Only actual consumption reduces the need. Eating removes one edible instance. Water is integer ml; transfer is limited by request, supply and free capacity. |
| Cross a threshold | Walking through is automatic. The optional **E** alignment assist needs a free hand; there is no simulated latch yet. |
| Hold hands | Occupy one free hand per participant. The follower walks a short trail through turns; separation, obstruction or competing needs can end the walk. Only one pair at a time. |

An item is **held**, **worn** or **placed** in a particular fixture slot. A stored item is a placement behind a cupboard door. Ownership is independent and currently cannot be transferred. Aki can acknowledge a loan only when nearby, awake and shown his actual mug. General offers, purchases, theft judgements and debt tracking are future systems.

### Behaviour and knowledge

`Resident` is a small task machine, not a general-purpose planner. Hunger and thirst become actionable at 60. Adults and Mio currently start considering sleep at fatigue 84 and 76, respectively. Leisure profiles weigh the shore, garden, recent visits and travel distance. Each resident searches only their own table and cupboard; they may use unowned items or items belonging to their household, not the neighbour's pantry. Individual timings and thresholds are tunable; finite searches and personal knowledge are not optional.

1. Choose a need or pastime. Prefer a remembered location, then plausible alternatives.
2. Walk there. Inspect only a reachable station part. Looking at the surface does not reveal the contents of closed storage.
3. Replace contradicted sightings for **that person and that part**. A sighting records item identity, definition, station, storage flag and time. A stale belief can outlive an eaten rice ball.
4. Attempt the actual action. Recheck at pickup; another person may have acted since inspection. A failed expectation can produce a pause, remark or new plan.
5. For food or water, try the home table and cupboard at most once each per search. After failure, defer that need for a game hour and allow other activities. The almanac and stowing attempts have separate retry schedules.

There is no continuous field of view, witness attribution, source-aware hearsay, universal resource reservation or town-wide search. Dialogue pauses time. Present choices such as agreeing to hold hands are immediate; future timed gifts must not wait for ticks inside a paused conversation.

### Persistence

`HouseholdSave` now writes version 2 with a validated resident roster, the serialized world definition, clock and fraction, speed and manual pause, bodies, needs, surviving items, water, open cupboards, plans, routes, memories, retries, activities, reading progress, link/trail and loan state. Only edible seeds may be absent as consumed. Restore memories against original seed identities, even after eating, before applying the physical snapshot so knowledge does not silently become truth. Version 1 remains readable only against its exact original two-resident world definition.

The client writes `user://household-v2.json` via a temporary file and retains the prior v2 file as `.bak` on replacement. **It does not overwrite `household-v1.json`.** Load constructs and validates an independent household before replacing the running scene. The **serialized simulation definition must match**, as must walker speed; there is no layout migration, automatic backup recovery or automatic v1-to-v2 file import. A new launch starts a fresh morning until Load. Key bindings and mixer levels are separate. Camera, weather preview, menus and dialogue pauses are not world history.

## Verification

**5.4:** `pwsh -File tools/verify-reference.ps1 -CheckIsland` passed 312 simulation tests, 24 Godot integration cases and the separate editor probe, with zero build warnings/errors. The probe covers the Town picker, preview, census, invalid ties and undo/redo. A real earlier v2 save resumed Aki and Mio's walk in a separate compatibility check. See [editor](images/family-editor.png) and [in-game inspector](images/family-inspector.png) captures from test households.

On the 202 × 183 island copy, all eleven residents drank at least twice by 14:00, with maximum thirst 59 rather than 100. Reloading at noon matched uninterrupted play at 14:00. Four people were still yielding at that instant; crowd flow remains 5.6 work. The one occupied cottage with zero starting meals ran out of food immediately. These figures describe a particular saved island, not a population-wide guarantee.

**5.2D / 5.3:** `pwsh -File tools/verify-reference.ps1 -CheckIsland` passed 288 simulation tests, 22 Godot integration cases and a separate editor-plugin probe with zero build warnings/errors. The original town's snapshots stayed unchanged. A copy of the 202 × 183 island opened successfully. The simulated outings and two-day save/reload case use test destinations; the island owner places their own markers. The [outdoor scene](images/public-place.png) is a separate Godot test layout.

**5.2B/C:** 257 simulation tests and 19 integration cases passed on the isolated 57 × 28 reference map, with no build warnings or errors. `hybrid.gd` checks a 14 × 10 house with the entrance moved to column 9; `furniture.gd` exercises both seats and opens both new storage types. The reference export and compiled world stayed unchanged. The artist's separate 162 × 110 layout was launch-tested, not used as the fixed-route test fixture.

**5.1 household authoring:** 194 simulation tests and 16 integration cases passed on an isolated reference map. `move_in.gd` adds a furnished cottage with two same-named residents, cycles the inspector and checks six saved identities and eleven new items. `authoring.gd` covers editor resources and nine facade finishes. `details.gd` checks the separate decorative palette. The default map still has four residents. [Author a household](furnish.md#move-in-a-household).

**4.0 reference run:** 44 × 28 cells, two rooms, nine furniture objects, four fixtures, 47 portable items. Local verification with Godot available: **166 simulation tests and 10 integration cases** (one project contract and nine engine launches). These counts describe this checkpoint, not an acceptance target. [How to run the checks](repository-map.md#avoid-the-two-stale-data-traps).

**5.0 first-slice run:** 57 × 28 cells, three rooms, thirteen furniture objects, six fixtures and 91 portable items (including finite 36-item pantries in each resident household). **175 simulation tests and 11 integration cases**, zero build warnings/errors. The third home is connected from the original road without removing the other two cottages. Its isolated Godot case exercises observing, selecting, following, greeting both newcomers, save/reload and preserving the v1 save file. The master image above remains a **4.0 screenshot**, not evidence of the new cottage's appearance.

**5.0 authoring pass:** 180 simulation tests and 13 integration cases passed on an isolated copy of the reference town. `crossing.gd` paints a test bridge, walks the player across, enters the two-room house, tests its wall and doorway, then rotates and repaints road bends. `rooms.gd` checks editor layout exports and warnings. The [crossing](images/shore-crossings.png) and [interior](images/seaside-house.png) captures show test layouts, not edits to the saved town.

| Three days without player intervention | Meals | Drinks | Sleeps | Conversations | Walks together |
| --- | ---: | ---: | ---: | ---: | ---: |
| Aki | 9 | 17 | 3 | 20 | 3 |
| Mio | 8 | 15 | 3 | 20 | 3 |
| Hana | 9 | 17 | 3 | 16 | - |
| Sachi | 9 | 17 | 3 | 16 | - |

Those are the **same three Aki/Mio walks**, not six. In 5.4, Hana and Sachi now have 16 exchanges each instead of zero as home conversations no longer require a special pair. Aki reached page 133 rather than 134 with local yielding extended to other residents. Each pantry is finite and stocked for a demonstration, not an infinite economy. The runner also tests Aki alone for six hours:

| Aki's kitchen | Drinks | Meals | Surprises | Checks |
| --- | ---: | ---: | ---: | ---: |
| Normal | 3 | 2 | 0 | 6 |
| Preferred mug missing | 3 | 2 | 1 | 6 |
| Both vessels missing | 0 | 2 | 1 | 14 |

The most important result is the last row. He cannot drink, but he still eats. Investigate changed outcomes before changing expectations.

### Regression contracts

| Exercise | Expected evidence |
| --- | --- |
| Advance from 08:00 for five real minutes at 2×; pause for three | 12:00 before and after the pause. Conversation cannot clear manual pause. |
| Observe while moving; follow inside a house; return | Only camera and roof presentation change. No player movement or inspection through the camera. Fresh input is required. |
| Move the mug unseen, then take an item between inspection and pickup | No remote correction, duplicate possession or knowledge of the taker. Missing alternatives lead to bounded retries. |
| Pour 100 ml into 40 ml of space; try a full destination | Exactly 40 ml transfers. A subsequent failed pour changes neither vessel. |
| Share one cup; try to link full hands; block the family's doorway | Both can drink over time. A hand cannot be claimed twice. The pair yields or releases without teleporting, and routines recover. |
| Save during travel, a cup errand, reading, sleep or handholding | Resume the same action and compare later state to uninterrupted play. Reject changed content and damaged data without replacing the live day. |
| Paint negative coordinates, erase, undo, add a furnished third cottage | Visual offsets and normalized collision agree; gaps stay void. Editor helpers are not exported as extra objects. |

**Human check still needed:** give someone a fresh morning without showing them the inspector. Ask what they chose to do, what Aki expected, what changed his mind and what they could do next. Repeat a setback at 1× and 8×. If the explanation requires a debugging panel or the reaction passes too quickly to read, record that as a design failure even when every automated test passes.

## Remaining work

The milestones below describe outcomes. The suggested order within them is a proposal, not permission to start all of it at once.

### 5 · The town

**5.4 — [Population and family structures](population-and-families.md):** hybrid authoring. [Autocomplete](furnish.md#autocomplete-a-resident) previews individual details. The population seed only varies opted-in starting needs and leisure preferences. The town does not invent relatives or fill empty beds.

- [x] Profiles, household permissions, direct family and caregiver ties, optional seeded details, household conversations and caregiver walks. One active hand link town-wide and one Aki-only mug loan remain. Matching saves only.
- [ ] Handcraft a connected town and usable interiors, including homes, supermarket, bar and church, with the beach and graveyard as destinations. Decorative examples are useful source art, not completed locations.
- [ ] Populate twenty residents plus the player. Author households, family ties and occupations; generate coherent personal details from a seed. Keep authored constraints intact across seeds.
- [ ] Handle crowded doorways, temporary occupants, blocked destinations and shared resources. Measure long waits, unreachable targets, exhausted supplies and persistently unmet needs.

**Next:** 5.5 tests twenty autonomous residents plus the player on a separate fixture. 5.6 covers crowd movement and shared resources; 5.7 evaluates the town over multiple days and seeds. Older art scale differences remain a later review item.

**Exit check:** on multiple seeds, every person can reach relevant locations. A linked parent and child meet another entering resident at a narrow doorway and everyone eventually passes without overlap or relocation. A multi-day report identifies unresolved waits and needs. Adding a resident does not require a new hardcoded branch in every system.

### 6 · Working life

- [ ] Give shifts days, times, workplaces, responsibilities and breaks. Weigh travel, hunger, preferences and other duties. Track lateness, attendance and wages rather than forcing a worker into position.
- [ ] Add personal yen balances, transfers, pocket money, prices, finite stock, restocking and checkout. Money does not occupy a hand. Record the source of new funds and goods.
- [ ] Keep unpaid goods physically present and shop-owned until a successful transaction. Define return, abandonment and absent-cashier behaviour. Any future exclusive claim must be local, short-lived and cleaned up on cancellation.

**Exit check:** a worker earns money and brings food home; a child can buy ice cream with pocket money. Test insufficient funds, lunch at checkout, returned unpaid goods and a contested last loaf. No partial charge, duplicated stock or remote knowledge of a sale. Reload cannot pay twice.

### 7 · Social lives

- [ ] Separate kinship and roles from directed trust, emotions, obligations, personal interpretations and remembered events. Record who learned what, when and from whom. Being told a claim does not make the claim true.
- [ ] Let histories and commitments affect invitations, favours, offers and refusals. Reveal a reason through behaviour or conversation. A journal should distinguish direct experience from hearsay and never import inspector knowledge.
- [ ] Define how agreed timed actions leave paused dialogue. Proposed rule: queue intent, recheck reach, hands and ownership after resume, then perform once or explain failure.

**Exit check:** two people react differently to one event for reasons the player can discover. A third person cannot know a private event without a source. An offered cup does not move during manual pause or transfer twice on resume.

Research leads, not dependencies: *Comme il Faut 2* for social history, *The Ensemble Engine* for multi-person rules, *Versu* for overlapping roles, and James Ryan's *Curating Simulated Storyworlds* for making stories discoverable. Evaluate story sifting before choosing a narrative system.

### 8 · Evaluation

- [ ] Compare multiple seeds and days at all speeds. Profile pathfinding, decision work, rendering and achieved clock speed before changing the architecture. Check continuation after reload, not just whether files parse.
- [ ] Capture enough evidence to explain anomalies: build, seed, snapshot, relevant commands, recent decisions and a view of the scene. Bound routine history; preserve meaningful contradictions. Keep diagnostic bundles private.
- [ ] Compare three accounts: **what actually happened, what each person could know, and what the player understood**. Ask whether a newcomer can discover food, company and a viable next step without a mandatory tutorial.

**Exit check:** document failures, costs and what was enjoyable. Decide explicitly what to keep, revise or abandon before extending the setting or population. A technically correct simulation that nobody can read is not a pass.

## Open decisions

| Question | Current position | Evidence needed before committing |
| --- | --- | --- |
| How should the town welcome a newcomer? | Free exploration; no required quest. | Can someone find a meal and meaningful contact without taking the neighbours' belongings? |
| What counts as trespass, theft or an acceptable loan? | Homes are accessible; one explicit mug loan. No general sanctions. | Define witnesses, permission, return conditions and proportionate reactions before assigning blame. |
| What if both hands are busy at a real door? | Automatic thresholds, no silent temporary placement. | Test a parent carrying an object and holding a child. A temporary set-down needs a real slot and a remembered retrieval plan. |
| How much can we simulate at 8×? | All three people use the same clock and core, regardless of camera. | Compare fairness, waiting time, missed cues and measured frame cost as households are added. |
| When should saves survive town edits? | Reject incompatible layouts rather than guessing where possessions belong. | Design stable remapping and failure recovery before allowing migrations. |

**Deferred beyond this slice:** a bespoke in-game editor, arbitrary construction and furniture disassembly, physical upper floors linked by stairs, streamed terrain, click-to-move, nested bags, dynamic shelf art, detailed fluids, generational histories, regional trade and the wider fantasy setting. Combat, if revisited, should be turn-based; it is outside this prototype. Godot remains the authoring tool for now.

## Keeping this document current

When a milestone changes, update its ledger row, the relevant design or technical contract, the remaining work and the evidence together. Mark a new idea **proposed** until the creative director accepts it. Record substantial architectural decisions in [decisions/](decisions/). Keep setup commands in the [repository map](repository-map.md), hands-on instructions in the linked guides, and the [original review](Feedback%20for%20draft%200.1.md) as historical context. If the build and this document disagree, reproduce the behaviour and resolve the discrepancy rather than quietly redefining the promise.
