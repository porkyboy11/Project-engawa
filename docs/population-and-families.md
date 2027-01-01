# 5.4 — Population and family structures

**5.4 first pass: hybrid authoring.** Part of [Milestone 5](Project-Engawa.md#remaining-work). [Editor autocomplete](furnish.md#autocomplete-a-resident) previews one resident at a time. Applying a suggestion makes it authored data, not a runtime reroll. The examples below are test families, not casting decisions for the island.

**The test story:** An adult daughter shares a cottage with a friend. Her father lives across the river. She can use the kitchen supplies at home and recognise her father at the market. She can't tell he's there from her kitchen, help herself to his groceries by virtue of being his daughter, or learn what he saw. Her housemate can share breakfast without becoming a relative.

## What the island author does

1. Keep placing people under **Cottage → Household → Residents**. Keep the existing ID, name, bed, appearance, interest and starting needs. Add a life stage (child, teen, adult, elder; default adult), optional age in years and optional occupation label. A label doesn't give someone a job, workplace or shift.
2. Select **Town → Population**. Pick two people by name, home and stable ID, then a link and review the reverse wording before committing. Store one fact, not two editable copies. Links can cross cottages and include the original four. The built-in links are read-only, including **Sachi → grandparent of → Hana**. No need to invent Hana's parents.
3. Give a child a caregiver separately, if wanted. The same adult can be a parent and a caregiver. The two roles are not synonyms. More than one caregiver is fine. A dependent with no local caregiver gets an advisory, not a silently assigned adult.
4. Preview the roster: resident count **excluding the player**, occupied homes, assigned/free beds, ties, any unresolved references and an estimate of pantry coverage. Surface **which home and which person** need attention. Never silently fill a spare bed.
5. In play, inspect one resident to see home, household members, stage, ties and the reason for a current social action. Keep this author/debug view separate from what the player or an NPC has learned.

Use the existing Godot Inspector and resources. A small resident picker is worth building; a draggable family-tree editor is not required. Keep the scene authoritative, with one export path for F5 and the standalone runner.

## What each fact means

| Fact | What it permits in 5.4 | What it must not imply |
| --- | --- | --- |
| Person ID | Resolve a person across the roster, interactions and saves | A name, sprite, bed, relative or array position is an identity |
| Home membership | One assigned home and sleeping place; today's shared household supply permissions | Kinship, ownership transfer, or a right to another home's supplies |
| Family tie | Recognise a known relative in person; use the appropriate relationship wording | Affection, trust, contact, whereabouts or shared memories |
| Caregiver role | Eligibility to offer a dependent a walk home under the conditions below | Automatic custody, unrestricted access or a permanent following order |
| Life stage | Choose applicable routines and appropriate presentation | A particular bed, parent, occupation, frailty or personality |
| Personal preference | Bias existing leisure decisions | A schedule or a compulsory outing |

For now one occupied cottage is one household. Use its existing stable room ID for membership, not for kinship. Keep household membership behind a lookup so that moving or splitting households later need not rewrite family links. Don't add a family surname key, a universal head of household or a second set of residents.

### Relationships and validation

- Start with **parent of**, **grandparent of**, **sibling of**, **partner of** and **caregiver for**. Sibling and partner are symmetric. Other links have a direction and a readable inverse. Use neutral labels unless an authored term is known, e.g. Aki is Mio's father. A parent can have an adult child. A grandparent does not have to be a caregiver.
- Store direct known links only. Don't infer siblings through partners or require missing relatives to exist. No automatic knowledge beyond the two participants. Hidden kinship, hearsay and changing opinions belong to later social work.
- Reject unresolvable or ambiguous endpoints, self-links, duplicate facts (including reversed symmetric links), ancestry cycles and incompatible roles such as partner and direct ancestor. Permit the same pair to have compatible roles. Caregivers must be adults/elders and dependants children/teens. Flag implausible authored ages for review without inventing a biography.
- Today copied residents can acquire export suffixes. Never bind a tie to a guessed suffix. Require explicit unique IDs for linked people, flag ambiguous source IDs in the editor, and reject broken ties at compilation. Renaming a display name is safe for links; changing an ID requires fixing its references. Duplicating a cottage must not duplicate family links.
- Keep one real bed/futon per person, distinct spawn space, finite food and real cups. Retain the existing advisory policy for obstructed layouts. A missing bed is an error; a blocked approach is a warning. A low pantry estimate is a warning, not free food. Use a clearly labelled planning estimate (e.g. three meals per person per day), not a promise about consumption.

## Design and verification contracts

### 1. Compile one roster before spawning anyone

`PopulationRoster.Compile` builds one validated list of profiles and direct links before `Household` spawns anyone. Only include Hana/Sachi and their link when their cottage exists. Seed Aki as Mio's parent and caregiver, Sachi as Hana's grandparent. Don't infer anything for existing extra residents.

Keep `Household` as the simulation entry point, despite its name. Don't rewrite the clock, physical world or map. Keep the original iteration order, items, scripted mug loan and character-specific flavour. Existing extra-house food belongs to the first resident; don't sort that list as a side effect of building the index. Ownership redesign is not part of this change.

**Proof:** two-room and three-cottage fixtures still work. Two residents with the same name resolve correctly. The cross-river family test passes. Removing the kinship link changes neither home permissions nor private memories.

### 2. Author, inspect and validate

Extend `resident_spec.gd` and `town.gd` with optional fields and a town-level link resource. Carry them through `WorldContentJson.WithTown` and the C# definitions. Omit unused additions so old snapshots don't gain empty arrays or default fields. Check raw IDs before export and validate the compiled world independently. Keep scene changes undoable.

`ResidentView.cs`, `MovementSandbox.cs`, `Resident.cs` and `Pastimes.cs` use actual ties, a recoloured child silhouette and the assigned sleeping object. Teens and elders use the adult needs cadence. No ageing clock.

![Ren, a child in a disposable Godot test household](images/family-inspector.png)

**Proof:** in a disposable Godot scene, author two households, a non-Mio child assigned a bed, a cross-home tie and a non-parent caregiver. Reopen, export, run and inspect. Test duplicates, undo, removal and bad references. Neither the name 'Dad' nor 'Mio' leaks into unrelated families.

### 3. Give the facts one visible consequence at a time

- Start with nearby conversations. Household members can talk at home; known relatives can recognise each other when they meet in public. Use the existing proximity, availability and cooldown checks. Resolve at most one exchange per person per opportunity; don't also fire the public greeting. Prefer the least recently served eligible partner with stable tie-breaking. No map-wide search for someone's current position.
- Split `Peer` responsibilities: a familiar meeting place for loneliness, the actual partner in a walk, and a local movement obstruction are three different things. Do not select one permanent favourite relative, or turn the family list into collision rules. Leave general crowd routing to 5.6.
- Generalise the existing walk home to a **co-resident caregiver and dependent** who meet at the shore, are both willing and free, have usable hands and can walk to their shared home. Keep Aki and Mio's familiar opportunity and authored lines. Use the real pair's names and roles elsewhere. No summoning, no remote tracking, no synchronising everyone at 08:42. A cross-house caregiver is recognised but doesn't initiate an ambiguous journey home in this pass.
- Retain one active physical hand link town-wide for this slice. Give eligible pairs independent opportunity/cooldown state and fair turns. Don't let a busy link consume another pair's entire opportunity. Release safely on interruption, without teleporting or dropping items. Explicitly measure contention in 5.6 before claiming this scales.

**Proof:** a non-parent caregiver can walk a child home; an unrelated housemate cannot initiate that routine. Two eligible pairs get turns. A distant relative, occupied hands, sleep or a blocked route cannot cause a forced walk. Aki and Mio retain their original reference story.

### 4. Optional variation and repeatable days

Recommend **authored people and ties, seeded details only by opt-in**. Start with variation within a chosen leisure preference and optional starting needs. Never randomise household membership, links, IDs, age, names, homes, beds, ownership or appearance behind the author's back. Existing fields stay fixed unless explicitly marked for generation. No generator is needed to play a fully authored town.

Generate at roster compilation, using a versioned deterministic input per town seed, resident ID and field. Variation is up to eight points for needs and sea/garden preferences, ten for novelty and eight minutes for visit duration. Adding a person must not reroll anyone else's details. The saved definition contains the inputs; `Social.Starts` records the resulting opted-in profiles and rejects disagreement on load. A stable starting profile does not mean two differently populated towns will play out identically.

Matching legacy v1/v2 reads remain supported. `HouseholdSave.cs` validates restored NPC links against the actual caregiver, dependent, shared home, hands and activity, not just two existing IDs. The active trail, pair timing and turn order resume with the day. The v2 `Social` section supplements the original `NextWalk` value. No migration across edited layouts.

**Proof:** same seed, same result; different seeds vary only opted-in details. Save mid-walk with a second pair waiting, reload and compare subsequent state to uninterrupted play. Reject invalid pairs, stale definitions and damaged saves without disturbing the live day.

## Handoff to 5.5–5.7

Run the isolated reference suite and launch a **copy** of the author's island. Preserve the original missing-mug, walking and save scenarios. Record any intentional change to baseline conversations or needs and its cause; don't quietly replace snapshots. Use a separate stress fixture, not the live island, for twenty NPCs plus the player.

- **5.5:** scale to twenty. Use a mix of solo residents, housemates, multi-generation households, children and relatives in separate homes. Review bed and pantry capacity before adding anyone. No requirement to cram twenty people into the author's current houses.
- **5.6:** congested doors, multiple parties, fairness, contested supplies, blocked intentions and unmet needs. Revisit simultaneous hand links with evidence.
- **5.7:** compare multiple seeds and days, off-camera behaviour, 1×/8×, continuation after reload, and whether someone can explain an encounter without the inspector.

Out of 5.4: job schedules, shopping and money (6); trust, obligations, secrets and evolving relationships (7); births, deaths, inheritance, full genealogy, moving-house simulation and save migration. A reproduced supermarket queue led to one narrow correction: visits now recheck needs between travel steps. This does not resolve crowd routing generally.
