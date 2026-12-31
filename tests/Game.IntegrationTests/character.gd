extends SceneTree
## At 20 fps a cardinal tile takes exactly five frames. No external art required.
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

func walk(direction: int) -> void:
	var start := player.position
	var first := 16 + 6 * direction
	var seen := {}
	Input.action_press(DIRECTIONS[direction])
	for sample in 10:
		# Release during the second tile. Its remaining distance must still animate.
		if sample == 7: Input.action_release(DIRECTIONS[direction])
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
	check(seen.size() == 6, "Expected a full walk cycle")
	check(player.position == start + AXES[direction] * 64, "Release must finish the second tile")
	await check_idle(direction)

func run() -> void:
	var sheet := ImageTexture.create_from_image(Image.create(384, 240, false, Image.FORMAT_RGBA8))
	var scene: Node = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	scene.set("PlayerSheetOverride", sheet)
	root.add_child(scene)
	await process_frame
	await process_frame
	player = scene.get_node("Traveller") as Sprite2D
	check(player.texture == sheet and player.hframes == 8 and player.vframes == 5, "Expected synthetic sheet")
	check(player.position == Vector2(464, 440) and player.offset == Vector2(0, -17), "Check foot pivot at spawn")
	await check_idle(0)
	for direction in 4: await walk(direction)
	Input.action_press("walk_right")
	Input.action_press("walk_down")
	for sample in 4:
		await process_frame
		check(player.frame >= 34 and player.frame <= 39, "Diagonal must face right")
	Input.action_release("walk_right")
	Input.action_release("walk_down")
	for sample in 5: await process_frame
	check(player.position == Vector2(496, 472), "Diagonal must finish one tile")
	await check_idle(3)
	# Walk south until blocked at the sea, then keep holding the key.
	Input.action_press("walk_down")
	for sample in 50: await process_frame
	check(player.position.y == 760, "Stop at the water")
	await check_idle(0)
	Input.action_release("walk_down")
	if not failed: print("Engawa character passed")
	quit(1 if failed else 0)
