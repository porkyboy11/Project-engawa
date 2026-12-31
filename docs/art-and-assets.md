# Engawa art and asset workflow

## Where to put things (relative to the repository root)

| What | Folder | Git |
| --- | --- | --- |
| Your own editable art (`.pvx`, `.pxo`, `.psd`) | `art/source/` | Can be committed |
| Your own exported PNGs for the game | `src/Game/assets/original/` (`res://assets/original/`) | Can be committed |
| Found packs, ZIPs and licences awaiting review | `art/inbox/<pack>/` | Ignored, outside Godot |
| Locally imported third-party files for manual use | `src/Game/assets/third_party/<pack>/` | Ignored, visible to Godot |

Back up ignored folders separately; they are not in a clone. Keep the original archive and licence in your own library. Git ignore is **not** an access control or an export filter. Never depend on local-only art in tracked scenes; keep an original fallback. New clones can create the ignored folders as needed. For original game assets use lowercase filenames, transparent PNG at native resolution, no smoothing or baked-in backdrop. Keep sprite dimensions and the intended foot pivot in a note alongside source sheets. Trial grid: 32 px tiles, not a restriction on how tall a sprite can be.

[Memao Home Decor](https://memao.itch.io/memao-home-decor-asset-pack): keep any purchased files outside AI workflows. Its terms prohibit submitting assets for AI use and standalone redistribution. Keep these outside the workspace unless manually importing for your own use; don't share the files, previews or captures with agents. Before any distributable build review the bundled licence and export contents.

## Local character preview

The sandbox defaults to appearance **1**. To try the optional [Memao Fantasy Character Sprite Pack](https://sleeping-robot-games.itch.io/fantasy-character-sprite-pack), manually place the numbered files `001.png` through `010.png` in `src/Game/assets/third_party/memao/characters/` and let Godot import them. You only need the sheets you want to use. Keep the pack outside `assets/original/`. See [third-party notices](../THIRD_PARTY_NOTICES.md) for licence restrictions, including no use in generative AI tools. Do not submit the sheets, previews or game captures containing them to agents.

In `movement_sandbox.tscn`, select the root node and change **Character Preview → Player Appearance** to 1–10, then run. Choose 0 to use the built-in traveller. Do not drag a local-only texture onto the scene: that would save a dependency in Git. The optional **Player Sheet Override** takes priority and is for compatible original artwork or generated test fixtures.

The prototype reads a row-major grid of eight 48×48 cells per row. Start at frame 0: down, up, left, right with four idle frames each, then the same order with six walking frames each. Walking crosses row boundaries. The foot anchor is (24, 41) within each cell. Diagonals use the side-facing animation. This is a test format, not a commitment to use flattened characters for the finished game.

## Current recommendation

The playable coast uses [two editable Godot layers](paint-your-town.md), not `coast.png`. Keep the old blockout as reference. Original terrain and garden art can be rebuilt with Pillow: `python art/source/terrain.py`, `python art/source/garden.py`, then `python art/source/brushes.py`. The last script derives only the palette icons. Terrain is 16 px at source, displayed at 32 px. In `terrain.png`, rows 0–4 are material variants, 5–7 are grass/path/water masks (NW=1, NE=2, SW=4, SE=8), 8 is road trim, and 9–12 hold the continuous meadow. Each 64 × 80 cell in `garden.png` uses the same (32,72) pivot. Keep material/brush order stable: the scene stores brush coordinates.

Use simple original placeholder art for Milestone 1 while the physical architecture is being tested. Pivxel is a strong collaborative tool for exact pixel-grid drawing, previews, linting, sprite sheets and CLI/MCP automation. Pixelorama and Photoshop remain good manual editors; Photoshop is already installed. Blender is not part of the 2D prototype workflow.

Pivxel and Pixelorama were both tested locally on 2026-12-31. A small Pivxel neko was created, previewed and exported as PNG; Pixelorama opened the PNG headlessly. The test output lives outside the repository and is not game content.

## Locale tilesets

Open `res://world/art/hillside_lane.tscn` for an editable [street with cottages, gates and a shrine](images/hillside-lane.png). The playable cottages and their palette versions share the same drawing. Rebuild the exteriors and prop sheets with `python -B art/source/locales.py`. The playable room furnishings come from `cottage_room.py`, called by `seaside.py` and `household.py`.

Open `res://world/art/flowering_grove.tscn` for an editable [planting example](images/flowering-grove.png). Select **Flowering trees and understory** for ten canopy shapes, ferns, shrubs, flower clumps and fallen petals.

Open `res://world/art/locale_showcase.tscn` in Godot for six painted examples, or browse the [full tile catalog](images/locale-tilesets.png).

In `res://world/town.tscn`, expand **LocaleArt** in the Scene tree. Pick **Scenery** or **Details**, then use **TileMap → Tiles** to pick a category and paint its individual brushes. Each stroke places a sprite at the centre of the selected cell. Use **Details** to stack a second sprite on a cell, such as a tea set on a table. Use **Surfaces** for flooring and ground finishes. Choose among the four swatches in each row to vary the surface pattern.

The paint palettes contain 145 scenery and furniture brushes and 32 surfaces. Locale paint is decorative. Use the existing Ground and Garden layers for water and obstacles, and the room tools for usable furniture. The new harbour and cedar cottages are the two playable houses. The separate cottage textures in `res://assets/original/locales/` share a 176 × 160 canvas and a door anchor at (80, 144). Select **PlayerCottage** or **FamilyCottage** and assign any of the five cottage textures to **Cottage → Facade Art** to swap its exterior.

Run `python -B art/source/terrain.py`, `python -B art/source/locales.py` and `python -B art/source/brushes.py` in order with Pillow to rebuild the pack, brush resources, sample scene and catalog. The native art uses 16 px per ground cell. Each scenery sheet has 192 × 176 regions with a foot pivot at (96, 160). Godot renders the native pixels at 2×. Add brushes at the end of their category so existing paint keeps its original atlas coordinates.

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
