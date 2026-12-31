I’ve read the brief. Your five concerns all fit, and a few already have a place in the milestones. I’ll turn those into concrete pass checks and flag the gaps I found, especially what happens when the player takes the only cup or the cashier goes to lunch.I think all five of your concerns are worth raising. The two-hands problem in particular goes surprisingly deep once you start imagining someone doing something as ordinary as making breakfast.

The biggest issue I found, though, is that **we could technically complete every milestone and still end up with a game where the player struggles to understand what's happening or find their place in the town.**

I've put together a feedback document you can take straight into the main chat. I've included your observations alongside the additional problems I spotted, with suggested resolutions rather than adding a load of new features.

---

# Project Engawa — Prototype Plan Review
**Feedback on Draft 0.1 · 31 December 2026**

The proposed foundations look sensible. The main concerns are interactions between otherwise reasonable systems, potential simulation deadlocks, and whether the player can understand the consequences of their actions.

The following suggestions should ideally be incorporated into existing milestones without significantly expanding the prototype's scope.

## 1. Two hands, no inventory

**Priority: High · Milestones 2–4**

The physical inventory system has excellent storytelling potential, but everyday activities could become unnecessarily complicated for both players and NPCs.

Consider a resident holding a child's hand and carrying an umbrella who needs to open a door.

We should explicitly establish:

- Which interactions require a free hand, including doors, taps and cupboards.
- Whether simple interactions can be performed with occupied hands.
- That yen is represented by a personal balance accessible without a free hand.
- How characters temporarily put objects down, remember their location and retrieve them.
- What happens when no suitable placement position is available.

The AI will also need to consider what happens **after** completing a task. Otherwise, residents may finish drinking and spend the rest of the day carrying cups around.

**Suggested test:** A resident with both hands occupied successfully completes another everyday task without losing possessions or becoming stuck.

## 2. Godot authoring and simulation data

**Priority: High · Milestone 0**

The separation between Godot and the simulation is a good architectural decision. The content conversion process needs defining early.

- Use a small Godot headless conversion process to generate validated, versioned JSON.
- Have both the client and standalone runner consume the same generated data.
- Establish one authoritative source for tile coordinates, footprints, interaction points and persistent object identifiers.
- Keep visual sprite offsets independent from physical placement.
- Detect outdated or invalid generated content before launching.

**Suggested test:** Author a room containing a refrigerator in Godot and confirm that both the graphical client and headless runner agree on its position, obstruction and accessible interaction points.

## 3. Make resident behaviour understandable earlier

**Priority: High · Milestone 3**

The central experiment depends on players understanding why residents change their behaviour. Currently, much of the player-facing explanation arrives in Milestone 7.

Introduce minimal feedback alongside the first autonomous resident:

- A brief pause when something unexpected happens.
- Looking towards an empty placement position.
- A question mark or simple thought bubble.
- Occasional contextual remarks such as *"I'm sure I left it here..."*

These should reflect what the character actually knows.

**Suggested test:** Without using the developer inspector, can someone watching the displaced-cup scenario explain what the resident wanted, what went wrong and why they changed their plans?

This should become an early acceptance requirement.

## 4. What happens when there is no solution?

**Priority: High · Milestones 3–5**

The current cup scenario assumes a viable alternative exists. The more interesting technical problem occurs when it doesn't.

For example:

- The only cup is missing.
- Every bed is occupied.
- Someone is blocking the only accessible tap.
- The supermarket has completely run out of food.

Residents need bounded searches, temporary abandonment of goals, retry conditions and the ability to pursue other activities while a need remains unmet.

They should also avoid repeatedly checking the same empty cupboard without a reason to believe its contents have changed.

**Suggested test:** Remove every available cup and run the household for several hours. Residents should remain capable of other activities without entering endless search loops or acquiring magical knowledge.

## 5. Doorways, congestion and handholding

**Priority: High · Milestones 4–5**

Single-tile entrances can create surprisingly difficult navigation problems.

- Consider two-tile entrances for busy public buildings.
- Establish yielding, waiting and stepping-aside rules.
- Ensure temporary reservations cannot permanently obstruct navigation.
- Define how handholding characters pass through narrow entrances in single file.

**Suggested test:** A parent and child attempt to leave a house while another resident enters through the same single-tile doorway.

Everyone should eventually pass without teleporting, overlapping or becoming permanently stuck.

## 6. Observation mode and player control

**Priority: Medium · Milestone 1**

Clarify what happens to the player character when observation mode is active.

Suggested behaviour:

- Entering observation mode stops player movement.
- Movement and physical interaction inputs are disabled.
- Camera controls remain available.
- World time continues unless paused.
- Returning to the player requires fresh movement input.
- Information gained through observation does not automatically enter the character's journal or knowledge.

This also requires clarifying the existing regression scenario concerning player control during observation.

