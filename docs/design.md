# A life in a changing world

> **Historical concept.** This is the earlier fantasy and timber-trade experiment. The current coastal prototype, its scope and its roadmap live in the [Project Engawa master document](Project-Engawa.md).

## Creative direction

Medieval fantasy with a Japanese RPG sensibility. Three-quarter top-down pixel art: look down onto the path while seeing the faces of characters and the fronts of houses. Aim for hand-placed details, layered foliage and strong contrasts between open daylight and lamplit interiors. Camera angle does not dictate grid movement or turn order.

Begin as one person. A party and a hamlet are possible extensions of that life. A resident should remain the same person when they join a party, move home or take a job. New construction needs a site, materials, a builder and time. This applies to the player's projects and to inhabitants' projects.

## Proposed first playable slice: the last timber order

**Question:** Can a player discover an opportunity, change a settlement through trade, and understand why their next trip might lose money?

- One hand-made forest settlement, one desert settlement and a short journey between them. One controllable traveller with limited cargo and a purse.
- A few households need homes. A named carpenter can build them but needs timber. The player can buy a load in the forest and offer it at the destination. The buyer can decline excess stock.
- Show progress on the ground: a marked plot, a frame, then an occupied house. Consume the materials and the carpenter's work time even when the player is elsewhere.
- Once the waiting households move in, hearths still burn fuel. A small standing order might suit a passing traveller but no longer pay for a dedicated trip.
- Let the player learn why through an order book and a short authored conversation. The carpenter should be able to name the family that moved in. Dialogue should reflect actual events, not force the market to change.

**Playtest:** Ask someone to decide whether to buy another cartload and explain why. A correct price curve is of little use if the player thinks prices fell arbitrarily.

## What the experiment actually tests

`experiments/timber_route.gd` starts with two homes and four households. Every four households (rounded up) burn one log a day. The buyer wants two days of fuel plus four logs per unstarted home, less stock in the yard. One carpenter can work on one house at a time for two days. Timber is committed when construction starts.

The buyer offers three coins plus a shortage premium of up to eight coins per log, recalculated after each log. Forest timber costs three coins each; a dedicated trip costs six. A test trader brings up to four logs to order each morning, even if the trip is unprofitable. A negative return is a signal to stop, not a rule that forces trade to end.

These are test values, not balance decisions. The test compares a stable population with another household arriving, and checks what happens without timber or labour. It assumes an available supplier and a solvent buyer. It does **not** establish a sustainable economy: budgets, earnings, forest production, competing carriers and migration decisions are still missing.

## Later possibilities, not first-slice requirements

- **History:** seed households, occupations and ties, then run a short period of the same simulation before arrival. Keep a few consequential events with the people involved. Start with a season, not a thousand years.
- **Relationships:** let a trait alter a choice. A cautious carpenter might require a deposit after an unpaid job. A friend might vouch for the buyer. Use authored portrait scenes for moments worth lingering on.
- **A hamlet:** invite people with their own ties and livelihoods. Reuse the construction and housing rules from the desert town rather than introducing free settlement upgrades.
- **Party:** decide how companions follow, share cargo and choose whether to stay. Avoid making followers a prerequisite for solo play.

## Decisions still open

How does time pass when the player stands still? How much of the setting is hand-made versus seeded? Which aspects of the Japanese influence matter most: character art, folklore, daily customs, humour, or something else?
