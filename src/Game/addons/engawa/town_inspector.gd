@tool
extends EditorInspectorPlugin
## Town Inspector section for 5.4 family ties and the resident census.
## family_ties uses a compact picker instead of the raw array: new links are
## validated, shown forward and in reverse, and added/removed through UndoRedo.

const MODEL := preload("family_model.gd")
const GREEN := Color("70dda9")
const RED := Color("ff777f")
const MUTED := Color("9fb0bf")

var _undo: EditorUndoRedoManager
var _panel: VBoxContainer
var _town: Node
var _model := {}
var _from_picker: OptionButton
var _kind_picker: OptionButton
var _to_picker: OptionButton
var _preview: Label
var _add_button: Button
var _status_label: Label
var _authored_rows: VBoxContainer
var _builtin_rows: VBoxContainer
var _census_label: Label
var _inspector
var _history_undo
var _status_text := ""
var _refresh_queued := false


func _init(undo: EditorUndoRedoManager) -> void:
	_undo = undo


func dispose() -> void:
	if is_instance_valid(_inspector) and _inspector.property_edited.is_connected(_on_property_edited):
		_inspector.property_edited.disconnect(_on_property_edited)
	if is_instance_valid(_history_undo) and _history_undo.version_changed.is_connected(_on_history_changed):
		_history_undo.version_changed.disconnect(_on_history_changed)
	if is_instance_valid(_panel):
		_panel.queue_free()


func _can_handle(object: Object) -> bool:
	return object is Node2D and object == EditorInterface.get_edited_scene_root() \
		and object.has_method("cottages") and object.has_method("snapshot") and "family_ties" in object


func _parse_property(object: Object, _type: Variant.Type, property: String, _hint: PropertyHint,
		_hint_string: String, _usage: int, _wide: bool) -> bool:
	if property == "family_ties" and _can_handle(object):
		_build_panel(object)
		add_property_editor(property, _panel)
		return true
	return false


func _build_panel(town: Node) -> void:
	var scale := EditorInterface.get_editor_scale()
	_town = town
	_panel = VBoxContainer.new()
	_panel.name = "FamilyTiesPanel"
	_panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_panel.add_theme_constant_override("separation", 6)

	_section(_panel, "Authored ties")
	_authored_rows = VBoxContainer.new()
	_authored_rows.name = "AuthoredTies"
	_authored_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_authored_rows.add_theme_constant_override("separation", 2)
	_panel.add_child(_authored_rows)

	_section(_panel, "Built-in ties · read-only")
	_builtin_rows = VBoxContainer.new()
	_builtin_rows.name = "BuiltinTies"
	_builtin_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_builtin_rows.add_theme_constant_override("separation", 2)
	_panel.add_child(_builtin_rows)

	_section(_panel, "Add a tie · name · home · ID")
	var grid := GridContainer.new()
	grid.columns = 2
	grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	grid.add_theme_constant_override("h_separation", 6)
	grid.add_theme_constant_override("v_separation", 4)
	_panel.add_child(grid)
	grid.add_child(_field_label("From"))
	_from_picker = _person_picker("TieFrom")
	grid.add_child(_from_picker)
	grid.add_child(_field_label("Link"))
	_kind_picker = OptionButton.new()
	_kind_picker.name = "TieKind"
	_kind_picker.fit_to_longest_item = false
	_kind_picker.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for kind in MODEL.KINDS:
		var index := _kind_picker.item_count
		_kind_picker.add_item(MODEL.kind_label(kind))
		_kind_picker.set_item_metadata(index, kind)
	_kind_picker.item_selected.connect(_selection_changed)
	grid.add_child(_kind_picker)
	grid.add_child(_field_label("To"))
	_to_picker = _person_picker("TieTo")
	grid.add_child(_to_picker)

	_preview = Label.new()
	_preview.name = "TiePreview"
	_preview.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_preview.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_panel.add_child(_preview)

	var actions := HBoxContainer.new()
	actions.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_panel.add_child(actions)
	_add_button = Button.new()
	_add_button.name = "AddTie"
	_add_button.text = "Add tie"
	_add_button.pressed.connect(_add_tie)
	actions.add_child(_add_button)
	_status_label = Label.new()
	_status_label.name = "TieStatus"
	_status_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_status_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_status_label.add_theme_color_override("font_color", GREEN)
	actions.add_child(_status_label)

	_section(_panel, "Resident census · player excluded")
	var scroll := ScrollContainer.new()
	scroll.name = "RosterScroll"
	scroll.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.custom_minimum_size = Vector2(0, 190 * scale)
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_AUTO
	_panel.add_child(scroll)
	_census_label = Label.new()
	_census_label.name = "RosterCensus"
	_census_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_census_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	scroll.add_child(_census_label)

	_inspector = EditorInterface.get_inspector()
	if _inspector != null and not _inspector.property_edited.is_connected(_on_property_edited):
		_inspector.property_edited.connect(_on_property_edited)
	# Also listen to this scene's own UndoRedo history: direct history.undo()
	# calls (and some editor paths) emit there rather than on the manager.
	if _undo != null:
		var history_undo = _undo.get_history_undo_redo(_undo.get_object_history_id(town))
		if history_undo != _history_undo:
			if is_instance_valid(_history_undo) and _history_undo.version_changed.is_connected(_on_history_changed):
				_history_undo.version_changed.disconnect(_on_history_changed)
			_history_undo = history_undo
			if _history_undo != null and not _history_undo.version_changed.is_connected(_on_history_changed):
				_history_undo.version_changed.connect(_on_history_changed)
	_refresh()


