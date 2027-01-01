@tool
extends EditorPlugin

const RULES := preload("placement.gd")
const EDITS := preload("scene_edits.gd")
const TOWN_PATH := "res://world/town.gd"
const CATEGORIES := ["All", "Bedroom", "Kitchen", "Seating", "Storage", "Dividers", "Garden"]
const CATEGORY_ITEMS := [[], [0, 4], [1, 2, 8], [6, 7], [9, 10], [5], [3, 7, 11]]
const DIRECTIONS := ["South", "West", "North", "East"]
const GREEN := Color("70dda9")
const YELLOW := Color("ffce71")
const RED := Color("ff777f")
const BLUE := Color("9ccaff")

enum Mode { INSPECT, PLACE, MOVE, SAMPLE }

var _panel: VBoxContainer
var _panel_button: Button
var _controls: HBoxContainer
var _catalog: ItemList
var _search: LineEdit
var _category: OptionButton
var _enabled: CheckButton
var _footprints: CheckBox
var _access: CheckBox
var _status: Label
var _interaction_notice := ""
var _inspector: Label
var _move_button: Button
var _duplicate_button: Button
var _rotate_button: Button
var _delete_button: Button
var _town: Node2D
var _mode := Mode.INSPECT
var _selected: Node2D
var _hover_parent: Node2D
var _type := 0
var _facing := 0
var _offset := RULES.AUTO_OFFSET
var _grab_offset := Vector2i.ZERO
var _label := ""
var _mouse := Vector2.ZERO
var _has_mouse := false
var _screen := "2D"
var _eat_left_release := false
var _eat_right_release := false
var _paint_parent: Node2D
var _paint_cell := Vector2i.ZERO
var _paint: Array[Dictionary] = []
var _preview := {}
var _overlay: Control
var _resident_inspector: EditorInspectorPlugin
var _town_inspector: EditorInspectorPlugin


func _handles(object: Object) -> bool:
	# Godot routes 2D canvas input through plugins handling the edited node.
	# Drawing an overlay alone doesn't subscribe us to mouse events.
	return object is Node2D and is_instance_valid(_town) and (object == _town or _town.is_ancestor_of(object))


func _enter_tree() -> void:
	_resident_inspector = preload("resident_inspector.gd").new(get_undo_redo())
	add_inspector_plugin(_resident_inspector)
	_town_inspector = preload("town_inspector.gd").new(get_undo_redo())
	add_inspector_plugin(_town_inspector)
	_build_panel()
	set_input_event_forwarding_always_enabled()
	set_force_draw_over_forwarding_enabled()
	scene_changed.connect(_scene_changed)
	main_screen_changed.connect(_screen_changed)
	EditorInterface.get_selection().selection_changed.connect(_selection_changed)
	get_undo_redo().version_changed.connect(_history_changed)
	_scene_changed(EditorInterface.get_edited_scene_root())


func _exit_tree() -> void:
	remove_inspector_plugin(_resident_inspector)
	_resident_inspector.dispose()
	remove_inspector_plugin(_town_inspector)
	_town_inspector.dispose()
	_cancel_paint()
	if is_instance_valid(_overlay) and _overlay.mouse_exited.is_connected(_mouse_exited):
		_overlay.mouse_exited.disconnect(_mouse_exited)
	EditorInterface.get_selection().selection_changed.disconnect(_selection_changed)
	get_undo_redo().version_changed.disconnect(_history_changed)
	main_screen_changed.disconnect(_screen_changed)
	scene_changed.disconnect(_scene_changed)
	remove_control_from_bottom_panel(_panel)
	_panel.queue_free()


