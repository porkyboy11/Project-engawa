@tool
extends RefCounted
## All authored changes use the Town scene's native editor undo history.

const PLACEMENT := preload("placement.gd")


static func make_item(town: Node2D, parent: Node2D, type: int, facing: int, cell: Vector2i, offset: Vector2i, id: String, label: String) -> Node2D:
	var script := _script_for(town, parent)
	if script == null:
		return null
	var item := Node2D.new()
	item.set_script(script)
	item.name = id
	item.furniture_type = type
	item.facing = facing
	item.object_id = id
	item.object_label = label
	item.interaction_offset = offset
	item.position = Vector2(cell * PLACEMENT.CELL)
	return item


static func place(undo: EditorUndoRedoManager, town: Node2D, additions: Array[Dictionary], action: String) -> void:
	undo.create_action(action, UndoRedo.MERGE_DISABLE, town, true)
	for addition in additions:
		var parent: Node2D = addition.parent
		var item: Node2D = addition.item
		undo.add_do_method(parent, &"add_child", item, true)
		undo.add_do_property(item, &"owner", town)
		undo.add_undo_method(parent, &"remove_child", item)
		undo.add_undo_property(item, &"owner", null)
		undo.add_do_reference(item)
	undo.commit_action()


static func move(undo: EditorUndoRedoManager, town: Node2D, item: Node2D, parent: Node2D, cell: Vector2i, facing: int, offset: Vector2i, action: String) -> bool:
	var source := item.get_parent()
	var script := _script_for(town, parent)
	if script == null:
		return false
	var old_script: Script = item.get_script()
	var old_position := item.position
	var old_facing: int = item.facing
	var old_offset: Vector2i = item.interaction_offset
	var type: int = item.furniture_type
	var label: String = item.object_label
	var new_position := Vector2(cell * PLACEMENT.CELL)
	if source == parent and old_position == new_position and old_facing == facing and old_offset == offset:
		return true

	undo.create_action(action, UndoRedo.MERGE_DISABLE, town, true)
	if source == parent:
		if item.owner != town and not town.is_editable_instance(parent):
			undo.add_do_method(town, &"set_editable_instance", parent, true)
			undo.add_undo_method(town, &"set_editable_instance", parent, false)
		_properties(undo.add_do_property, item, new_position, facing, offset)
		_properties(undo.add_undo_property, item, old_position, old_facing, old_offset)
	else:
		var old_owner := item.owner
		var previous := _move_state(source, old_owner, old_script, item.name, item.object_id, old_position, old_facing, old_offset, item.get_index())
		if old_owner != town:
			_localize(undo, town, source)
			previous.owner = town # Prefab ownership is recovered after this step on undo.
		var id := PLACEMENT.id_for(town, item)
		var target_name := StringName(id) if parent.has_node(NodePath(item.name)) else item.name
		var next := _move_state(parent, town, script, target_name, id, new_position, facing, offset, -1)
		var mutation := MoveMutation.new()
		mutation.type = type
		mutation.label = label
		# Keep the transient detach/attach inside one call: Godot's editor history
		# resolves the item relative to the scene after every registered operation.
		undo.add_do_method(mutation, &"apply", item, next)
		undo.add_undo_method(mutation, &"apply", item, previous)
	undo.commit_action()
	return true


static func erase(undo: EditorUndoRedoManager, town: Node2D, item: Node2D) -> void:
	var parent := item.get_parent()
	var old_index := item.get_index()
	var old_owner := item.owner
	undo.create_action("Delete %s" % PLACEMENT.title(item.furniture_type), UndoRedo.MERGE_DISABLE, town, true)
	if old_owner != town:
		_localize(undo, town, parent)
		old_owner = town
	undo.add_do_property(item, &"owner", null)
	undo.add_do_method(parent, &"remove_child", item)
	undo.add_undo_method(parent, &"move_child", item, old_index)
	undo.add_undo_property(item, &"owner", old_owner)
	undo.add_undo_method(parent, &"add_child", item, true)
	undo.add_undo_reference(item)
	undo.commit_action()


static func _properties(register: Callable, item: Node2D, position: Vector2, facing: int, offset: Vector2i) -> void:
	register.call(item, &"position", position)
	register.call(item, &"facing", facing)
	register.call(item, &"interaction_offset", offset)


static func _script_for(town: Node2D, parent: Node2D) -> Script:
	if parent != town:
		return PLACEMENT.cottage_script()
	if ResourceLoader.exists(PLACEMENT.OUTDOOR_PATH):
		return load(PLACEMENT.OUTDOOR_PATH) as Script
	return null


static func _move_state(parent: Node, owner: Node, script: Script, name: StringName, id: String, position: Vector2, facing: int, offset: Vector2i, index: int) -> Dictionary:
	return {
		"parent": parent, "owner": owner, "script": script, "name": name, "id": id,
		"position": position, "facing": facing, "offset": offset, "index": index,
	}


static func _localize(undo: EditorUndoRedoManager, town: Node2D, house: Node) -> void:
	# Editable Children saves property overrides but cannot serialize removal of a
	# prefab child. Make the house local within the same undoable structural edit.
	var source_path := house.scene_file_path
	var was_editable := town.is_editable_instance(house)
	undo.add_do_method(town, &"set_editable_instance", house, false)
	undo.add_do_property(house, &"scene_file_path", "")
	undo.add_undo_method(town, &"set_editable_instance", house, was_editable)
	undo.add_undo_property(house, &"scene_file_path", source_path)
	for child in house.find_children("*", "", true, false):
		if child.owner == house:
			undo.add_do_property(child, &"owner", town)
			undo.add_undo_property(child, &"owner", house)


class MoveMutation extends RefCounted:
	var type: int
	var label: String

	func apply(item: Node2D, state: Dictionary) -> void:
		item.owner = null
		item.get_parent().remove_child(item)
		item.name = state.name
		if item.get_script() != state.script:
			item.set_script(state.script)
		item.furniture_type = type
		item.object_label = label
		item.object_id = state.id
		item.interaction_offset = state.offset
		item.facing = state.facing
		item.position = state.position
		var parent: Node = state.parent
		parent.add_child(item, true)
		item.owner = state.owner
		if state.index >= 0:
			parent.move_child(item, state.index)
