@tool
extends RefCounted
## Baked Harbour cottage roof/front pairs, drawn at 176 × 160 with a door
## anchor at (80, 144). Preloads keep the same textures available in the editor
## and in exported games.

const TEXTURES := [
	[
		preload("res://assets/original/locales/facade_kit_0_0.png"),
		preload("res://assets/original/locales/facade_kit_0_1.png"),
		preload("res://assets/original/locales/facade_kit_0_2.png"),
	],
	[
		preload("res://assets/original/locales/facade_kit_1_0.png"),
		preload("res://assets/original/locales/facade_kit_1_1.png"),
		preload("res://assets/original/locales/facade_kit_1_2.png"),
	],
	[
		preload("res://assets/original/locales/facade_kit_2_0.png"),
		preload("res://assets/original/locales/facade_kit_2_1.png"),
		preload("res://assets/original/locales/facade_kit_2_2.png"),
	],
]


static func texture(roof_style: int, front_style: int) -> Texture2D:
	var roof := roof_style if roof_style >= 0 and roof_style < TEXTURES.size() else 0
	var fronts: Array = TEXTURES[roof]
	var front := front_style if front_style >= 0 and front_style < fronts.size() else 0
	return fronts[front]