func _build_panel() -> void:
	_panel = VBoxContainer.new()
	var top := HBoxContainer.new()
	_panel.add_child(top)
	_enabled = CheckButton.new()
	_enabled.text = "Furnish"
	_enabled.tooltip_text = "Enable object tools in Town’s 2D viewport."
	_enabled.toggled.connect(_toggle)
	top.add_child(_enabled)
	_controls = HBoxContainer.new()
	_controls.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	top.add_child(_controls)
	_button(_controls, "Inspect", _inspect)
	_button(_controls, "Eyedropper", _sample, "I · Pick a template and facing from the viewport")
	_move_button = _button(_controls, "Move", _start_move, "M or double-click · Move the selected object")
	_duplicate_button = _button(_controls, "Duplicate", _duplicate, "Ctrl+D · Place a copy with a fresh ID")
	_rotate_button = _button(_controls, "Rotate", _rotate, "R · Turn clockwise by 90°")
	_delete_button = _button(_controls, "Delete", _delete, "Delete · Remove the selected object")
	var spacer := Control.new()
	spacer.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_controls.add_child(spacer)
	_footprints = _checkbox(_controls, "Footprints")
	_access = _checkbox(_controls, "Access")

	var filters := HBoxContainer.new()
	_panel.add_child(filters)
	_search = LineEdit.new()
	_search.placeholder_text = "Search furniture…"
	_search.clear_button_enabled = true
	_search.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_search.text_changed.connect(func(_text: String): _populate_catalog())
	filters.add_child(_search)
	_category = OptionButton.new()
	for category: String in CATEGORIES:
		_category.add_item(category)
	_category.item_selected.connect(func(_index: int): _populate_catalog())
	filters.add_child(_category)

	_catalog = ItemList.new()
	_catalog.custom_minimum_size.y = 92 * EditorInterface.get_editor_scale()
	_catalog.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_catalog.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	_catalog.max_columns = 0
	_catalog.same_column_width = true
	_catalog.fixed_column_width = int(106 * EditorInterface.get_editor_scale())
	_catalog.icon_mode = ItemList.ICON_MODE_TOP
	_catalog.fixed_icon_size = Vector2i.ONE * int(36 * EditorInterface.get_editor_scale())
	_catalog.item_clicked.connect(func(index: int, _at: Vector2, button: int):
		if button == MOUSE_BUTTON_LEFT:
			_pick_template(_catalog.get_item_metadata(index)))
	_catalog.item_activated.connect(func(index: int): _pick_template(_catalog.get_item_metadata(index)))
	_panel.add_child(_catalog)
	_inspector = Label.new()
	_inspector.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	_panel.add_child(_inspector)
	_status = Label.new()
	_status.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	_panel.add_child(_status)
	_panel_button = add_control_to_bottom_panel(_panel, "Engawa Build & Buy")
	_panel.visibility_changed.connect(_panel_visibility_changed)


func _button(parent: Control, text: String, callback: Callable, tooltip := "") -> Button:
	var button := Button.new()
	button.text = text
	button.tooltip_text = tooltip
	button.pressed.connect(callback)
	parent.add_child(button)
	return button


func _checkbox(parent: Control, text: String) -> CheckBox:
	var box := CheckBox.new()
	box.text = text
	box.button_pressed = true
	box.toggled.connect(func(_on: bool): update_overlays())
	parent.add_child(box)
	return box


func _populate_catalog() -> void:
	_catalog.clear()
	for type in RULES.cottage_script().KIND_ORDER.size():
		if _category.selected > 0 and type not in CATEGORY_ITEMS[_category.selected]:
			continue
		var title := RULES.title(type)
		var keywords := "%s %s" % [title, RULES.kind(type)]
		for i in range(1, CATEGORIES.size()):
			if type in CATEGORY_ITEMS[i]:
				keywords += " " + CATEGORIES[i]
		if not _search.text.strip_edges().is_empty() and not keywords.to_lower().contains(_search.text.strip_edges().to_lower()):
			continue
		var index := _catalog.add_item(title, RULES.texture(type, 0))
		_catalog.set_item_metadata(index, type)
		var dimensions := RULES.size(type, 0)
		_catalog.set_item_tooltip(index, "%s · %d × %d" % [title, dimensions.x, dimensions.y])
		if _mode == Mode.PLACE and _type == type:
			_catalog.select(index)


