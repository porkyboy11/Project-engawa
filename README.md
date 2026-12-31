# Project Engawa

Project Engawa is a small technical prototype for a living contemporary Japanese coastal town. You inherit a cottage by the beach and live alongside twenty residents whose needs, commitments, possessions, knowledge and relationships continue without you.

**Status:** Milestone 0 complete; Milestone 1 has not started. No town or playable simulation exists yet. Read [the prototype action plan](docs/Project-Engawa.md) for scope, decisions and acceptance checks. The earlier medieval-fantasy design and timber experiment remain in [the design brief](docs/design.md).

## Local setup

Use Godot 4.8 stable .NET, .NET SDK 10 and Git. Import `src/Game` as the Godot project; the repository root is the .NET solution and documentation root. The project is intentionally still a foundation: it has a headless runner and a health-check scene, not a finished game.

From the repository root, run the core tests and runner:

```powershell
dotnet test ProjectEngawa.sln
dotnet run --project src/ContentCompiler/ContentCompiler.csproj
dotnet run --project src/SimulationRunner/SimulationRunner.csproj
pwsh -File tools/verify-foundation.ps1
```

To launch the Godot health-check scene directly, run `pwsh -File tools/run-godot.ps1`. The script finds Godot through `ENGAWA_GODOT_PATH`, PATH, or the default installation path. You can also use the Godot .NET editor and import `src/Game`.

The health-check is deliberately not gameplay. It proves the Godot client can load the standalone Simulation core and generated room content.

## Working conventions

- Keep `main` usable. Make small, focused commits; use short-lived branches for larger changes.
- Commit source art, scenes, resources and Godot-generated `.uid` sidecars with their associated files. Move assets in Godot's FileSystem dock to preserve references. Keep generated `.godot/`, `bin/`, `obj/` and builds out of Git.
- Use `snake_case` file names for content and scenes; use normal C# naming for types and members. Keep editable content separate from simulation rules and avoid relying on frame rate or the active map for world updates.
- Record assumptions alongside experiments. Before committing, run the relevant checks and `git diff --check`. Playtest changes that affect what the player sees or controls.
