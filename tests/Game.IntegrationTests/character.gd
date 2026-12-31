extends SceneTree
## Continuous walking at 20 fps: 6.4 px per frame, 32 px per tile. No external art required.
const DIRECTIONS := ["walk_down", "walk_up", "walk_left", "walk_right"]
const AXES := [Vector2.DOWN, Vector2.UP, Vector2.LEFT, Vector2.RIGHT]
var player: Sprite2D
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(condition: bool, description: String) -> void:
	if not condition:
		failed = true
		push_error(description)

func toggle_pause() -> void:
	var event: InputEventKey = InputMap.action_get_events("pause_time")[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)

func check_idle(direction: int) -> void:
	var seen := {}
	var feet := player.position
	for sample in 24:
		await process_frame
		check(player.position == feet, "Idle feet must stay planted")
		check(player.frame / 4 == direction, "Wrong idle facing: %d" % player.frame)
		seen[player.frame] = true
	check(seen.size() == 4, "Expected all four idle poses")

func hold(actions: Array, frames: int) -> void:
	for action in actions: Input.action_press(action)
	for sample in frames: await process_frame
	for action in actions: Input.action_release(action)

func walk(direction: int) -> void:
	var start := player.position
	var first := 16 + 6 * direction
	var seen := {}
	Input.action_press(DIRECTIONS[direction])
	for sample in 10:
		await process_frame
		check(player.frame >= first and player.frame < first + 6, "Walk interrupted at frame %d" % player.frame)
		seen[player.frame] = true
		if direction == 0 and sample == 2:
			var position := player.position
			var pose := player.frame
			toggle_pause()
			for freeze in 8:
				await process_frame
				check(player.position == position and player.frame == pose, "Pause must freeze mid-stride")
			toggle_pause()
	Input.action_release(DIRECTIONS[direction])
	check(seen.size() == 6, "Expected a full walk cycle")
	check(player.position == start + AXES[direction] * 64, "Ten frames must cover two tiles")
	await check_idle(direction)

func run() -> void:
	var sheet := ImageTexture.create_from_image(Image.create(384, 240, false, Image.FORMAT_RGBA8))
	var scene: Node = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	scene.set("PlayerSheetOverride", sheet)
	scene.set("NeighbourAppearance", 0)
	# Synthetic stride test needs open lawn for the uninterrupted diagonal.
	scene.get_node("Town/Garden").erase_cell(Vector2i(15, 14))
	scene.get_node("Town/Garden").erase_cell(Vector2i(16, 14))
	root.add_child(scene)
	await process_frame
	await process_frame
	player = scene.get_node("Traveller") as Sprite2D
	check(player.texture == sheet and player.hframes == 8 and player.vframes == 5, "Expected synthetic sheet")
	check(player.position == Vector2(464, 440) and player.offset == Vector2(0, -17), "Feet must sit 8 px below logical centre at spawn")
	await check_idle(0)
	for direction in 4: await walk(direction)
	# Releasing mid-tile stops at once; the old step-finishing rule is gone.
	await hold(["walk_right"], 2)
	check(player.position == Vector2(477, 440), "Two frames right is 12.8 px, rounded to 477")
	await check_idle(3)
	await hold(["walk_left"], 2)
	# Turning mid-tile takes effect on the very next frame, including into and out of diagonals.
	await hold(["walk_right"], 2)
	check(player.position == Vector2(477, 440), "Mid-tile before turning")
	await hold(["walk_left", "walk_down"], 1)
	check(player.position == Vector2(472, 445), "Immediate diagonal turn mid-tile: %s" % player.position)
	check(player.frame >= 28 and player.frame < 34, "Diagonal must face left: %d" % player.frame)
	await hold(["walk_down"], 1)
	check(player.position == Vector2(472, 451), "Immediate turn from diagonal to down: %s" % player.position)
	check(player.frame >= 16 and player.frame < 22, "Down turn must face down: %d" % player.frame)
	await hold([], 1)
	check(player.position == Vector2(472, 451), "Release after turning must stop at once")
	await hold(["walk_up"], 1)
	await hold(["walk_right", "walk_up"], 1)
	await hold(["walk_left"], 2)
	# Diagonal movement starts on its first frame at normalised speed (4.525 px per axis).
	Input.action_press("walk_right")
	Input.action_press("walk_down")
	for sample in 10:
		await process_frame
		if sample == 0: check(player.position == Vector2(469, 445), "Diagonal must move on its first frame: %s" % player.position)
		check(player.frame >= 34 and player.frame < 40, "Diagonal must face right: %d" % player.frame)
	Input.action_release("walk_right")
	Input.action_release("walk_down")
	check(player.position == Vector2(509, 485), "Ten diagonal frames cover two tiles along the diagonal")
	await check_idle(3)
	await hold(["walk_left", "walk_up"], 10)
	# Hold south through the gap until the sea stops us at logical y = 23.75 tiles (sprite y = 768).
	Input.action_press("walk_down")
	for sample in 56: await process_frame
	check(player.position == Vector2(464, 768), "Stop at the water: %s" % player.position)
	await check_idle(0)
	# Move away, then look back into the blocked shoreline. The body must stay
	# put, but the idle pose must turn towards the thing being faced.
	await hold(["walk_up"], 5)
	Input.action_press("walk_down")
	for sample in 8: await process_frame
	Input.action_release("walk_down")
	check(player.frame >= 0 and player.frame < 4, "Blocked input must turn the sprite toward the water")
	check(player.position == Vector2(464, 768), "Blocked input must not move through the water")
	Input.action_release("walk_down")
	if not failed: print("Engawa character passed")
	quit(1 if failed else 0)