func _scene_changed(root: Node) -> void:
	var next: Node2D
	if root is Node2D and root.get_script() != null and root.get_script().resource_path == TOWN_PATH:
		next = root
	if next != _town:
		_cancel_paint()
		_town = next
		_selected = null
		_hover_parent = null
		_has_mouse = false
		_eat_left_release = false
		_eat_right_release = false
		_mode = Mode.INSPECT
		_enabled.set_pressed_no_signal(false)
	_panel_button.disabled = _town == null
	_enabled.disabled = _town == null
	_controls.visible = _town != null
	if _town != null:
		_populate_catalog()
	else:
		_catalog.clear()
	_refresh_panel()
	update_overlays()


func _panel_visibility_changed() -> void:
	if not _panel.is_visible_in_tree() and _enabled.button_pressed:
		_enabled.button_pressed = false


func _screen_changed(screen: String) -> void:
	if screen != "2D" and _paint_parent != null:
		_finish_paint()
	_screen = screen
	if screen != "2D" and _enabled.button_pressed:
		_enabled.button_pressed = false


func _history_changed() -> void:
	if _active():
		update_overlays()
		if _mode != Mode.INSPECT:
			_update_preview.call_deferred()


func _toggle(on: bool) -> void:
	if on and _screen != "2D":
		EditorInterface.set_main_screen_editor("2D")
	_inspect()
	if on:
		_ensure_canvas_target()
		_selection_changed()


func _ensure_canvas_target() -> void:
	if not is_instance_valid(_town):
		return
	var nodes := EditorInterface.get_selection().get_selected_nodes()
	if nodes.size() != 1 or not _handles(nodes[0]) or nodes[0] is TileMapLayer:
		# Leave the tile brush and give the 2D editor an input target even
		# when the previous click cleared the scene selection.
		EditorInterface.edit_node(_town)
		make_bottom_panel_item_visible(_panel)


func _active() -> bool:
	return _screen == "2D" and is_instance_valid(_town) and _town == EditorInterface.get_edited_scene_root() and _enabled.button_pressed and _panel.is_visible_in_tree()


func _selection_changed() -> void:
	if not _active() or _mode != Mode.INSPECT:
		return
	var nodes := EditorInterface.get_selection().get_selected_nodes()
	_selected = nodes[0] if nodes.size() == 1 and _is_item(nodes[0]) else null
	_refresh_panel()
	update_overlays()


func _is_item(node: Node) -> bool:
	if not is_instance_valid(node) or not node is Node2D or node.get_parent() == null:
		return false
	var parent := node.get_parent()
	return (parent == _town or parent.get_parent() == _town and parent.has_method("room")) and node in RULES.items(_town, parent)


func _select(item: Node2D) -> void:
	_selected = item
	var selection := EditorInterface.get_selection()
	selection.clear()
	if item != null:
		selection.add_node(item)
		# Inspecting alone must not make a prefab editable in the Scene dock.
		if item.owner == _town or _town.is_editable_instance(item.get_parent()):
			EditorInterface.edit_node(item)
	_refresh_panel()


func _inspect() -> void:
	_finish_paint()
	_mode = Mode.INSPECT
	_interaction_notice = ""
	_preview.clear()
	_catalog.deselect_all()
	_refresh_panel()
	update_overlays()


func _pick_template(type: int) -> void:
	if _town == null:
		return
	if not _enabled.button_pressed:
		_enabled.button_pressed = true
	var offset := RULES.AUTO_OFFSET
	if RULES.kind(type) in preload("res://world/object_art.gd").FRONT_ACCESS:
		offset = Vector2i(0, RULES.size(type, 0).y)
	_arm(type, 0, offset, "")


func _arm(type: int, facing: int, offset: Vector2i, label: String) -> void:
	_ensure_canvas_target()
	_finish_paint()
	_mode = Mode.PLACE
	_type = type
	_facing = facing
	_offset = offset
	_label = label
	_populate_catalog()
	_update_preview()


