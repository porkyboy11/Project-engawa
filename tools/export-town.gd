extends SceneTree
## Headless bridge: export only authored cells, never editor-only previews.

func _initialize() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	var warnings: PackedStringArray = town.paint_warnings()
	if not warnings.is_empty():
		printerr(warnings[0])
		town.free()
		quit(1)
		return
	var data := JSON.stringify(town.snapshot(), "  ") + "\n"
	town.free()
	var out := FileAccess.open("res://content/authored/town.json", FileAccess.WRITE)
	if not out:
		printerr("Could not write town.json: ", FileAccess.get_open_error())
		quit(1)
		return
	out.store_string(data)
	out.close()
	print("Exported world/town.tscn for the standalone simulation.")
	quit()
