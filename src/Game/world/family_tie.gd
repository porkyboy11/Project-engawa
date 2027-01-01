@tool
class_name FamilyTie
extends Resource
## One authored direct family or caregiving fact between two residents.
##
## Add these to Town -> Family ties. Each tie stores one fact, not two editable
## copies: sibling and partner are symmetric, and parent, grandparent and
## caregiver read in the direction from_id -> to_id. Endpoints are stable
## resident IDs from the scene, never export suffixes that were added to make a
## copied resident unique. Built-in ties for Aki, Mio, Hana and Sachi belong to
## the simulation and are not authored here.

const KINDS := ["parent", "grandparent", "sibling", "partner", "caregiver"]
const SYMMETRIC_KINDS := ["sibling", "partner"]

## Stable resident ID of the first person, for example "yui".
@export_placeholder("e.g. yui")
var from_id := ""
## The direct link from the first person to the second.
@export_enum("parent", "grandparent", "sibling", "partner", "caregiver") var kind := "parent"
## Stable resident ID of the second person, for example "taro".
@export_placeholder("e.g. taro")
var to_id := ""

func _init() -> void:
	# Inline ties in Town stay independent if the Town node itself is copied.
	resource_local_to_scene = true

static func is_valid_kind(text: String) -> bool:
	return text in KINDS

static func is_symmetric(text: String) -> bool:
	return text in SYMMETRIC_KINDS