func _sample() -> void:
	if not _active():
		return
	_ensure_canvas_target()
	_inspect()
	_mode = Mode.SAMPLE
	_refresh_panel()


func _start_move() -> void:
	if not _active() or not _is_item(_selected):
		return
	_inspect()
	_mode = Mode.MOVE
	_type = _selected.furniture_type
	_facing = RULES.item_facing(_selected)
	_offset = _selected.interaction_offset
	_grab_offset = Vector2i.ZERO
	if _hover_parent == _selected.get_parent() and _hit_item() == _selected:
		_grab_offset = _pointer_cell() - RULES.item_cell(_selected)
	_update_preview()


func _duplicate() -> void:
	if _active() and _is_item(_selected):
		_arm(_selected.furniture_type, RULES.item_facing(_selected), _selected.interaction_offset, _selected.object_label)


func _rotate() -> void:
	if not _active():
		return
	if _mode in [Mode.PLACE, Mode.MOVE]:
		_finish_paint()
		var dimensions := RULES.size(_type, _facing)
		_offset = RULES.rotate_offset(_offset, dimensions)
		if _mode == Mode.MOVE:
			_grab_offset = RULES.rotate_offset(_grab_offset, dimensions)
		_facing = (_facing + 1) % 4
		_update_preview()
	elif _is_item(_selected):
		var parent := _selected.get_parent() as Node2D
		var facing := RULES.item_facing(_selected)
		var new_facing := (facing + 1) % 4
		var type: int = _selected.furniture_type
		var offset := RULES.rotate_offset(_selected.interaction_offset, RULES.size(type, facing))
		var cell := RULES.item_cell(_selected)
		var result := RULES.evaluate(_town, parent, Rect2i(cell, RULES.size(type, new_facing)), type, offset, _selected)
		if result.verdict != RULES.Verdict.IMPOSSIBLE:
			EDITS.move(get_undo_redo(), _town, _selected, parent, cell, new_facing, offset, "Rotate %s" % RULES.title(type))
			_refresh_panel()
		_status_result(result)
		update_overlays()


func _delete() -> void:
	if not _active() or not _is_item(_selected):
		return
	var issue := RULES.removal_issue(_town, _selected)
	if not issue.is_empty():
		_set_status(issue, RED)
		return
	_finish_paint()
	EDITS.erase(get_undo_redo(), _town, _selected)
	_select(null)
	_inspect()


func _forward_canvas_gui_input(event: InputEvent) -> bool:
	if not _active():
		return false
	if event is InputEventKey:
		return _key(event)
	if event is InputEventMouse:
		_mouse = event.position
		_has_mouse = true
		_update_preview()
	if event is InputEventMouseMotion:
		if _paint_parent != null:
			if not event.shift_pressed or not (event.button_mask & MOUSE_BUTTON_MASK_LEFT):
				_finish_paint()
			elif _mode == Mode.PLACE:
				_paint_motion()
			return true
		return false
	if not event is InputEventMouseButton:
		return false
	if event.button_index == MOUSE_BUTTON_RIGHT:
		if event.pressed and _mode != Mode.INSPECT:
			_eat_right_release = true
			_cancel()
			return true
		if not event.pressed and _eat_right_release:
			_eat_right_release = false
			return true
		return false
	if event.button_index != MOUSE_BUTTON_LEFT:
		return false
	if not event.pressed:
		var consumed := _eat_left_release
		_eat_left_release = false
		_finish_paint()
		return consumed
	if Input.is_key_pressed(KEY_SPACE) or event.alt_pressed or event.ctrl_pressed or event.meta_pressed:
		return false
	_eat_left_release = true
	match _mode:
		Mode.PLACE:
			if event.shift_pressed:
				_paint_parent = _hover_parent
				_paint_cell = _pointer_cell()
			_place_at_pointer(event.shift_pressed)
		Mode.MOVE:
			_move_at_pointer()
		Mode.SAMPLE:
			var item := _hit_item()
			if item != null:
				_arm(item.furniture_type, RULES.item_facing(item), item.interaction_offset, "")
		Mode.INSPECT:
			var item := _hit_item()
			if item == null:
				_eat_left_release = false
				return false
			_interaction_notice = ""
			_select(item)
			if event.double_click:
				_start_move()
			update_overlays()
	if is_instance_valid(_overlay):
		_overlay.grab_focus()
	return true


