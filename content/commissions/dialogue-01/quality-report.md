# Dialogue 01 — quality report

**855 entries · 1116 individual lines · 0 structural errors.**

## Collections

| Collection | Entries | Target | Current candidates | Future |
|---|---:|---:|---:|---:|
| 01 Everyday Greetings | 65 | 400 | 48 | 17 |
| 02 Physical Needs | 90 | 500 | 90 | 0 |
| 03 Physical Objects | 65 | 400 | 65 | 0 |
| 04 Household Conversations | 53 | 500 | 37 | 16 |
| 05 Family Conversations | 79 | 800 | 49 | 30 |
| 06 Public Encounters | 32 | 400 | 20 | 12 |
| 07 Weather And Time | 52 | 500 | 37 | 15 |
| 08 Environmental Observations | 51 | 600 | 12 | 39 |
| 09 Leisure And Interests | 52 | 400 | 33 | 19 |
| 10 Player Conversation | 70 | 600 | 16 | 54 |
| 11 Invitations And Refusals | 33 | 400 | 9 | 24 |
| 12 Companionship | 42 | 250 | 33 | 9 |
| 13 Borrowing And Ownership | 25 | 250 | 8 | 17 |
| 14 Shopping And Local Services | 50 | 400 | 0 | 50 |
| 15 Employment | 30 | 400 | 0 | 30 |
| 16 Friendship And Familiarity | 33 | 500 | 0 | 33 |
| 17 Quiet Emotional Moments | 33 | 250 | 3 | 30 |
| **Total** | **855** | **7550** | **460** | **395** |

## Format

| Value | Entries |
|---|---:|
| `ambient` | 421 |
| `exchange` | 260 |
| `player_response` | 73 |
| `thought` | 101 |

## Voice

| Value | Entries |
|---|---:|
| `neutral` | 253 |
| `warm` | 59 |
| `reserved` | 83 |
| `cheerful` | 13 |
| `blunt` | 41 |
| `dry` | 81 |
| `shy` | 34 |
| `anxious` | 16 |
| `playful` | 54 |
| `formal` | 21 |
| `relaxed` | 36 |
| `proud` | 29 |
| `gruff` | 35 |
| `curious` | 65 |
| `absent_minded` | 11 |
| `stoic` | 19 |
| `talkative` | 5 |

## Relationship

| Value | Entries |
|---|---:|
| `any` | 641 |
| `stranger` | 10 |
| `acquaintance` | 9 |
| `housemate` | 61 |
| `parent` | 18 |
| `child` | 12 |
| `grandparent` | 9 |
| `grandchild` | 7 |
| `sibling` | 17 |
| `partner` | 8 |
| `caregiver` | 13 |
| `dependant` | 7 |
| `friend` | 18 |
| `close_friend` | 9 |
| `neighbour` | 7 |
| `colleague` | 9 |

## Status

| Value | Entries |
|---|---:|
| `current_candidate` | 460 |
| `future` | 395 |

## Permitted life stages

An entry may count in more than one stage.

| Stage | Speaker | Listener |
|---|---:|---:|
| child | 525 | 311 |
| teen | 479 | 359 |
| adult | 633 | 463 |
| elder | 643 | 463 |
| No listener | — | 361 |

## Repetition and length

Counts are groups, with extra occurrences beyond the first. Normalised counts include exact matches.

| Duplicate check | Groups | Extra occurrences |
|---|---:|---:|
| Exact entries | 0 | 0 |
| Normalised entries | 0 | 0 |
| Exact individual lines | 0 | 0 |
| Normalised individual lines | 0 | 0 |

**Potential near-duplicate line pairs: 1.** Similarity ≥ 87% after case, punctuation and spacing normalisation; checks span collections. Lines under 12 normalised characters still get exact/normalised checks.

- 93%: `service_food_order_item_001:1` “could i have the item_name please” / `ownership_loan_ask_back_001:1` “could i have the item_name back please”

**Over preferred length: 0 lines**, measured with sample placeholder values.


## Representative dialogue

- `object_missing_cup_002` (current_candidate): “How can I remember it so clearly?”
- `household_kitchen_share_003` (current_candidate): “I've got my elbows in. Look.” / “That is very considerate of them.”
- `family_sibling_adult_001` (current_candidate): “You can tell me what you think, you know.” / “I'm deciding how much of it to tell you.”
- `player_topic_how_are_you_fine_004` (current_candidate): “I'm in no hurry to be doing any better than this.”
- `companion_handhold_decline_preference_001` (future): “No thanks. I'd rather not hold hands.”
- `friendship_friend_reconcile_002` (future): “I'd like to talk about it without trying to win.” / “I don't know where to start.” / “We can start with what we're both here for.”

## Known limitations

- This is a first library pass below the aspirational targets. Counts reflect authored variants rather than generated permutations.
- Current candidates need integration and in-context playtesting. Future requirements are explicit proposals; no new state is persisted by this commission.
- String similarity is a review aid. It misses some repeated meanings and can flag deliberately short conversational echoes. Rendering length varies with placeholder values.
- [Representative samples and context checks](review-samples.md) provide a manual review pass across all collections.