func _section(parent: Control, text: String) -> Label:
	var label := Label.new()
	label.text = text
	label.add_theme_color_override("font_color", MUTED)
	parent.add_child(label)
	return label


func _field_label(text: String) -> Label:
	var label := Label.new()
	label.text = text
	return label


func _person_picker(node_name: String) -> OptionButton:
	var picker := OptionButton.new()
	picker.name = node_name
	picker.fit_to_longest_item = false
	picker.clip_text = true
	picker.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	picker.item_selected.connect(_selection_changed)
	return picker


func _selection_changed(_index: int) -> void:
	_status_text = ""
	_status_label.text = ""
	_update_preview()


func _on_property_edited(_property: String) -> void:
	if not is_instance_valid(_town) or not is_instance_valid(_panel) or not _panel.is_inside_tree():
		return
	if EditorInterface.get_edited_scene_root() == _town:
		_refresh_live()


func _on_history_changed() -> void:
	if not is_instance_valid(_town):
		return
	# Undo/redo can replace ties or resident data; clear the last action note.
	_status_text = ""
	_refresh_live()


func _refresh_live() -> void:
	# Undo/redo and Inspector edits are already committed when these signals run,
	# so refresh now instead of leaving one stale frame in the panel.
	if is_instance_valid(_town) and is_instance_valid(_panel) and _panel.is_inside_tree() \
			and EditorInterface.get_edited_scene_root() == _town:
		_refresh()
	else:
		_queue_refresh()


func _queue_refresh() -> void:
	if _refresh_queued:
		return
	_refresh_queued = true
	_deferred_refresh.call_deferred()


func _deferred_refresh() -> void:
	_refresh_queued = false
	if not is_instance_valid(_town) or not is_instance_valid(_panel) or not _panel.is_inside_tree():
		return
	if EditorInterface.get_edited_scene_root() != _town:
		return
	_refresh()


func _refresh() -> void:
	if not is_instance_valid(_town) or not is_instance_valid(_panel):
		return
	_model = MODEL.collect(_town)
	_populate_pickers()
	_rebuild_authored_rows()
	_rebuild_builtin_rows()
	if is_instance_valid(_census_label):
		_census_label.text = MODEL.census_text(_model)
	if is_instance_valid(_status_label):
		_status_label.text = _status_text
		_status_label.tooltip_text = _status_text
	_update_preview()


func _picker_id(picker: OptionButton) -> String:
	if picker == null or picker.selected < 0 or picker.selected >= picker.item_count:
		return ""
	return String(picker.get_item_metadata(picker.selected))


func _find_metadata(picker: OptionButton, value: String) -> int:
	if picker == null or value.is_empty():
		return -1
	for index in picker.item_count:
		if String(picker.get_item_metadata(index)) == value:
			return index
	return -1


func _populate_pickers() -> void:
	if not is_instance_valid(_from_picker) or not is_instance_valid(_to_picker):
		return
	var previous_from := _picker_id(_from_picker)
	var previous_to := _picker_id(_to_picker)
	var linkable: Array = _model["linkable"]
	for picker in [_from_picker, _to_picker]:
		picker.clear()
		if linkable.is_empty():
			var empty_index: int = picker.item_count
			picker.add_item("(no linkable residents)")
			picker.set_item_metadata(empty_index, "")
			picker.set_item_disabled(empty_index, true)
		else:
			for entry in linkable:
				var index: int = picker.item_count
				picker.add_item(MODEL.picker_text(entry))
				picker.set_item_metadata(index, String(entry["id"]))
				picker.set_item_tooltip(index, "id %s · %s · bed %s" % [entry["id"], entry["name"], entry["bed_id"]])
		picker.disabled = linkable.is_empty()
	if linkable.is_empty():
		_from_picker.select(-1)
		_to_picker.select(-1)
		return
	var from_index := _find_metadata(_from_picker, previous_from)
	if from_index >= 0:
		_from_picker.select(from_index)
	else:
		_from_picker.select(0)
	var to_index := _find_metadata(_to_picker, previous_to)
	_to_picker.select(to_index)
	if to_index == -1: _to_picker.text = "Choose resident…"


func _clear_rows(container: Container) -> void:
	for child in container.get_children():
		container.remove_child(child)
		child.queue_free()