func _key(event: InputEventKey) -> bool:
	if not event.pressed or event.echo or event.alt_pressed:
		return false
	if EditorInterface.get_base_control().get_viewport().gui_get_focus_owner() is LineEdit:
		return false
	if (event.ctrl_pressed or event.meta_pressed) and event.keycode == KEY_D and _is_item(_selected):
		_duplicate()
		return true
	if event.ctrl_pressed or event.meta_pressed:
		return false
	match event.keycode:
		KEY_ESCAPE:
			if _mode != Mode.INSPECT or _is_item(_selected):
				_cancel()
				return true
		KEY_R:
			if _mode in [Mode.PLACE, Mode.MOVE] or _is_item(_selected):
				_rotate()
				return true
		KEY_I:
			_sample()
			return true
		KEY_M:
			if _is_item(_selected):
				_start_move()
				return true
		KEY_DELETE:
			if _is_item(_selected):
				_delete()
				return true
	return false


func _cancel() -> void:
	_cancel_paint()
	if _mode == Mode.INSPECT:
		_select(null)
	_inspect()


func _canvas_transform() -> Transform2D:
	var viewport := EditorInterface.get_editor_viewport_2d()
	return viewport.global_canvas_transform * viewport.canvas_transform


func _canvas_point() -> Vector2:
	return _canvas_transform().affine_inverse() * _mouse


func _pointer_cell() -> Vector2i:
	return RULES.snap(_hover_parent.to_local(_canvas_point()))


func _hit_item() -> Node2D:
	if not is_instance_valid(_hover_parent):
		return null
	var cell := _pointer_cell()
	var items := RULES.items(_town, _hover_parent)
	items.reverse()
	for item: Node2D in items:
		if Rect2i(RULES.item_cell(item), RULES.size(item.furniture_type, RULES.item_facing(item))).has_point(cell):
			return item
	return null


func _update_preview() -> void:
	_preview.clear()
	if _active() and _has_mouse:
		_hover_parent = RULES.parent_at(_town, _canvas_point())
		if _mode == Mode.MOVE and not _is_item(_selected):
			_mode = Mode.INSPECT
		if _mode in [Mode.PLACE, Mode.MOVE]:
			var anchor := _pointer_cell() - _grab_offset if _mode == Mode.MOVE else _pointer_cell()
			_preview = _evaluate(_hover_parent, anchor)
	_refresh_panel()
	update_overlays()


func _evaluate(parent: Node2D, cell: Vector2i) -> Dictionary:
	var area := Rect2i(cell, RULES.size(_type, _facing))
	for addition in _paint:
		if addition.parent == parent and addition.area.intersects(area):
			return {"verdict": RULES.Verdict.IMPOSSIBLE, "message": "Already painted here.", "area": area}
	var moving := _selected if _mode == Mode.MOVE else null
	var result := RULES.evaluate(_town, parent, area, _type, _offset, moving, _paint)
	result.area = area
	return result


func _place_at_pointer(stroke: bool) -> void:
	if _preview.is_empty():
		return
	_place(_hover_parent, _pointer_cell(), stroke)


