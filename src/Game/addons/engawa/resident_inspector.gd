@tool
extends EditorInspectorPlugin

const SUGGEST := preload("resident_suggestions.gd")
var _undo: EditorUndoRedoManager
var _dialog: ConfirmationDialog
var _house: Node
var _slots: OptionButton
var _name: LineEdit
var _stage: OptionButton
var _suggest_age: CheckBox
var _vary := {}
var _preview: Label
var _roll := 0
var _shown := {}
var _original: ResidentSpec


func _init(undo: EditorUndoRedoManager) -> void:
	_undo = undo


func dispose() -> void:
	if is_instance_valid(_dialog): _dialog.queue_free()


func _can_handle(object: Object) -> bool:
	return object is Node2D and object.has_method("household_report") and object.get_parent() != null \
		and object.get_parent() == EditorInterface.get_edited_scene_root() and object.get_parent().has_method("cottages")


func _parse_property(object: Object, _type: Variant.Type, property: String, _hint: PropertyHint,
		_hint_string: String, _usage: int, _wide: bool) -> bool:
	if property == "residents" and object.resolved_room_id() not in ResidentSpec.CORE_ROOM_IDS:
		var button := Button.new()
		button.name = "ResidentAutocomplete"
		button.text = "Autocomplete resident…"
		button.tooltip_text = "Preview a new neighbour or fill gaps in an existing resident."
		button.pressed.connect(_open.bind(object))
		add_custom_control(button)
	return false


func _build_dialog() -> void:
	_dialog = ConfirmationDialog.new()
	_dialog.ok_button_text = "Apply"
	_dialog.confirmed.connect(_apply)
	_dialog.dialog_hide_on_ok = false
	var box := VBoxContainer.new()
	box.custom_minimum_size.x = 390 * EditorInterface.get_editor_scale()
	_dialog.add_child(box)
	_slots = OptionButton.new()
	_slots.item_selected.connect(_select)
	box.add_child(_slots)
	_name = LineEdit.new()
	_name.placeholder_text = "Display name (blank for a suggestion)"
	_name.text_changed.connect(func(_value: String): _refresh())
	box.add_child(_name)
	var age_row := HBoxContainer.new()
	box.add_child(age_row)
	_stage = OptionButton.new()
	for stage in ["Child", "Teen", "Adult", "Elder"]: _stage.add_item(stage)
	_stage.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_stage.item_selected.connect(func(_index: int): _refresh())
	age_row.add_child(_stage)
	_suggest_age = CheckBox.new()
	_suggest_age.text = "Suggest age"
	_suggest_age.toggled.connect(func(_on: bool): _refresh())
	age_row.add_child(_suggest_age)
	var heading := Label.new()
	heading.text = "Suggest these details · untick to keep current values"
	box.add_child(heading)
	var grid := GridContainer.new()
	grid.columns = 2
	box.add_child(grid)
	for field in SUGGEST.OPTIONAL:
		var check := CheckBox.new()
		check.text = field.capitalize()
		check.toggled.connect(func(_on: bool): _refresh())
		_vary[field] = check
		grid.add_child(check)
	box.add_child(HSeparator.new())
	_preview = Label.new()
	_preview.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	# Give the wrapped label a real starting width before Godot measures the
	# dialog, otherwise it initially budgets a line per character.
	_preview.custom_minimum_size = Vector2(390, 96) * EditorInterface.get_editor_scale()
	_preview.size = _preview.custom_minimum_size
	box.add_child(_preview)
	var again := _dialog.add_button("Another suggestion", true)
	again.pressed.connect(_another)


func _open(house: Node) -> void:
	if not is_instance_valid(_dialog): _build_dialog()
	_house = house
	_dialog.title = "Autocomplete resident · %s" % house.name
	_slots.clear()
	var first_gap: int = house.residents.size()
	for i in house.residents.size():
		var spec: ResidentSpec = house.residents[i]
		var label := spec.display_name if spec and not spec.display_name.is_empty() else "Unnamed"
		_slots.add_item("%d · %s" % [i + 1, label])
		if not spec or spec.display_name.is_empty() or spec.bed_id.is_empty() or spec.resident_id.is_empty():
			first_gap = mini(first_gap, i)
	_slots.add_item("+ New resident")
	_slots.select(first_gap)
	_select(first_gap)
	if _dialog.get_parent():
		_dialog.popup_centered_clamped(_dialog.size)
	else:
		EditorInterface.popup_dialog_centered_clamped(_dialog, Vector2i(430, 370) * EditorInterface.get_editor_scale())
	if _name.editable: _name.grab_focus()