func _rebuild_authored_rows() -> void:
	if not is_instance_valid(_authored_rows):
		return
	_clear_rows(_authored_rows)
	if _model["authored_ties"].is_empty():
		var empty := Label.new()
		empty.name = "NoAuthoredTies"
		empty.text = "No authored ties yet. Built-in ties stay read-only below."
		empty.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		empty.add_theme_color_override("font_color", MUTED)
		_authored_rows.add_child(empty)
		return
	for tie in _model["authored_ties"]:
		var index := int(tie["index"])
		var row := HBoxContainer.new()
		row.name = "TieRow%d" % index
		row.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var label := Label.new()
		label.name = "TieText%d" % index
		label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		var text := "#%d  %s" % [index + 1, tie["forward"]]
		if not bool(tie["valid"]):
			text += "  · ISSUE: " + "; ".join(tie["issues"])
		label.text = text
		label.tooltip_text = text
		label.add_theme_color_override("font_color", Color.WHITE if bool(tie["valid"]) else RED)
		row.add_child(label)
		var remove := Button.new()
		remove.name = "RemoveTie%d" % index
		remove.text = "Remove"
		remove.tooltip_text = "Remove this authored tie from Town (undoable)."
		remove.pressed.connect(_remove_tie.bind(index))
		row.add_child(remove)
		_authored_rows.add_child(row)


func _rebuild_builtin_rows() -> void:
	if not is_instance_valid(_builtin_rows):
		return
	_clear_rows(_builtin_rows)
	if _model["builtin_ties"].is_empty():
		var none := Label.new()
		none.name = "NoBuiltinTies"
		none.text = "No built-in ties are active in this town."
		none.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		none.add_theme_color_override("font_color", MUTED)
		_builtin_rows.add_child(none)
		return
	var order := 0
	for tie in _model["builtin_ties"]:
		var label := Label.new()
		label.name = "BuiltinTie%d" % order
		label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		label.text = String(tie["forward"])
		label.tooltip_text = "Built-in tie (%s) · read-only" % tie["kind"]
		label.add_theme_color_override("font_color", MUTED)
		_builtin_rows.add_child(label)
		order += 1


func _update_preview() -> void:
	if not is_instance_valid(_preview) or not is_instance_valid(_add_button):
		return
	var from_id := _picker_id(_from_picker)
	var kind := _picker_id(_kind_picker)
	var to_id := _picker_id(_to_picker)
	if from_id.is_empty() or to_id.is_empty():
		_preview.text = "Choose two residents to preview the link."
		_preview.add_theme_color_override("font_color", MUTED)
		_add_button.disabled = true
		return
	var result: Dictionary = MODEL.validate(_model, from_id, kind, to_id)
	var lines := PackedStringArray()
	if not String(result["forward"]).is_empty():
		lines.append("Add: " + String(result["forward"]))
	if not String(result["reverse"]).is_empty():
		if String(result["reverse"]) == String(result["forward"]):
			lines.append("Reads the same both ways.")
		else:
			lines.append("Reverse: " + String(result["reverse"]))
	if bool(result["ok"]):
		if lines.is_empty():
			lines.append("Choose two people and a link.")
		_add_button.disabled = false
		_add_button.tooltip_text = "Add this tie to Town (undoable)."
		_preview.add_theme_color_override("font_color", Color.WHITE)
	elif _status_text.begins_with("Added:"):
		_preview.add_theme_color_override("font_color", GREEN)
		_add_button.disabled = true
		_add_button.tooltip_text = "Already added. Select another link."
	else:
		lines.append("Cannot add: " + " ".join(result["problems"]))
		_add_button.disabled = true
		_add_button.tooltip_text = " ".join(result["problems"])
		_preview.add_theme_color_override("font_color", RED)
	_preview.text = "\n".join(lines)


func _apply_tie_change(action: String, before: Array, after: Array, status: String) -> void:
	if _undo == null or not is_instance_valid(_town):
		return
	_undo.create_action(action, UndoRedo.MERGE_DISABLE, _town)
	_undo.add_do_property(_town, &"family_ties", after)
	_undo.add_undo_property(_town, &"family_ties", before)
	_undo.add_do_method(_town, &"update_configuration_warnings")
	_undo.add_undo_method(_town, &"update_configuration_warnings")
	_undo.commit_action()
	_status_text = status
	_refresh()


func _add_tie() -> void:
	if not is_instance_valid(_town):
		return
	var from_id := _picker_id(_from_picker)
	var kind := _picker_id(_kind_picker)
	var to_id := _picker_id(_to_picker)
	# Re-read the town so a stale preview cannot commit an invalid link.
	_model = MODEL.collect(_town)
	var result: Dictionary = MODEL.validate(_model, from_id, kind, to_id)
	if not bool(result["ok"]):
		_update_preview()
		return
	var tie := FamilyTie.new()
	tie.from_id = from_id
	tie.kind = kind
	tie.to_id = to_id
	var before: Array = _town.get("family_ties").duplicate()
	var after: Array = before.duplicate()
	after.append(tie)
	_apply_tie_change("Add family tie", before, after, "Added: tie #%d" % after.size())


func _remove_tie(index: int) -> void:
	if not is_instance_valid(_town):
		return
	var current: Array = _town.get("family_ties")
	if index < 0 or index >= current.size():
		return
	var before: Array = current.duplicate()
	var after: Array = before.duplicate()
	after.remove_at(index)
	_apply_tie_change("Remove family tie", before, after, "Removed tie #%d." % (index + 1))
