extends SceneTree
## A deterministic market experiment, not a runtime game system.

const CART_CAPACITY := 4
const FOREST_PRICE := 3
const TRIP_COST := 6
const MAX_PREMIUM := 8
const LOGS_PER_HOME := 4
const DAYS_PER_HOME := 2

var failures := 0


class Town:
	var households := 4
	var homes := 2
	var stock := 0
	var work_left := 0
	var delivered := 0
	var burned := 0
	var committed := 0

	func daily_fuel() -> int:
		return ceili(households / 4.0)

	func order() -> int:
		var unstarted := maxi(0, households - homes - int(work_left > 0))
		return maxi(0, unstarted * LOGS_PER_HOME + 2 * daily_fuel() - stock)

	func receive_cart() -> int:
		# Buy to order: there is no guaranteed buyer for a full cart.
		var load_size := mini(CART_CAPACITY, order())
		if load_size == 0:
			return 0
		var net := -TRIP_COST - FOREST_PRICE * load_size
		for log_index in range(load_size):
			net += FOREST_PRICE + mini(MAX_PREMIUM, order())
			stock += 1
			delivered += 1
		return net

	func end_day(carpenter_available: bool) -> void:
		var fuel := mini(stock, daily_fuel())
		stock -= fuel
		burned += fuel
		if not carpenter_available:
			return
		if work_left == 0 and homes < households and stock >= LOGS_PER_HOME:
			stock -= LOGS_PER_HOME
			committed += LOGS_PER_HOME
			work_left = DAYS_PER_HOME
		if work_left > 0:
			work_left -= 1
			if work_left == 0:
				homes += 1


func _init() -> void:
	var stable := run_route(false)
	var growing := run_route(true)
	check(stable[0] > 0, "The initial shortage should pay for a trip.")
	check(stable[6] < 0, "Fuel demand alone should not pay for a trip.")
	check(growing[6] > 0, "A new household should revive the route.")
	check(growing[9] < 0, "The second building boom should also end.")
	var no_builder := Town.new()
	var no_timber := Town.new()
	for day in range(10):
		no_builder.receive_cart()
		no_builder.end_day(false)
		no_timber.end_day(true)
	check(no_builder.stock >= LOGS_PER_HOME and no_builder.homes == 2,
		"Timber alone cannot build a home.")
	check(no_timber.homes == 2, "A carpenter cannot build without timber.")
	print("Scenario checks: %d failure(s)" % failures)
	quit(0 if failures == 0 else 1)


func run_route(arrival: bool) -> Array[int]:
	print("\n", "New household on day 7" if arrival else "Stable population")
	print("day | morning order | logs sold | trip net | homes / households | yard at dusk")
	var town := Town.new()
	var returns: Array[int] = []
	for day in range(1, 11):
		if arrival and day == 7:
			town.households += 1
		var wanted := town.order()
		var before := town.delivered
		var net := town.receive_cart()
		returns.append(net)
		town.end_day(true)
		print("%3d | %13d | %9d | %8d | %5d / %10d | %d" % [day, wanted,
			town.delivered - before, net, town.homes, town.households, town.stock])
		check(town.stock >= 0 and town.stock + town.burned + town.committed == town.delivered,
			"All logs must be accounted for on day %d." % day)
		if day == 2:
			check(town.work_left == 1 and town.homes == 2, "Construction takes time.")
	check(town.homes == town.households, "All waiting families should be housed.")
	return returns


func check(passed: bool, message: String) -> void:
	if not passed:
		failures += 1
		push_error(message)
