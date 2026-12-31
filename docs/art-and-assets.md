# Engawa art and asset workflow

## Current recommendation

Use simple original placeholder art for Milestone 1 while the physical architecture is being tested. Pivxel is a strong collaborative tool for exact pixel-grid drawing, previews, linting, sprite sheets and CLI/MCP automation. Pixelorama and Photoshop remain good manual editors; Photoshop is already installed. Blender is not part of the 2D prototype workflow.

Pivxel and Pixelorama were both tested locally on 2026-12-31. A small Pivxel neko was created, previewed and exported as PNG; Pixelorama opened the PNG headlessly. The test output lives outside the repository and is not game content.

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
