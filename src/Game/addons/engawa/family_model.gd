@tool
extends RefCounted
## Read-only presentation of the same reports used by Town.snapshot(). A
## proposed link is validated on a separate array, never by editing the scene.

const KINDS := FamilyTie.KINDS
const FORWARD := {"parent": "parent of", "grandparent": "grandparent of", "caregiver": "caregiver for",
	"partner": "partner of", "sibling": "sibling of"}
const REVERSE := {"parent": "child of", "grandparent": "grandchild of", "caregiver": "cared for by"}


static func kind_label(kind: String) -> String:
	return FORWARD.get(kind, kind)


static func picker_text(entry: Dictionary) -> String:
	return "%s · %s · %s" % [entry.name, entry.home, entry.id]


static func _describe(names: Dictionary, a: String, kind: String, b: String) -> String:
	return "%s → %s → %s" % [names.get(a, a), kind_label(kind), names.get(b, b)]


static func collect(town: Node) -> Dictionary:
	var households: Dictionary = town._household_report()
	var report: Dictionary = town._family_report(households.entries)
	var model := {"town": town, "households": households.entries, "linkable": [], "names": {},
		"builtin_ties": [], "authored_ties": [], "report": report, "warnings": households.warnings.duplicate()}
	model.warnings.append_array(report.warnings)
	var details := {}
	for home in households.entries:
		for data in home.residents: details[data.id] = data
	var counts := {}
	for person in report.people.values():
		counts[person.name] = int(counts.get(person.name, 0)) + 1
	for person in report.people.values():
		var id := String(person.id)
		var data: Dictionary = details.get(id, {})
		person["bed"] = data.get("bedId", "bed" if id in ["neighbour", "hana"] else "futon")
		person["details"] = data
		model.names[id] = person.name if counts[person.name] == 1 else "%s (%s)" % [person.name, id]
		# Exclude both copies, including any temporary export suffix.
		if report.raw_counts.get(id, 0) != (0 if person.builtin else 1): continue
		model.linkable.append({"name": person.name, "id": id, "home": person.roomId, "bed_id": person.bed})
	var valid_slots := {}
	for fact in report.facts:
		if fact.builtin:
			model.builtin_ties.append({"forward": _describe(model.names, fact.from, fact.kind, fact.to), "kind": fact.kind})
		else:
			valid_slots[fact.slot] = true
	var issue_index := 0
	for index in town.family_ties.size():
		var tie: FamilyTie = town.family_ties[index]
		var text := "Empty tie" if tie == null else _describe(model.names, tie.from_id.strip_edges(), tie.kind, tie.to_id.strip_edges())
		var issues := PackedStringArray()
		if not valid_slots.has(index + 1):
			# Town emits one blocker per rejected slot, in authored order.
			issues.append(report.blockers[issue_index])
			issue_index += 1
		model.authored_ties.append({"index": index, "forward": text, "valid": issues.is_empty(), "issues": issues})
	return model


static func validate(model: Dictionary, from_id: String, kind: String, to_id: String) -> Dictionary:
	var problems := PackedStringArray()
	var candidate := FamilyTie.new()
	candidate.from_id = from_id
	candidate.kind = kind
	candidate.to_id = to_id
	var proposed: Array = model.town.family_ties.duplicate()
	proposed.append(candidate)
	var checked: Dictionary = model.town._family_report(model.households, proposed)
	if checked.blockers.size() > model.report.blockers.size():
		problems.append(String(checked.blockers[-1]).trim_prefix("Family tie %d: " % proposed.size()))
	var forward := _describe(model.names, from_id, kind, to_id)
	var reverse := forward if FamilyTie.is_symmetric(kind) else _describe(model.names, to_id, REVERSE.get(kind, kind), from_id)
	return {"ok": problems.is_empty(), "problems": problems, "forward": forward, "reverse": reverse}


static func _pantry() -> Dictionary:
	var path := "res://content/authored/supplies.json"
	if not FileAccess.file_exists(path): return {}
	var supplies: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
	if not supplies is Dictionary: return {}
	var edible := {}
	var meals := {}
	for item in supplies.get("definitions", []):
		if item is Dictionary and item.get("edible", false): edible[item.id] = true
	for item in supplies.get("items", []):
		if item is Dictionary and edible.has(item.get("definitionId", "")):
			meals[item.roomId] = int(meals.get(item.roomId, 0)) + int(item.get("count", 1))
	return meals


static func census_text(model: Dictionary) -> String:
	var food := _pantry()
	for home in model.households: food[home.roomId] = home.food
	var homes := {}
	for person in model.report.people.values():
		if not homes.has(person.roomId): homes[person.roomId] = []
		homes[person.roomId].append(person)
	var beds := 0
	var lines := PackedStringArray()
	var issues: PackedStringArray = model.warnings.duplicate()
	for house in model.town.cottages():
		var id: String = house.resolved_room_id()
		if not homes.has(id): continue
		var members: Array = homes[id]
		var capacity := 0
		for obj in house.room().objects:
			if house._object_template(obj.id) in ["bed", "futon"]: capacity += 1
		beds += capacity
		var meals := int(food.get(id, 0))
		var days := float(meals) / (3 * members.size())
		var names := ", ".join(members.map(func(p): return p.name))
		var heading := "%s (%s) · %s" % [house.name, id, names]
		if days < 1: issues.append("Advisory: %s has less than one day of food." % heading)
		lines.append("\n" + heading)
		lines.append("beds %d/%d assigned, %d free · pantry %d meals ≈ %.1f days (%s)" % [members.size(), capacity,
			capacity - members.size(), meals, days, "built-in" if members[0].builtin else "authored"])
		for p in members:
			var details := PackedStringArray([p.lifeStage])
			if p.age > 0: details.append("age %d" % p.age)
			if p.details.has("occupation"): details.append(p.details.occupation)
			var row := "%s · %s · id %s · bed %s" % [p.name, ", ".join(details), p.id, p.bed]
			if p.details.get("varyLeisure", false): row += " · leisure varies"
			if p.details.get("varyNeeds", false): row += " · needs vary"
			lines.append(row)
	var count: int = model.report.people.size()
	var summary := "%d residents (player excluded) · %d occupied homes\n%d of %d beds assigned (%d free)\n%d authored + %d built-in ties" % [
		count, homes.size(), count, beds, beds - count, model.report.ties.size(), model.builtin_ties.size()]
	if not issues.is_empty(): summary += "\n\nNeeds attention:\n" + "\n".join(issues)
	return summary + "\n" + "\n".join(lines) + "\n\nEstimate: three meals per person per day."