## 7. Prevent accidental omniscience through reservations

**Priority: High · Milestones 3–6**

The knowledge system could be undermined by the action planner or resource reservation system.

Imagine a resident deciding to buy bread from across town. If their plan immediately reserves the last loaf, the player standing beside it might be prevented from purchasing it. Alternatively, the resident might abandon their journey the instant someone buys it, despite having no way of knowing.

Long-term intentions should generally use believed information. Exclusive reservations should be short-lived and associated with physically imminent actions.

**Suggested test:** The player buys the last loaf while another resident is travelling to purchase it. The resident continues their journey until they plausibly discover the shortage.

## 8. Shopping, unpaid goods and absent employees

**Priority: Medium · Milestone 6**

Flexible employment creates some interesting edge cases at checkout.

- What happens when the cashier takes lunch?
- Can someone return unpaid merchandise to a shelf?
- What happens when someone cannot afford the goods they are holding?
- Can someone leave the supermarket with unpaid merchandise?
- How does a customer discover that a shelf with static artwork is empty?

We don't need a complete crime or shoplifting system yet, but we do need consistent rules that prevent goods, ownership and money from becoming stuck in unresolved transactions.

## 9. Paused conversations and physical actions

**Priority: Medium · Milestones 4–7**

Conversations pause world time, while physical actions have durations and require simulation time to advance.

This creates a potential deadlock if a conversation requests a physical action, such as handing someone an item, and waits for it to complete.

A simple solution would be for dialogue to queue agreed physical actions, which are revalidated and performed once simulation time resumes.

**Suggested test:** Offer someone a cup through dialogue while manually paused. Closing the conversation preserves the pause, and resuming performs the transfer exactly once.

## 10. Time compression and readability

**Priority: Medium · Milestones 1–3**

With a 60-minute game day, the proposed speeds produce the following:

| Speed | Real time per game hour | Real time per game day |
|---|---:|---:|
| 1× | 150 seconds | 60 minutes |
| 2× | 75 seconds | 30 minutes |
| 4× | 37.5 seconds | 15 minutes |
| 8× | 18.75 seconds | 7.5 minutes |

At 8× speed, a ten-minute game activity lasts just over three real seconds.

We should test whether players can comfortably follow residents, notice failed expectations, interrupt movement and understand unfolding situations at each speed.

Consider keeping important visual feedback visible for a minimum amount of real time, independently of simulation speed.

## 11. The player's first morning

**Priority: High · Design clarification**

The plan describes the residents' lives in considerable detail, but the player's immediate experience remains comparatively undefined.

We should establish:

- Whether the player experiences the same five needs.
- What food and essential supplies the inherited cottage contains.
- How the player discovers opportunities to earn money.
- Whether residents react to someone entering their home or moving their possessions.
- How the player naturally encounters their first meaningful consequence.

The player needs opportunities to discover the simulation through ordinary life, without relying on developer knowledge or deliberately interfering with strangers' belongings.

This doesn't require a formal tutorial or quest system.

A neighbour, a shared activity, an everyday purchase or a simple request could provide an initial reason to engage with the town.

---

## Recommended additions to the milestone checks

| Milestone | Additional acceptance check |
|---|---|
| **0 — Foundation** | Client and runner agree on generated physical world data. |
| **1 — Cottage** | Observation controls cannot accidentally move or interact through the player character. |
| **2 — Physical world** | Full hands and unavailable placement positions are handled gracefully. |
| **3 — First resident** | Behaviour is understandable without developer tools; impossible goals do not create loops. |
| **4 — Household** | Residents manage possessions across repeated daily routines and resolve doorway congestion. |
| **5 — Town** | Extended simulations identify resource exhaustion, congestion and permanently unmet needs. |
| **6 — Working life** | Unavailable employees, abandoned purchases and contested stock produce consistent outcomes. |
| **7 — Social lives** | Dialogue, physical actions and knowledge remain consistent across pause and resume. |
| **8 — Evaluation** | Compare what happened, what residents believed and what the player understood. |

## Overall recommendation

Keep the existing architecture and milestone structure. Most of these issues can be addressed through clearer rules and additional acceptance tests.

The most important change would be to bring part of Milestone 8's evaluation forward into Milestone 3.

**As soon as the first autonomous resident exists, we should be testing whether watching them is interesting, understandable and capable of telling a small story.**

If that works with one resident, a cup and a cupboard, we have something worth expanding into a town of twenty.

---

Personally, I'd pay particular attention to **#4, #7 and #11**. Those are the ones I think could quietly undermine the entire concept even if everything else is technically working.

The reservation problem in particular is sneaky. We could spend considerable effort building a believable knowledge and memory system, only for the navigation or action planner to accidentally give everyone telepathy.

I've kept this as a copy-ready feedback document here, leaving the original prototype plan unchanged.