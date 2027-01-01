# Project Engawa · Repository map

Read the [master design & technical document](Project-Engawa.md) for **why** a rule exists and the [README](../README.md) to play. Use this page to find **where** to make a change. Paths are relative to the repository root; `res://` means `src/Game/`.

## The short tour

```text
ProjectEngawa.sln                 .NET solution; global.json selects the SDK
src/
  Simulation/                     C# rules and session state; no Godot dependency
  SimulationRunner/Program.cs     Three-day family and six-hour mug scenarios
  ContentCompiler/Program.cs      Assemble and validate the portable world
  Game/
    project.godot                 Open this in Godot 4.8 .NET; build, then F5
    addons/engawa/                Build & Buy, resident autocomplete, family links and editor undo
    scenes/movement_sandbox.tscn  Playable entry point; health_check.tscn is a probe
    world/                        Town, reusable cottage, editor scripts, shaders
      destination.tscn            Place under Town for an outdoor activity area
      resident_spec.gd            Household Inspector resource for extra cottages
      family_tie.gd               One directed or symmetric Town-level family/care link
      outdoor_object.gd           Individual Town furniture outside buildings
      object_art.gd               Cardinal textures used by editor and game
      art/                        Locale brush resources and three sample scenes
    content/authored/             Base rooms, supplies, exported town snapshot
    content/generated/            Compiled world.json for client and runner
    scripts/                      C# client: input, presentation, UI, local files
    assets/original/              seaside/ sprites, locales/ atlases; audio/ local only
art/source/                       Editable drawing sources and optional Pillow rebuilds
tests/Simulation.Tests/           Engine-independent xUnit rule and scenario tests
tests/Game.IntegrationTests/      xUnit launcher and real Godot scene probes
tools/                            Godot discovery, launch, town export and verification
docs/                             Master document, authoring guides, images, decisions/
experiments/timber_route.gd       Separate fantasy economy experiment, not the game
.github/workflows/ci.yml          Windows .NET checks on pushes and pull requests to main
```

## Which file do I edit?

| Task | Start here | Check here |
| --- | --- | --- |
| Change terrain, fences, starts or house positions | [town.tscn](../src/Game/world/town.tscn) in Godot, not its instance in the sandbox. [Painting guide](paint-your-town.md) | `TownLayout.cs`, `CoastalMap.cs`; `town.gd`, `canvas.gd`, `route.gd` in integration tests |
| Furnish a room | Cottage children in the town; [furnishing guide](furnish.md). New types also need `world/cottage.gd`, C# validation and art | `WorldContentDocument.cs`, `MovementSandbox.BuildWorld`, `cottages.gd` |
| Add a portable item or stock a cupboard | [supplies.json](../src/Game/content/authored/supplies.json) and an original sprite. Change `PhysicalContent.cs` only for new capabilities | `PhysicalContentTests`, `PhysicalWorldTests`, `kitchen.gd` |
| Change walking, reach or transfers | `FreeWalker.cs`, `GridPath.cs`, `PhysicalWorld.cs`, `Vessel.cs`, `Companions.cs` | Movement, path, vessel and item tests; `InteractionHud.cs` presents choices |
| Change a routine or what someone knows | `Household.cs` orders ticks; `ResidentProfiles.cs` assigns homes and household owners; `Resident.cs`, `Pastimes.cs`, `Needs.cs`, `ItemMemory.cs` decide behaviour | `ResidentTests`, `HouseholdTests`, `SecondHouseholdTests`, `resident.gd`, `third_household.gd`; `ResidentView.cs` explains it |
| Add persistent state | `HouseholdSave.cs` and `PhysicalSnapshots.cs`; clock and walker own their snapshots | Round-trip **and continue** a session. File I/O lives in `HouseholdHud.cs` |
| Change the population or a family routine | `PopulationRoster.cs` compiles the cast; `HouseholdSocial.cs` schedules local conversations and caregiver walks; `Pastimes.cs` handles participants | `TownHouseholdTests`, `PopulationRosterTests`, editor probe and [family design](population-and-families.md) |
| Change controls, camera or conversations | `MovementSandbox.cs`, `KeySettings.cs`, `InteractionHud.cs`, `HouseholdHud.cs` | `character.gd`, `route.gd`, `household.gd` |
| Change a sprite, sky or sound | [Art workflow](art-and-assets.md), `CharacterSprite.cs`, `SeasideLight.cs`, `world/*.gdshader`, [TownAudio](audio.md) | Run F5; inspect the actual picture and mix, not only a headless pass |

## Avoid the two stale-data traps

1. **Scene changed:** F5 reads the saved town immediately, but the runner cannot read `.tscn`. Export before trusting a standalone result. `content/authored/town.json` is generated despite its folder name. Do not hand-edit it or `content/generated/world.json`.
2. **Supplies changed:** F5 reads compiled supplies, not the source JSON. Recompile. `rooms.json` must still parse as the compiler's base document; exported `interiors` replace those rooms. Don't maintain a second furniture layout there.

From the root in PowerShell, with .NET 10 and Godot 4.8 .NET installed:

```powershell
pwsh -File tools/verify-reference.ps1 -CheckIsland  # isolated suite + morning and save/reload on an island copy
pwsh -File tools/verify-foundation.ps1      # writes exports to THIS checkout; use only when explicitly updating snapshots
pwsh -File tools/run-godot.ps1              # launch the built client
dotnet run --project src/SimulationRunner  # fast scenarios on the last compiled world
dotnet test tests/Simulation.Tests          # core only; does not refresh content
```

Set `ENGAWA_GODOT_PATH` to the .NET executable if it is not in the default location. The launcher can also search PATH; the xUnit engine probes use the environment variable or known Windows paths and **return early if no engine is found**. CI does not install Godot. Check the local engine run before calling a client change verified.

## What belongs in Git?

- Commit changed source scenes, original art, `.uid` and `.import` sidecars, and the two tracked snapshots when regenerated. Check `git diff --check` and review the staged paths. Never blanket-stage an artist's working directory.
- Keep `.godot/`, `bin/`, `obj/`, private attachments, raw recordings, local third-party packs and personal saves out. [Asset rules](art-and-assets.md) apply to screenshots too. Ignored files still need a separate backup.
- Open Godot's **Project → Open User Data Folder** for `household-v2.json`, its `.bak`, the retained 4.0 `household-v1.json`, `key_bindings.cfg` and `audio.cfg`. These are **not** starting content. Back up saves and their compatible town before changing a layout; v1 is not auto-imported into the new three-cottage world.

## Handing off a change

The creative director decides scope. The lead keeps the design coherent, assigns bounded implementation work, reviews the result and verifies the integrated build. Unless a task is explicitly solo, give implementation agents a small brief instead of the entire project history:

> **Outcome:** what the player should notice. **Read:** one relevant [design section](Project-Engawa.md) and the affected files. **Own:** the files you may edit. **Preserve:** the rule that must still hold. **Prove:** one success case and one failure case. **Return:** changed paths, tests actually run and outstanding risks.

Give the town scene and its generated snapshots one writer at a time. Use a disposable copy for editor automation, close only processes you started, and leave publishing to the integrator.