func _select(index: int) -> void:
	_roll = 0
	_original = _house.residents[index] if index < _house.residents.size() else null
	_name.text = _original.display_name if _original else ""
	_name.editable = _name.text.strip_edges().is_empty()
	_stage.disabled = _original != null
	_stage.select(["child", "teen", "adult", "elder"].find(_original.life_stage) if _original else 2)
	_suggest_age.disabled = _original != null and _original.age != 0
	_suggest_age.set_pressed_no_signal(false)
	for check: CheckBox in _vary.values():
		check.set_pressed_no_signal(_original == null)
	_refresh()


func _another() -> void:
	_roll += 1
	_refresh()


func _refresh() -> void:
	_shown = {}
	_dialog.get_ok_button().disabled = true
	if not is_instance_valid(_house) or not _can_handle(_house) or _house.residents.size() != _slots.item_count - 1 \
			or (_slots.selected < _house.residents.size() and _house.residents[_slots.selected] != _original):
		_preview.text = "Household changed. Reopen Autocomplete."
		return
	var vary := _vary.keys().filter(func(field): return _vary[field].button_pressed)
	var result := SUGGEST.suggest(_house, _slots.selected, _name.text, vary, _roll)
	if result.has("error"):
		_preview.text = result.error
		return
	_shown = result.values
	if _stage.selected < 0:
		_preview.text = "Choose a valid Life Stage in Residents first."
		return
	_shown.life_stage = _stage.get_item_text(_stage.selected).to_lower()
	_shown.age = _original.age if _original else 0
	if _suggest_age.button_pressed and _shown.age == 0:
		var span: Vector2i = [Vector2i(5, 12), Vector2i(13, 17), Vector2i(18, 64), Vector2i(65, 92)][_stage.selected]
		_shown.age = span.x + posmod(hash([_shown.resident_id, "age"]) + _roll, span.y - span.x + 1)
	if not _original:
		var defaults := ResidentSpec.new()
		for field in SUGGEST.OPTIONAL:
			if field not in vary: _shown[field] = defaults.get(field)
	_preview.text = "%s  ·  ID: %s  ·  Bed: %s\nAppearance %d  ·  %s\nHunger %d  ·  Thirst %d" % [
		_shown.display_name, _shown.resident_id, _shown.bed_id, _shown.appearance,
		String(_shown.interest).capitalize(), _shown.hunger, _shown.thirst]
	if _shown.age > 0: _preview.text += "  ·  Age %d" % _shown.age
	var changed := not _original or _shown.keys().any(func(k): return _original.get(k) != _shown[k])
	if not changed: _preview.text += "\nNothing missing. Tick a detail to suggest a change."
	_dialog.get_ok_button().disabled = not changed


func _apply() -> void:
	var proposed := _shown
	_refresh()
	if _dialog.get_ok_button().disabled or proposed != _shown: return
	# Replace just this slot, even if a copied resource is shared by two slots.
	var spec: ResidentSpec = _original.duplicate() if _original else ResidentSpec.new()
	for field in _shown: spec.set(field, _shown[field])
	var before: Array = _house.residents.duplicate()
	var after := before.duplicate()
	if _slots.selected == after.size(): after.append(spec)
	else: after[_slots.selected] = spec
	_undo.create_action("Autocomplete resident", UndoRedo.MERGE_DISABLE, _house)
	_undo.add_do_property(_house, &"residents", after)
	_undo.add_undo_property(_house, &"residents", before)
	_undo.add_do_method(_house, &"notify_property_list_changed")
	_undo.add_undo_method(_house, &"notify_property_list_changed")
	_undo.commit_action()
	_dialog.hide()