func _place(parent: Node2D, cell: Vector2i, stroke: bool) -> bool:
	var result := _evaluate(parent, cell)
	if result.verdict == RULES.Verdict.IMPOSSIBLE:
		return false
	var id := RULES.next_id(_town, parent, _type)
	if stroke:
		var ids := RULES.ids(_town, parent).values()
		for addition in _paint:
			if addition.parent == parent:
				ids.append(addition.item.object_id)
		var suffix := 2
		while id in ids:
			id = "%s_%d" % [RULES.kind(_type), suffix]
			suffix += 1
	var item := EDITS.make_item(_town, parent, _type, _facing, cell, _offset, id, _label)
	if item == null:
		_set_status("The outdoor object script is unavailable.", RED)
		return false
	var addition := {"parent": parent, "item": item, "area": result.area, "verdict": result.verdict}
	if stroke:
		_paint.append(addition)
	else:
		EDITS.place(get_undo_redo(), _town, [addition], "Place %s" % RULES.title(_type))
		_inspect()
		_select(item)
		if result.verdict == RULES.Verdict.ADVISORY:
			_interaction_notice = result.message
			_refresh_panel()
	return true


func _paint_motion() -> void:
	if _hover_parent != _paint_parent:
		_paint_parent = _hover_parent
		_paint_cell = _pointer_cell()
		_place_at_pointer(true)
		return
	var end := _pointer_cell()
	var delta := end - _paint_cell
	var steps := maxi(absi(delta.x), absi(delta.y))
	# A viewport pan or a jump across the canvas is not a continuous stroke.
	if steps > 128:
		_paint_cell = end
		_place_at_pointer(true)
		return
	for step in range(1, steps + 1):
		var cell := _paint_cell + Vector2i((Vector2(delta) * step / steps).round())
		_place(_paint_parent, cell, true)
	_paint_cell = end
	update_overlays()


func _finish_paint() -> void:
	_paint_parent = null
	if _paint.is_empty():
		return
	if is_instance_valid(_town) and _town == EditorInterface.get_edited_scene_root():
		EDITS.place(get_undo_redo(), _town, _paint, "Paint %s" % RULES.title(_type))
		_paint.clear()
	else:
		_cancel_paint()


func _cancel_paint() -> void:
	_paint_parent = null
	for addition in _paint:
		addition.item.free()
	_paint.clear()


func _move_at_pointer() -> void:
	if _preview.is_empty() or _preview.verdict == RULES.Verdict.IMPOSSIBLE:
		return
	var item := _selected
	var result := _preview.duplicate()
	if EDITS.move(get_undo_redo(), _town, item, _hover_parent, _preview.area.position, _facing, _offset, "Move %s" % RULES.title(_type)):
		_inspect()
		_select(item)
		if result.verdict == RULES.Verdict.ADVISORY:
			_interaction_notice = result.message
			_refresh_panel()


func _refresh_panel() -> void:
	var active := _active()
	var has_selection := active and _is_item(_selected)
	_move_button.disabled = not has_selection
	_duplicate_button.disabled = not has_selection
	_delete_button.disabled = not has_selection
	_rotate_button.disabled = not has_selection and _mode not in [Mode.PLACE, Mode.MOVE]
	_inspector.text = ""
	if has_selection:
		var parent := _selected.get_parent()
		var label: String = _selected.object_label
		var display := RULES.title(_selected.furniture_type) if label.is_empty() else label
		_inspector.text = "%s · %s · %s · %s" % [display, RULES.id_for(_town, _selected), DIRECTIONS[RULES.item_facing(_selected)], "Outdoors" if parent == _town else parent.name]
	if not active:
		_set_status("Open Town to furnish." if _town == null else "Choose an object or turn on Furnish to inspect the map.")
	elif _mode == Mode.INSPECT:
		if _interaction_notice.is_empty():
			_set_status("Click an object to inspect · M move · R rotate · Ctrl+D duplicate · I eyedropper")
		else:
			_set_status("Access warning · " + _interaction_notice, YELLOW)
	elif _mode == Mode.SAMPLE:
		_set_status("Click an object to pick its template and direction · Esc cancel")
	elif not _preview.is_empty():
		_status_result(_preview)
	else:
		_set_status("%s · Facing %s · R rotate · Esc cancel" % [RULES.title(_type), DIRECTIONS[_facing]])


