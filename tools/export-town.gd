extends SceneTree
## Headless bridge: export only authored cells, never editor-only previews.
## The snapshot is normalized to the auto bounds, so the upper-left painted
## corner becomes (0, 0) and every marker moves with it.

func _initialize() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	var warnings: PackedStringArray = town.paint_warnings()
	if not warnings.is_empty():
		printerr(warnings[0])
		town.free()
		quit(1)
		return
	var snapshot: Dictionary = town.snapshot()
	var data := JSON.stringify(snapshot, "  ") + "\n"
	town.free()
	var out := FileAccess.open("res://content/authored/town.json", FileAccess.WRITE)
	if not out:
		printerr("Could not write town.json: ", FileAccess.get_open_error())
		quit(1)
		return
	out.store_string(data)
	out.close()
	print("Exported world/town.tscn for the standalone simulation (%d × %d tiles)." % [
		(snapshot.ground[0] as String).length(), snapshot.ground.size()])
	quit()
