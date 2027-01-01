@tool
class_name ResidentSpec
extends Resource
## One authored resident of an extra cottage's household.
##
## Select a cottage in Town, open the Household group and add Resident Specs to
## its Residents array. Specs are stored inside the scene and are local to scene,
## so every copy/instance of the cottage gets its own independent residents.
##
## Rules checked by the cottage and Town warnings:
##   * Only extra cottages hold authored households. The three built-in homes
##     keep their simulation profiles.
##   * The room must export objects named "table" and "kitchen_sink".
##   * Each resident needs a stable Resident ID, a Display Name and its own Bed
##     ID naming a bed or futon object in the same room.

const ID_PATTERN := "^[a-z][a-z0-9_]*$"
const INTERESTS := ["garden", "shore"]
const LIFE_STAGES := ["child", "teen", "adult", "elder"]
const DEFAULT_LIFE_STAGE := "adult"
const MIN_AGE := 5
const MAX_AGE := 120
const MAX_FOOD := 36
const MAX_APPEARANCE := 10
const MAX_NEED := 100
const DEFAULT_HUNGER := 30
const DEFAULT_THIRST := 35
## Built-in homes and residents belong to the simulation, not to authored households.
const CORE_ROOM_IDS := ["engawa_cottage_kitchen", "next_door", "third_cottage"]
const CORE_RESIDENT_IDS := ["traveller", "neighbour", "mio", "hana", "sachi"]

## Stable identity used by the simulation and saves: lowercase letters, digits
## and underscores, starting with a letter (for example "yui" or "taro_2").
## Must be unique across the town and cannot reuse a built-in resident ID.
@export_placeholder("e.g. yui")
var resident_id := ""
## Name shown when talking to or observing this resident.
@export_placeholder("e.g. Yui")
var display_name := ""
## Object ID of this resident's own bed or futon in the same cottage, for
## example "bed" or "futon". No two residents may share the same bed.
@export_placeholder("bed or futon")
var bed_id := ""
## Sprite appearance index, 0..10.
@export_range(0, MAX_APPEARANCE, 1) var appearance := 0
## "garden" prefers pastimes at home; "shore" prefers the beach.
@export_enum("garden", "shore") var interest := "garden"
## Starting hunger: 0 is full, 100 is hungry.
@export_range(0, MAX_NEED, 1) var hunger := DEFAULT_HUNGER
## Starting thirst: 0 is quenched, 100 is thirsty.
@export_range(0, MAX_NEED, 1) var thirst := DEFAULT_THIRST
## Life stage: "child", "teen", "adult" or "elder". It chooses routines and
## presentation only; it does not choose a bed, parent, occupation or frailty.
@export_enum("child", "teen", "adult", "elder") var life_stage := DEFAULT_LIFE_STAGE
## Authored age in years: 0 means unset, otherwise 5..120. No ageing clock.
@export_range(0, MAX_AGE, 1) var age := 0
## Optional occupation label. Empty by default; it does not assign a job,
## workplace or shift.
@export var occupation := ""
## Opt in to seeded variation within this resident's chosen leisure preference.
@export var vary_leisure := false
## Opt in to seeded variation of this resident's starting needs.
@export var vary_needs := false

func _init() -> void:
	# PackedScene instancing localizes these specs, so two copies of a saved
	# cottage never share the same resident resource.
	resource_local_to_scene = true

## True for a stable ID: lowercase a-z first, then a-z, 0-9 or underscore.
static func is_valid_id(text: String) -> bool:
	if text.is_empty():
		return false
	var first := text.unicode_at(0)
	if first < 97 or first > 122:
		return false
	for index in range(1, text.length()):
		var code := text.unicode_at(index)
		if (code >= 97 and code <= 122) or (code >= 48 and code <= 57) or code == 95:
			continue
		return false
	return true
