extends SceneTree

# Coins: every won room pays its share of the floor's purse once, also after leaving and continuing, a boss pays 4.
# The shop: a ware bought stays sold on its floor, one costs half, and one may go on the tab, paid off with every second coin.

const PURSE := {1: 10, 2: 10, 3: 16}

var gm
var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n): for i in n: await physics_frame
func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func snap(what): return pl().DebugSnapshot()[what]
func ready_run() -> bool:
	for i in 400:
		await physics_frame
		if i > 60 and not paused and rm() != null and pl() != null: return true
	return false
func start(seed_code, hero = 0):
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(seed_code)
	gm.StartNewRun()
	await ready_run()
	pl().DebugInvincible = true
func quit_and_continue():
	gm.ReturnToMenu()
	await ticks(100)
	gm.ContinueSavedRun()
	await ready_run()
	await ticks(10)
	pl().DebugInvincible = true

func rooms(type) -> Array:
	var out = []
	for y in 9: for x in 9:
		if int(rm().DebugLayout()[y * 9 + x]) == type and Vector2i(x, y) != Vector2i(4, 4): out.append(Vector2i(x, y))
	return out

# Enters a room and wins it; how many coins that paid
func win(cell) -> int:
	rm().EnterRoom(cell, "center")
	pl().global_position = Vector2(100, 100)
	await ticks(3)
	var before = snap("coins")
	for e in get_nodes_in_group("enemies"):
		if not e.is_queued_for_deletion(): e.DebugSetHealth(0.1); e.TakeDamage(5.0, false)
	var got = snap("coins") - before
	return got

func wares() -> Array:
	return rm().CurrentRoom.get_children().filter(func(n): return n.get_script() != null and not n.is_queued_for_deletion() \
		and ("ConsumablePickup" in n.get_script().resource_path or "ItemPedestal" in n.get_script().resource_path) and n.Price > 0 \
		and n.find_child("PriceLabel", true, false).visible)   # a bought pedestal stays there empty
func ware(cheapest = true):
	var w = wares()
	w.sort_custom(func(a, b): return a.Price < b.Price)
	return null if w.is_empty() else (w[0] if cheapest else w[-1])
func shop():
	rm().EnterRoom(rm().DebugFindRoom(4), "center")
	pl().global_position = Vector2(200, 620)
	await ticks(30)
func tag(w) -> String: return "%s %d of %d" % [w.position, w.Price, w.FullPrice]

