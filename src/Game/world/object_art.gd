@tool
extends RefCounted
## Cardinal views of the original seaside furniture.
## Facing values: 0 south, 1 west, 2 north, 3 east.

# A painted approach on these objects identifies the working side. Other
# objects, such as a table, can use a different edge when one is blocked.
const FRONT_ACCESS := ["kitchen_sink", "chair", "bench", "wardrobe", "cupboard", "fountain"]

const BED := [
	preload("res://assets/original/seaside/bed.png"),
	preload("res://assets/original/seaside/directional/bed_1.png"),
	preload("res://assets/original/seaside/directional/bed_2.png"),
	preload("res://assets/original/seaside/directional/bed_3.png"),
]
const FUTON := [
	preload("res://assets/original/seaside/futon.png"),
	preload("res://assets/original/seaside/directional/futon_1.png"),
	preload("res://assets/original/seaside/directional/futon_2.png"),
	preload("res://assets/original/seaside/directional/futon_3.png"),
]
const BENCH := [
	preload("res://assets/original/seaside/bench.png"),
	preload("res://assets/original/seaside/directional/bench_1.png"),
	preload("res://assets/original/seaside/directional/bench_2.png"),
	preload("res://assets/original/seaside/directional/bench_3.png"),
]
const CHAIR := [
	preload("res://assets/original/seaside/chair.png"),
	preload("res://assets/original/seaside/directional/chair_1.png"),
	preload("res://assets/original/seaside/directional/chair_2.png"),
	preload("res://assets/original/seaside/directional/chair_3.png"),
]
const COUNTER := [
	preload("res://assets/original/seaside/counter.png"),
	preload("res://assets/original/seaside/directional/counter_1.png"),
	preload("res://assets/original/seaside/directional/counter_2.png"),
	preload("res://assets/original/seaside/directional/counter_3.png"),
]
const CUPBOARD := [
	preload("res://assets/original/seaside/cupboard.png"),
	preload("res://assets/original/seaside/directional/cupboard_1.png"),
	preload("res://assets/original/seaside/directional/cupboard_2.png"),
	preload("res://assets/original/seaside/directional/cupboard_3.png"),
]
const PARTITION := [
	preload("res://assets/original/seaside/partition.png"),
	preload("res://assets/original/seaside/directional/partition_1.png"),
	preload("res://assets/original/seaside/directional/partition_2.png"),
	preload("res://assets/original/seaside/directional/partition_3.png"),
]
const WARDROBE := [
	preload("res://assets/original/seaside/wardrobe.png"),
	preload("res://assets/original/seaside/directional/wardrobe_1.png"),
	preload("res://assets/original/seaside/directional/wardrobe_2.png"),
	preload("res://assets/original/seaside/directional/wardrobe_3.png"),
]
const TABLE := [
	preload("res://assets/original/seaside/table.png"),
	preload("res://assets/original/seaside/directional/table_1.png"),
	preload("res://assets/original/seaside/directional/table_2.png"),
	preload("res://assets/original/seaside/directional/table_3.png"),
]
const KITCHEN_SINK := [
	preload("res://assets/original/seaside/sink.png"),
	preload("res://assets/original/seaside/directional/kitchen_sink_1.png"),
	preload("res://assets/original/seaside/directional/kitchen_sink_2.png"),
	preload("res://assets/original/seaside/directional/kitchen_sink_3.png"),
]
const POT := [
	preload("res://assets/original/seaside/pot.png"),
	preload("res://assets/original/seaside/directional/pot_1.png"),
	preload("res://assets/original/seaside/directional/pot_2.png"),
	preload("res://assets/original/seaside/directional/pot_3.png"),
]
const FOUNTAIN := preload("res://assets/original/seaside/fountain.png")

const DIRECTIONAL := {
	"bed": BED,
	"futon": FUTON,
	"bench": BENCH,
	"chair": CHAIR,
	"counter": COUNTER,
	"cupboard": CUPBOARD,
	"partition": PARTITION,
	"wardrobe": WARDROBE,
	"table": TABLE,
	"kitchen_sink": KITCHEN_SINK,
	"pot": POT,
}


static func texture(kind: String, facing: int) -> Texture2D:
	if kind == "fountain":
		return FOUNTAIN
	if not DIRECTIONAL.has(kind):
		return null
	return DIRECTIONAL[kind][posmod(facing, 4)]
