# ADR-001: Godot client with an engine-independent C# simulation

**Status:** Accepted for the prototype · **Date:** 2026-12-31

## Context

Project Engawa needs a hand-authored 2D world and an autonomous simulation. The player and NPCs must use the same physical rules; the town must remain inspectable and testable without rendering it. We also want Godot's map and scene editors to remain available to the creative workflow.

## Decision

Use Godot 4.8 .NET as the visual client and editor, with a standalone C# simulation library targeting .NET 10. The simulation library has no Godot reference. A headless content compiler converts authored JSON into validated generated JSON consumed by both the Godot client and the simulation runner.

**4.0 implementation note:** the client overlays the saved town scene's layout and interiors on compiled content for immediate F5 iteration. The runner uses the exported snapshot. The client and compiler both use `WorldContentJson.WithTown` to assemble that content. See [content flow](../Project-Engawa.md#content-flow) and the [repository map](../repository-map.md) for the export step.

The initial implementation stays single-threaded and uses ordinary C# types. We will not introduce an ECS framework, a custom logic language or native code until profiling or authoring evidence justifies it.

## Consequences

### Positive

- Core rules can run under xUnit and in fast headless scenarios.
- A bug can be reproduced from a seed, commands and a snapshot without watching a full playthrough.
- Godot remains useful for maps, scenes, sprites, UI and hand-authored content.
- Rendering cannot secretly award money, move objects or satisfy needs.
- The future fantasy game can reuse portions of the simulation without depending on a particular map scene.

### Costs

- We must maintain a conversion seam and validate content before launch.
- Presentation and simulation state need explicit synchronization.
- Godot-specific features cannot leak into the core without losing headless testability.
- Some interactions require both a simulation action and a visual representation.

## Revisit when

Reconsider this boundary only if profiling identifies a measured bottleneck, Godot authoring cannot express a necessary content workflow, or a different engine demonstrably serves the prototype better. Do not replace it merely because a more fashionable architecture appears.