func run():
	await ticks(20)
	# ── What rooms and bosses pay
	for seed_code in ["31337", "77", "4242"]:
		await start(seed_code)
		for floor in [1, 2, 3]:
			if floor > 1: gm.NextFloor(); await ticks(40)
			var cells = rooms(1)
			var paid = []
			for c in cells: paid.append(await win(c))
			var sum = paid.reduce(func(a, b): return a + b, 0)
			ok("seed %s floor %d: the rooms pay the purse" % [seed_code, floor], sum == PURSE[floor] and paid.max() - paid.min() <= 1, str(paid))
			if floor == 1:
				ok("seed %s: a won room pays nothing again" % seed_code, await win(cells[0]) == 0)
	await start("31337")
	var cells = rooms(1)
	var first = await win(cells[0])
	var had = snap("coins")
	await quit_and_continue()
	ok("won coins are kept after quitting at once", snap("coins") == had and first > 0, "%d %d" % [had, snap("coins")])
	var rest = 0
	for c in cells.slice(1): rest += await win(c)
	ok("the purse is whole after continuing", first + rest == 10, "%d + %d" % [first, rest])
	pl().DebugSetCoins(0)
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	for e in get_nodes_in_group("enemies"): if e.has_method("DebugEndIntro"): e.DebugEndIntro(); e.DebugKill()
	ok("a boss pays 4, at once", snap("coins") == 4, str(snap("coins")))

	await start("31337")
	pl().GrantRelic("gamblers_eye")
	var twice = 0
	for c in rooms(1): twice += await win(c)
	ok("Gambler's Eye doubles the purse", twice == 20, str(twice))
	await start("31337", 6)
	var tithe = 0
	for c in rooms(1): tithe += await win(c)
	ok("the Tithe Warden gets half, and their 50% more", tithe == 8, str(tithe))

	# ── The shop
	var halves = {}
	for i in 24:
		await start(str(500 + i))
		await shop()
		var sales = wares().filter(func(w): return w.Price < w.FullPrice)
		if sales.size() != 1 or sales[0].Price != (sales[0].FullPrice + 1) / 2:
			ok("one ware costs half", false, "seed %d: %s" % [500 + i, wares().map(tag)])
		else: halves[sales[0].position] = halves.get(sales[0].position, 0) + 1
	ok("one ware costs half, not always the same", halves.size() >= 4, str(halves))

	await start("4242")
	await shop()
	var all = wares().map(tag)
	pl().DebugSetCoins(99)
	var count = wares().size()
	for i in count:
		var w = ware()
		var coins = snap("coins")
		var price = w.Price
		pl().global_position = w.global_position
		await ticks(20)
		if i == 0: ok("with money a touch buys", snap("coins") == coins - price and wares().size() == count - 1, "%d -> %d, price %d" % [coins, snap("coins"), price])
		pl().global_position = Vector2(200, 620)
		await ticks(5)
		if i == 1:
			var left = wares().map(tag)
			await shop()
			ok("bought wares stay sold after coming back", wares().map(tag) == left, "%s -> %s" % [left, wares().map(tag)])
			await quit_and_continue()
			ok("and after continuing", wares().map(tag) == left, str(wares().map(tag)))
	ok("everything can be bought once", wares().is_empty(), str(wares().map(tag)))
	gm.NextFloor(); await ticks(40)
	await shop()
	ok("the next floor's shop is full again", wares().size() >= 4, str(wares().size()))

	# ── The tab
	await start("4242")
	await shop()
	ok("a new run has the same wares again", wares().map(tag) == all, str(all))
	pl().DebugSetCoins(4)
	var dear = ware(false)
	var dear_price = dear.Price
	pl().global_position = dear.global_position
	await ticks(45)
	ok("walking past takes nothing on the tab", snap("debt") == 0 and is_instance_valid(dear) and snap("coins") == 4)
	pl().global_position = Vector2(200, 620)
	await ticks(10)
	pl().global_position = dear.global_position
	await ticks(40)
	ok("the second must be in one piece", snap("debt") == 0)
	await ticks(40)
	ok("standing there takes it: what one has, the rest is debt", snap("coins") == 0 and snap("debt") == dear_price - 4, "%d of %d" % [snap("debt"), dear_price])
	var debt = snap("debt")
	pl().global_position = Vector2(200, 620)
	await ticks(5)
	var other = ware(false)
	pl().global_position = other.global_position
	await ticks(120)
	ok("no second ware on the tab", snap("debt") == debt and snap("coins") == 0)
	pl().global_position = Vector2(200, 620)
	await ticks(5)
	pl().AddCoins(1)
	ok("the first coin is the hero's", snap("coins") == 1 and snap("debt") == debt)
	await quit_and_continue()
	ok("the debt is saved", snap("debt") == debt and snap("coins") == 1, "%d" % snap("debt"))
	pl().AddCoins(1)
	ok("the second is the Broker's, also after continuing", snap("coins") == 1 and snap("debt") == debt - 1, "%d %d" % [snap("coins"), snap("debt")])
	gm.NextFloor(); await ticks(40)
	ok("the debt goes along to the next floor", snap("debt") == debt - 1)
	pl().AddCoins((debt - 1) * 2 + 5)
	ok("paid off, every coin is the hero's again", snap("debt") == 0 and snap("coins") == 1 + debt - 1 + 5, "%d %d" % [snap("coins"), snap("debt")])
	pl().AddCoins(3)
	ok("and stays so", snap("coins") == debt + 8, str(snap("coins")))

	await start("4242", 6)
	await shop()
	pl().DebugSetCoins(1)
	var w = ware(false)
	pl().global_position = w.global_position
	await ticks(120)
	ok("the Tithe Warden gets no credit", snap("debt") == 0 and snap("coins") == 1)
	var hearts = []
	for i in 12:
		await start(str(500 + i), 6)
		await shop()
		for x in wares(): if "ConsumablePickup" in x.get_script().resource_path and x.Type == 0: hearts.append(x.Price)
	ok("a heart, three coins to them, never costs them less", hearts.size() > 0 and hearts.min() == 3 and hearts.max() == 3, str(hearts))
	await start("4242")
	ok("a new run has no debt", snap("debt") == 0)
	finish()
