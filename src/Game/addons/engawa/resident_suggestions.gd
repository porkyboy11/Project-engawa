@tool
extends RefCounted
## Editor suggestions only. Accepted values are ordinary ResidentSpec fields;
## no generator runs on export, load or a new morning.

const NAMES := [
	"Akira", "Asahi", "Ayame", "Chika", "Daichi", "Ema", "Fumi", "Gen",
	"Haruka", "Haruto", "Hinata", "Hotaru", "Itsuki", "Jun", "Kaede", "Kai",
	"Koharu", "Kouji", "Mai", "Makoto", "Minato", "Misaki", "Nagi", "Nanami",
	"Nao", "Ren", "Rin", "Riku", "Sakura", "Shiori", "Souta", "Tsubaki",
	"Umi", "Wakana", "Yamato", "Yoshiko", "Yuki", "Yuna"
]
const OPTIONAL := ["appearance", "interest", "hunger", "thirst"]


static func suggest(house: Node, slot: int, typed_name: String, vary: Array, roll: int) -> Dictionary:
	var town := house.get_parent()
	if not town or not town.has_method("cottages") or house.resolved_room_id() in ResidentSpec.CORE_ROOM_IDS:
		return {"error": "Select an extra cottage in Town."}
	if slot < 0 or slot > house.residents.size():
		return {"error": "The household changed. Reopen Autocomplete."}
	var current: ResidentSpec = house.residents[slot] if slot < house.residents.size() else null
	var ids := {}
	for reserved in ResidentSpec.CORE_RESIDENT_IDS:
		ids[reserved] = true
	var names := {"aki": true, "mio": true, "hana": true, "sachi": true}
	var used_beds := {}
	for cottage in town.cottages():
		if not ("residents" in cottage): continue
		for i in cottage.residents.size():
			var other: ResidentSpec = cottage.residents[i]
			if not other or (cottage == house and i == slot): continue
			ids[other.resident_id.strip_edges()] = true
			names[other.display_name.strip_edges().to_lower()] = true
			if cottage == house: used_beds[other.bed_id.strip_edges()] = true
	var free: Array[String] = []
	var fixtures := {}
	for obj in house.room().objects:
		var key := String(obj.id)
		fixtures[key] = true
		if house._object_template(key) in ["bed", "futon"] and not used_beds.has(key):
			free.append(key)
	if not fixtures.has("table") or not fixtures.has("kitchen_sink"):
		return {"error": "This cottage needs a table and kitchen_sink before anyone moves in."}
	if free.is_empty(): return {"error": "No free bed or futon. Place one in this cottage first."}
	free.sort()
	var original_bed := current.bed_id.strip_edges() if current else ""
	if original_bed != "" and not free.has(original_bed):
		return {"error": "Assigned bed '%s' is missing or taken. Correct or clear Bed ID first." % original_bed}
	var bed := original_bed if original_bed != "" else free[0]
	var label := current.display_name.strip_edges() if current else ""
	if label == "": label = typed_name.strip_edges()
	var id := current.resident_id.strip_edges() if current else ""
	if id != "" and (not ResidentSpec.is_valid_id(id) or ids.has(id)):
		return {"error": "Resident ID '%s' is invalid or taken. Correct or clear it first." % id}
	if label == "":
		var available := NAMES.filter(func(n): return not names.has(n.to_lower()))
		if available.is_empty(): available = NAMES.duplicate()
		var start := hash([house.resolved_room_id(), bed, id])
		label = available[posmod(start + roll, available.size())]
	if id == "":
		var base := String(house._slugify(label))
		if not ResidentSpec.is_valid_id(base): base = "resident"
		id = base
		var suffix := 2
		while ids.has(id):
			id = "%s_%d" % [base, suffix]
			suffix += 1
	var values := {
		"display_name": label, "resident_id": id, "bed_id": bed,
		"appearance": 1 + posmod(hash([id, "look"]) + roll, ResidentSpec.MAX_APPEARANCE),
		"interest": ResidentSpec.INTERESTS[posmod(hash([id, "interest"]) + roll, ResidentSpec.INTERESTS.size())],
		"hunger": 15 + posmod(hash([id, "hunger", roll]), 41),
		"thirst": 15 + posmod(hash([id, "thirst", roll]), 41),
	}
	if current:
		for key in values:
			if (key in OPTIONAL and not key in vary) or (key not in OPTIONAL and not String(current.get(key)).strip_edges().is_empty()):
				values[key] = current.get(key)
	return {"values": values}
