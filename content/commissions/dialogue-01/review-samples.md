# Dialogue 01 — review samples

Selected from the delivered files. The IDs point to full records, including the requirements and exclusions. **C** is a current candidate; **F** needs future context or interaction support. A slash separates turns; quotes here preserve the raw substitutions for review.

| Collection | Entry | Spoken line, response or thought | Context to check |
|---|---|---|---|
| 01 Greetings | `greeting_first_meeting_005` **F** | “I was going to wave, but I left it a bit late.” / “You can still say hello.” | The meeting is pair-specific; the current global greeting count isn't evidence. |
| 01 Greetings | `greeting_player_local_003` **C** | “Hello. Did you come to talk to me?” | Local Talk from a child, with no assumed meeting history. |
| 02 Needs | `need_boredom_002` **C** | “Walking backwards would count as a new thing.” | This is a private thought. It doesn't start a new activity. |
| 03 Objects | `object_missing_cup_002` **C** | “How can I remember it so clearly?” | The speaker's own remembered placement was contradicted by a local inspection. |
| 04 Household | `household_kitchen_share_003` **C** | “I've got my elbows in. Look.” / “That is very considerate of them.” | Shared kitchen access, independent of relation or affection. |
| 05 Family | `family_sibling_adult_001` **C** | “You can tell me what you think, you know.” / “I'm deciding how much of it to tell you.” | Direct adult sibling tie, with no co-residence assumed. |
| 05 Family | `family_partner_new_001` **F** | “I still don't know what to do with my hands.” / “You can leave them where they are.” | Both are adults or elders; the new relationship and welcome affection are separately established. |
| 06 Public | `public_path_ask_pass_004` **C** | “Can I get through on this side?” | The other person is in the next actual local route step. No successful passage is implied. |
| 07 Weather | `atmosphere_weather_mist_003` **C** | “Not much point looking far just now.” | Local outdoor mist is currently visible in the effective weather. |
| 08 Scenery | `scenery_plants_hydrangeas_002` **F** | “Is that one flower or a lot of little ones?” | Requires a locally visible, identified hydrangea; no generic garden fallback. |
| 09 Leisure | `leisure_book_progress_003` **C** | “Right, page {page}. That's where I am.” | The exact page belongs to this reader, who is reading their actual book. |
| 10 Player | `player_topic_how_are_you_fine_004` **C** | “I'm in no hurry to be doing any better than this.” | Existing topic, with no pressing hunger, thirst or fatigue. |
| 11 Invitations | `invitation_generic_reconsider_002` **F** | “I might have said no a bit quickly.” | The same proposal is still open, and the speaker has reconsidered. |
| 12 Escorted walk | `companion_walk_dependant_001` **C** | “Can I count my steps all the way home?” | Real local caregiver link on the route to their shared home. Counting is a request, not a new system. |
| 13 Borrowing | `ownership_mug_permission_001` **C** | “Yes, you can use the mug. The table's where it goes back.” | After the specific existing loan succeeds. The line doesn't place the mug or confer ownership. |
| 14 Services | `service_shelf_empty_003` **F** | “Well, that's one fewer thing to choose from.” | Actual local shelf inspection. No knowledge of stock in storage. |
| 15 Employment | `work_colleague_problem_002` **F** | “I think we've made the easy part quite complicated.” / “Can we try the plain version?” | Both colleagues know the same actual workplace issue. |
| 16 Friendship | `friendship_friend_reconcile_002` **F** | “I'd like to talk about it without trying to win.” / “I don't know where to start.” / “We can start with what we're both here for.” | Real disagreement, both willing to discuss it, future three-turn presenter. No automatic forgiveness. |
| 17 Quiet moments | `emotion_moment_ordinary_002` **C** | “I didn't have to win anything for that to be nice.” | A solitary child enjoying an actual leisure moment. No history of a contest. |

## Pass notes

- **Early collections:** The review separated a missing item, a failed pickup, a full surface and an exhausted search. Text about drinking and putting things back requires successful actions. A repeat between a housemate's evening reply and a partner's reply was rewritten rather than hidden by punctuation.
- **Relationships and place:** The directed role, other participant's age range and personal knowledge matter independently, particularly for a cross-home relative, a non-parent caregiver and relatives who happen to share housing. The atmosphere batch uses applied visible effects; weather doesn't establish a wet person, a clock doesn't establish a visible sun disk, and shore leisure never establishes a found shell.
- **Later concepts:** Requests are distinct from activity changes and transaction results. The handhold refusal for a busy person can use a current outcome; a free choice to decline needs future response support. Workplace arrival, payment, change and delivery each have their own evidence. Personal memories name no permanent backstory.
- **Repetition review:** The flagged menu order and the request for a borrowed item back use similar polite phrasing. They serve different events and are in separate cooldown groups; both were kept.
