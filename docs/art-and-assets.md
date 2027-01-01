# Engawa art and asset workflow

The [master document](Project-Engawa.md#art-and-sound) sets the visual direction. The project owner made the added locale, landscape and room artwork with ChatGPT Codex. Its drawing sources, PNGs, Godot palettes and example scenes are part of the repository. This does not change the rules for third-party packs or local recordings.

## Where to put things (relative to the repository root)

| What | Folder | Git |
| --- | --- | --- |
| Your own editable art (`.pvx`, `.pxo`, `.psd`) | `art/source/` | Can be committed |
| Your own exported PNGs for the game | `src/Game/assets/original/` (`res://assets/original/`) | Can be committed |
| Optional local recordings | `src/Game/assets/original/audio/` | Ignored; [sound guide](audio.md) |
| Found packs, ZIPs and licences awaiting review | `art/inbox/<pack>/` | Ignored, outside Godot |
| Locally imported third-party files for manual use | `src/Game/assets/third_party/<pack>/` | Ignored, visible to Godot |

Back up ignored folders separately; they are not in a clone. Keep the original archive and licence in your own library. Git ignore is **not** an access control or an export filter. Never depend on local-only art in tracked scenes; keep an original fallback. New clones can create the ignored folders as needed. For original game assets use lowercase filenames, transparent PNG at native resolution, no smoothing or baked-in backdrop.

Author new art on a **32 × 32 source-pixel grid** and use 1× world scale with nearest-neighbour sampling. A two-cell-wide fixture spans 64 source pixels across its footprint. Give tall sprites enough canvas for their overhang, and document the physical footprint, canvas dimensions, and intended foot or attachment anchor alongside the source sheets. See the [market resolution study](../art/commissions/04-market-resolution-study/README.md).

[Memao Home Decor](https://memao.itch.io/memao-home-decor-asset-pack): keep any purchased files outside AI workflows. Its terms prohibit submitting assets for AI use and standalone redistribution. Keep these outside the workspace unless manually importing for your own use; don't share the files, previews or captures with agents. Before any distributable build review the bundled licence and export contents.

## Local character preview

The sandbox defaults to appearance **1**. To try the optional [Memao Fantasy Character Sprite Pack](https://sleeping-robot-games.itch.io/fantasy-character-sprite-pack), manually place the numbered files `001.png` through `010.png` in `src/Game/assets/third_party/memao/characters/` and let Godot import them. You only need the sheets you want to use. Keep the pack outside `assets/original/`. See [third-party notices](../THIRD_PARTY_NOTICES.md) for licence restrictions, including no use in generative AI tools. Do not submit the sheets, previews or game captures containing them to agents.

In `movement_sandbox.tscn`, select the root node and change **Character Preview → Player Appearance** to 1–10, then run. Choose 0 to use the built-in traveller. Do not drag a local-only texture onto the scene: that would save a dependency in Git. The optional **Player Sheet Override** takes priority and is for compatible original artwork or generated test fixtures.

The prototype reads a row-major grid of eight 48×48 cells per row. Start at frame 0: down, up, left, right with four idle frames each, then the same order with six walking frames each. Walking crosses row boundaries. The foot anchor is (24, 41) within each cell. Diagonals use the side-facing animation. This is a test format, not a commitment to use flattened characters for the finished game.

## Art used in play

The [playable town](paint-your-town.md) uses Ground and Garden for physical terrain and props. Ornaments and LocaleArt add decorative strokes. `coast.png` is an old blockout. Terrain is 16 px at source, displayed at 32 px. In `terrain.png`, rows 0–4 are material variants, 5–7 are grass/path/water masks (NW=1, NE=2, SW=4, SE=8), 8 is road trim, and 9–12 hold the continuous meadow. Garden uses the 64 × 80 `garden.png` atlas for fence connections (pivot 32,72) and the `wilds` and `grove` sheets for plants. Keep material/brush order stable: the scene stores brush coordinates.

The included traveller, Aki and Mio sprites work without external sheets. Use **0** for both appearance settings when capturing original-only screenshots. Photoshop, Pixelorama and Pivxel are optional editors, not build dependencies.

## Locale tilesets

Open `res://world/art/hillside_lane.tscn` for an editable [street with cottages, gates and a shrine](images/hillside-lane.png). The playable cottages and their palette versions share the same drawing. Rebuild the exteriors and prop sheets with `python -B art/source/locales.py`. The playable room furnishings come from `cottage_room.py`, called by `seaside.py` and `household.py`.

Open `res://world/art/flowering_grove.tscn` for an editable [planting example](images/flowering-grove.png). Select **Flowering trees and understory** for ten canopy shapes, ferns, shrubs, flower clumps and fallen petals.

Open `res://world/art/locale_showcase.tscn` in Godot for [six painted examples](images/locale-showcase.png), or browse the [full tile catalog](images/locale-tilesets.png).

In `res://world/town.tscn`, expand **LocaleArt** in the Scene tree. Pick **Scenery** or **Details**, then use **TileMap → Tiles** to pick a category and paint its individual brushes. Each stroke places a sprite at the centre of the selected cell. Use **Details** to stack a second sprite on a cell, such as a tea set on a table. Use **Surfaces** for flooring and ground finishes. Choose among the four swatches in each row to vary the surface pattern.

The paint palettes contain 145 scenery and furniture brushes and 32 surfaces. Locale paint is decorative. Use the existing Ground and Garden layers for water and obstacles, and the room tools for usable furniture. The new harbour and cedar cottages are the two playable houses. The separate cottage textures in `res://assets/original/locales/` share a 176 × 160 canvas and a door anchor at (80, 144). Select **PlayerCottage** or **FamilyCottage** and assign any of the five cottage textures to **Cottage → Facade Art** to swap its exterior.

The existing locale sheets use 16 source pixels per ground cell and render at 2×. Each sheet has 192 × 176 regions with a foot pivot at (96, 160). Append compatible brushes to the end of their category so existing paint keeps its atlas coordinates. For new 32 px-per-cell sheets, use a resource configured for the new scale and document its region size and pivot.

## Optional source rebuild

Playing or painting does **not** require Python. To change generated art, work in a copy first, with Python and Pillow installed. These scripts write directly over their outputs, including the three example scenes. Duplicate an example under another name before using it as your own map. Run from the repository root:

```powershell
python -B art/source/seaside.py     # blockout, room, furnishings, traveller, Aki
python -B art/source/household.py   # Mio, futon, almanac and ornaments
python -B art/source/kitchen.py     # portable kitchen item icons
python -B art/source/garden.py      # garden and fence atlas
python -B art/source/terrain.py     # terrain and continuous meadow
python -B art/source/locales.py     # locale atlases, palettes, examples and catalog
python -B art/source/brushes.py     # Ground/Garden swatches; run last
```

Review both the pixels and the diff before replacing tracked art. PNG encoders and label rendering can differ between environments; a full rebuild may also change older blockout sprites. Do not commit unrelated output churn. Reimport in Godot and check a painted path, doorway and cutaway at gameplay scale.

## Candidate furniture pack

The referenced furniture pack has a lovely, warm, lived-in palette and a useful range of beds, seating, cabinets, plants and kitchen objects. It could suit Engawa's interiors very well. We should not import it yet.

Before any third-party asset enters the repository, record:

- Exact pack name, author and source URL.
- Licence text and whether commercial use, modification and redistribution are permitted.
- Tile size, intended scale, pivot/origin conventions and whether the pack is internally consistent.
- Whether the screenshots show all included assets or promotional examples only.
- A `THIRD_PARTY_NOTICES.md` entry and the licence file alongside the asset if accepted.

Do not commit screenshots as game assets and do not rely on a marketplace listing without preserving its licence information. If the licence is unsuitable, use it as a visual reference and create original equivalents.

## Godot extensions

Godot's built-in TileMapLayer, scenes, Resources, sprite import and editor are enough for the foundation. Extensions visible in the Asset Library—such as Pixelpart, Aseprite importers, Better Tile Editor, Godot MCP and object inspectors—may be evaluated one at a time later.

For now:

- Do not make the project depend on an unreviewed extension.
- Prefer a small custom editor tool when the workflow is specific to Engawa.
- Pin extension versions and licences before committing them.
- Keep the game runnable if an editor-only extension is unavailable.

## Directional furniture

The [orientation sheet](images/directional-furniture.png) shows the south originals alongside west, north and east. Luna made the first directional set and the stone water fountain. Sol refined the 33 alternate views. Run `python -B art/source/directional_furniture.py` to rebuild the alternates and fountain. `world/object_art.gd` supplies the same native image to the catalogue, ghost, editor and running game. The fountain keeps one silhouette; rotating it moves the approach marker. Keep the original south sprites in place.

## Town Details and facade finishes

Sol authored the roof/front combinations, Luna the garden and palette tooling, and DeepSeek the street furniture. Sola reviewed the street set in Godot and adjusted the scale, sign, shelter and bicycle. Rebuild with `python -B art/source/facade_kit.py`, `python -B art/source/engawa_garden.py`, `python -B art/source/engawa_street.py`, then `python -B art/source/town_details.py --street` for both palettes. The standalone `town_details.tscn` layer uses the existing scenery renderer; no original palette is replaced.

## Road, boardwalk and partition artwork

Rebuild these original pixel assets from the repository root with Pillow:

```powershell
python -B art/source/road_turns.py
python -B art/source/boardwalk.py
python -B art/source/partitions.py
```

Sol authored the road turns. Luna created the boardwalk atlas and neighbour masks, with a timber detailing pass by Sol. The shoji partition uses the project's existing joinery palette. `town.gd` selects bends from the painted asphalt footprint; `boardwalk.gd` uses separate cardinal masks for adjoining decking and water. These are generated display tiles, not new logical brush IDs. See the [painting guide](paint-your-town.md) and [house layouts](furnish.md).