func _status_result(result: Dictionary) -> void:
	if result.verdict == RULES.Verdict.IMPOSSIBLE:
		_set_status("Cannot place · " + result.message, RED)
	elif result.verdict == RULES.Verdict.ADVISORY:
		_set_status("Access warning · " + result.message, YELLOW)
	elif _mode == Mode.MOVE:
		_set_status("Click to move %s · R rotate · Esc cancel" % RULES.title(_type), GREEN)
	elif _mode == Mode.PLACE:
		_set_status("Click to place %s · Shift+drag paint · R rotate · Esc cancel" % RULES.title(_type), GREEN)


func _set_status(message: String, color := Color.WHITE) -> void:
	_status.text = message
	_status.tooltip_text = message
	_status.add_theme_color_override("font_color", color)


func _mouse_exited() -> void:
	_has_mouse = false
	_hover_parent = null
	_update_preview()


func _forward_canvas_force_draw_over_viewport(overlay: Control) -> void:
	if not _active():
		return
	if _overlay != overlay:
		if is_instance_valid(_overlay) and _overlay.mouse_exited.is_connected(_mouse_exited):
			_overlay.mouse_exited.disconnect(_mouse_exited)
		_overlay = overlay
		_overlay.mouse_exited.connect(_mouse_exited)
	var house := _hover_parent
	if (not is_instance_valid(house) or _mode == Mode.INSPECT and house == _town) and _is_item(_selected):
		house = _selected.get_parent()
	if _mode == Mode.MOVE and _is_item(_selected):
		var source := _selected.get_parent() as Node2D
		if source != _town and source != house:
			_draw_house(overlay, source)
	if is_instance_valid(house) and house != _town:
		_draw_house(overlay, house)
	for addition in _paint:
		_draw_object(overlay, addition.parent, addition.area, addition.item.furniture_type, RULES.item_facing(addition.item), _verdict_color(addition.verdict), 0.60, true)
	if _mode in [Mode.INSPECT, Mode.SAMPLE] and _is_item(_selected):
		var facing := RULES.item_facing(_selected)
		var parent := _selected.get_parent() as Node2D
		var area := Rect2i(RULES.item_cell(_selected), RULES.size(_selected.furniture_type, facing))
		if _footprints.button_pressed and (parent == _town or parent == house):
			_draw_frame(overlay, parent, area, BLUE)
		if _access.button_pressed and parent == _town:
			var access := RULES.evaluate(_town, parent, area, _selected.furniture_type, _selected.interaction_offset, _selected)
			_draw_access(overlay, parent, access)
	if _mode == Mode.MOVE and _is_item(_selected) and _selected.get_parent() == _town:
		var source := Rect2i(RULES.item_cell(_selected), RULES.size(_selected.furniture_type, RULES.item_facing(_selected)))
		if _footprints.button_pressed:
			_draw_frame(overlay, _town, source, BLUE)
	if _has_mouse and is_instance_valid(_hover_parent) and not _preview.is_empty():
		var verdict: int = _preview.verdict
		var color := _verdict_color(verdict)
		_draw_object(overlay, _hover_parent, _preview.area, _type, _facing, color, 0.57, true)
		if _access.button_pressed and verdict != RULES.Verdict.IMPOSSIBLE and _hover_parent == _town:
			_draw_access(overlay, _town, _preview)


