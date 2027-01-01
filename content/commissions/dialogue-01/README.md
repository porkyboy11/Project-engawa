# Project Engawa — Dialogue commission 01

Original English dialogue for a contemporary Japanese island. The numbered UTF-8 JSON Lines files cover all seventeen collections in the brief. This is a first library pass: all requested subject areas have material, with extra variants for the existing Talk prompt, physical needs, failed object searches, shared kitchens and walks. The per-collection counts in the [manifest](manifest.json) and [quality report](quality-report.md) distinguish the delivered depth from the aspirational targets.

## Start here

| File | Use |
|---|---|
| [`manifest.json`](manifest.json) | Ordered collection index, delivered counts and original targets. |
| [`schema.json`](schema.json) | JSON Schema for one line of any collection. |
| [`events.json`](events.json) | Complete event catalogue: collection, supported formats, directional relationship, minimum conditions and semantic cooldown group. |
| [`conditions.json`](conditions.json) | Meaning and availability of every condition and exclusion. These are commission keys, not existing C# identifiers. |
| [`placeholders.json`](placeholders.json) | Complete token list and binding rules. |
| [`writing-guide.md`](writing-guide.md) · [`voice-guide.md`](voice-guide.md) | Selection assumptions, writing conventions and register examples. |
| [`review-samples.md`](review-samples.md) · [`quality-report.md`](quality-report.md) | Representative lines, context review, measured coverage and validator findings. |

From the repository root, using Python 3.10 or later:

```powershell
python content/commissions/dialogue-01/validate.py
python content/commissions/dialogue-01/validate.py --report
```

The second command refreshes the Markdown report. The validator uses the standard library and checks entry structure, catalogues, speaker and relationship rules, statuses, and manifest counts. It reports duplicates, near-duplicates and length warnings for editorial review. Structural errors return a nonzero exit code. It does not interpret a line's meaning or run the game.

## Where the content fits

`current_candidate` means the ingredients are available in the current project. Some hooks already exist, such as the local player Talk interaction and **How are you?** button, while others would need adapters around state or action transitions. `future` requires at least one missing condition or interaction, including per-person familiarity, additional player topics, service transactions, shifts, relationship history, some locally identified scenery, or richer weather. The library has no runtime dependency and is not wired to the game.

| Area | Current evidence used for review |
|---|---|
| Player and companionship | [`HouseholdHud.cs`](../../../src/Game/scripts/HouseholdHud.cs) and [`Household.cs`](../../../src/Simulation/Household.cs): local Talk, check-in, Join/Release, the one specific mug permission, active walk and activity. The global greeting counter cannot establish who has met whom. |
| Needs, objects and leisure | [`Resident.cs`](../../../src/Simulation/Resident.cs), [`Pastimes.cs`](../../../src/Simulation/Pastimes.cs) and `PhysicalWorld`: personal needs; local inspections, successes and failures; actual activities and the individual's reading progress. |
| Homes and family | [`HouseholdSocial.cs`](../../../src/Simulation/HouseholdSocial.cs) and the [population guide](../../../docs/population-and-families.md): explicit ordered ties, shared rooms, local contact and the scoped caregiver route. An older README passage describes an earlier family implementation; the roster and social source are authoritative for this pass. |
| Public places | [`PublicEncounters.cs`](../../../src/Simulation/PublicEncounters.cs) and [`DestinationVisits.cs`](../../../src/Simulation/DestinationVisits.cs): local arrivals, personally known places, actual visits, routes and seats. A destination kind has no service behaviour of its own. |
| Atmosphere | [`SeasideLight.cs`](../../../src/Game/scripts/SeasideLight.cs) and the [master design](../../../docs/Project-Engawa.md): local clock, clear/mist/rain presentation, outdoor light and rendered wet-road patches. Seasonal temperature, measured heavy rain and a physical tide are future. |

Use the actual authored scene and an evidence-bearing local condition for each scenery line. In future expansion, prioritise more everyday lines for the current simulation, followed by child/teen and less-used register variants, then the larger speculative pools as their inputs become available.
