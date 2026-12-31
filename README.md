# Project Engawa

Project Engawa is a small technical prototype for a living contemporary Japanese coastal town. You inherit a cottage by the beach and live alongside twenty residents whose needs, commitments, possessions, knowledge and relationships continue without you.

**Status:** Milestone 1 coastal walking prototype. Two cottages, one road and a beach; no residents or item interaction yet. Read the [prototype plan](docs/Project-Engawa.md) and [art folder guide](docs/art-and-assets.md). The earlier [fantasy design brief](docs/design.md) remains for reference.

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

## Working conventions

- Keep `main` usable. Make small, focused commits; use short-lived branches for larger changes.
- Commit source art, scenes, resources and Godot-generated `.uid` sidecars with their associated files. Move assets in Godot's FileSystem dock to preserve references. Keep generated `.godot/`, `bin/`, `obj/` and builds out of Git.
- Use `snake_case` file names for content and scenes; use normal C# naming for types and members. Keep editable content separate from simulation rules and avoid relying on frame rate or the active map for world updates.
- Record assumptions alongside experiments. Before committing, run the relevant checks and `git diff --check`. Playtest changes that affect what the player sees or controls.
