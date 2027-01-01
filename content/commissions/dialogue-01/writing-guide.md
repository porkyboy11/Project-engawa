# Writing and context guide

## Write for an immediate reason to speak

Start with the moment: someone has only half a hand free, the second person isn't leaving room at the sink, an expected cup is missing, a teen wants company without explaining why. Let the other person respond to the intent or the awkwardness. Stop when the turn feels complete. A line doesn't need to teach a mechanic, charm the player or sum up life on the island.

- Use contemporary English as in a localisation: contractions, interruptions and the occasional partial sentence. Prefer plain words to decorative local colour. The town is Japanese without needing stock phrases or a cultural explanation in every conversation.
- Let errands and manners carry character. People can ask for room, be pleased to be left alone, say the wrong thing or decline. Specific nouns work when grounded in local evidence. A minor unspoken motive is often enough.
- Aim for 2–9 words and about 55 characters in ambient speech; two turns under 70 characters each for ordinary exchanges. Give player responses up to a few short sentences under 180 characters. Keep thoughts brief and private. Test actual bound strings in the interface.
- Distinguish playfulness and teasing from humiliation. Teasing, welcome affection and deliberate shared silence have their own gates. Keep romance to partners with both parties adult/elder; use an explicit welcome condition.

## Read the records

- `self` is always the resident whose register and viewpoint are selected. `other` is the second resident in an exchange. `player` is a reserved actor identifier; this pass never writes words into the player's mouth. A `player_response` records only `self`, after the player selects a topic or action. Directed ambient speech can have a listener; a thought never does.
- Relationship is read **from `self` to the listener**: `parent` means self is the listener's parent, `child` the inverse, and so on for grandparents and caregivers. Sibling/partner are symmetric. `any` does not prove familiarity. Housemates share an assigned home; a related pair may also qualify as housemates without making either relationship dependent on the other. A caregiver is a separately authored role.
- `requires` is all-of; any true `excludes` condition blocks selection. An unresolved required fact is a non-match. Resolve exclusions before offering a line; all entries exclude a sleeping speaker. Catalogues list shared event floors; the actual entry is authoritative and can add format- or variant-specific requirements. An unbound token blocks the entry.
- Use `cooldown_group` with the actor or pair, not the entry ID, when tracking repetition. For instance, multiple ways of yielding share `make_room`, and a fountain sip and a generic drink reaction share `drink_done`. Rank specificity before weighting (mug loan over generic object talk) and choose one reaction to one moment. Don't fire a background greeting over an exchange already in progress.
- IDs identify authored takes, not presentation order or voices. Keep them stable through wording fixes. For a new take allocate the next unused event suffix; don't recycle removed IDs. Tags are topical filters, not factual conditions. The default weight is 1.
- Use an ephemeral action/inspection snapshot for a just-occurred beat. Capture contradictory personal expectations before the inspection replaces the sighting. Never re-fire old action results on load. Suggested clock bands for review: morning 05:30–10:59 (early morning is the 05:30–07:59 subset), midday 11:00–12:59, afternoon 13:00–17:29, evening 17:30–21:59, late evening 22:00–23:59. Dawn, sunset and dusk also require the appropriate visible presentation; choose one where they overlap. These are proposed content bands, not game settings.

## Evidence boundaries

| The speaker wants to say… | What must be established |
|---|---|
| “I thought the cup was here.” | Speaker expected this cup and personally checked the proper reachable table or open cupboard. No attribution and no live lookup of the missing object. |
| “I've got water in it now.” | The fill actually committed on the person's vessel at the sink. Fountain dialogue about drinking needs both fill and drink, in that order, for the same vessel. |
| “Here we are. Home.” | Actual arrival at the shared home, not a route that ended because of an obstruction or need. |
| “That's a nice patch of flowers.” | A flower bed is perceptible to this speaker now; visual material needs an appropriate binding. A decoration, location name or pastime by itself supplies no inventory or ownership. |
| “Thanks for putting it back.” | Physical return occurred and this speaker directly saw this listener do it. A local placement can succeed without the owner's knowledge. |
| “I was going to fill the silence.” | A live, welcome shared lull, separately supported for both people. Family membership never proves comfort. |

Write future responses around a concrete signal you can describe to an integrator. A reply doesn't create a shell, fill a vessel, grant stock to a shop, move an item, change its owner, deliver a promise, or remember anything for a resident. Support replies with first-person needs and records; avoid borrowing the player or inspector's knowledge. Gate arriving, finishing, paying and granting permission on the relevant action or state. A wish, invitation or request may be expressed, but any accepted action has to proceed through its own checks.