func _draw_house(overlay: Control, house: Node2D) -> void:
	var interior: Texture2D = house.interior_texture()
	if interior != null:
		_draw_texture(overlay, house, interior, Rect2(Vector2.ZERO, interior.get_size() * 2.0), Color.WHITE)
	var layout: Dictionary = house._build_layout()
	for record: Dictionary in layout.records:
		var item: Node2D = record.node
		if item == _selected and _mode == Mode.MOVE:
			continue
		var area := Rect2i(RULES.item_cell(item), Vector2i(record.width, record.height))
		_draw_object(overlay, house, area, item.furniture_type, RULES.item_facing(item), BLUE if record.exported else RED, 1.0, false)
	if not _access.button_pressed:
		return
	var result := _preview
	if result.is_empty() or result.verdict == RULES.Verdict.IMPOSSIBLE or house != _hover_parent:
		result = {"access": {}, "entry": house.entrance_cell() + RULES.FLOOR_INSET, "unreachable": []}
		var accepted: Array[Dictionary] = []
		for record: Dictionary in layout.records:
			if record.exported:
				accepted.append(record)
		var free := RULES._free_floor(house.floor_size(), accepted)
		var reached: Dictionary = house._reachable_cells(free, house.entrance_cell())
		for record: Dictionary in layout.records:
			if record.exported and record.kind != "partition":
				result.access[record.port + RULES.FLOOR_INSET] = reached.has(record.port)
		for cell: Vector2i in free:
			if not reached.has(cell):
				result.unreachable.append(cell + RULES.FLOOR_INSET)
	_draw_access(overlay, house, result)


func _draw_access(overlay: Control, parent: Node2D, result: Dictionary) -> void:
	for cell: Vector2i in result.unreachable:
		_draw_fill(overlay, parent, Rect2i(cell, Vector2i.ONE), Color(YELLOW, 0.17))
	if result.entry is Vector2i:
		_draw_fill(overlay, parent, Rect2i(result.entry, Vector2i.ONE), Color(BLUE, 0.28))
	var transform := _canvas_transform() * parent.global_transform
	for cell: Vector2i in result.access:
		var center := transform * (Vector2(cell * RULES.CELL) + Vector2.ONE * (RULES.CELL / 2.0))
		var dot := clampf(transform.x.length() * 5.0, 3.0, 9.0)
		overlay.draw_circle(center, dot + 1.0, Color(0.08, 0.11, 0.15, 0.95), true, -1.0, true)
		overlay.draw_circle(center, dot, GREEN if result.access[cell] else YELLOW, true, -1.0, true)


func _draw_object(overlay: Control, parent: Node2D, area: Rect2i, type: int, facing: int, color: Color, opacity: float, ghost: bool) -> void:
	var image := RULES.texture(type, facing)
	if image != null:
		var short_partition := parent != _town and RULES.kind(type) == "partition" and area.position.y > RULES.FLOOR_INSET.y
		var art := RULES.art_rect(Vector2(area.position * RULES.CELL), area.size, image, short_partition)
		var tint := Color.WHITE.lerp(color, 0.25) if ghost else Color.WHITE
		_draw_texture(overlay, parent, image, art, Color(tint, opacity))
	if ghost and _footprints.button_pressed:
		_draw_fill(overlay, parent, area, Color(color, 0.20))
	if _footprints.button_pressed:
		_draw_frame(overlay, parent, area, color)


func _verdict_color(verdict: int) -> Color:
	return [GREEN, YELLOW, RED][verdict]


func _draw_frame(overlay: Control, parent: Node2D, area: Rect2i, color: Color) -> void:
	var points := _corners(parent, area)
	points.append(points[0])
	overlay.draw_polyline(points, color, 1.6, true)


func _draw_fill(overlay: Control, parent: Node2D, area: Rect2i, color: Color) -> void:
	overlay.draw_colored_polygon(_corners(parent, area), color)


func _corners(parent: Node2D, area: Rect2i) -> PackedVector2Array:
	var transform := _canvas_transform() * parent.global_transform
	var a := Vector2(area.position * RULES.CELL)
	var b := Vector2(area.end * RULES.CELL)
	return PackedVector2Array([transform * a, transform * Vector2(b.x, a.y), transform * b, transform * Vector2(a.x, b.y)])


func _draw_texture(overlay: Control, parent: Node2D, image: Texture2D, area: Rect2, color: Color) -> void:
	overlay.draw_set_transform_matrix(_canvas_transform() * parent.global_transform)
	overlay.draw_texture_rect(image, area, false, color)
	overlay.draw_set_transform_matrix(Transform2D.IDENTITY)
