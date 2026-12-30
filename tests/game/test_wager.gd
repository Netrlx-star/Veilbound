extends SceneTree

# The Wager in a guest room: three coins that the next fight brings few hits. Every blow counts, whoever pays for it, also after Continue.
# Won: the stake and a bomb or a key, and the Broker takes no share. Lost: the stake is gone at the hit. No hero can pay with their life.

var gm: Node
var hero: Node2D
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r: String in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func start(run_seed: String, who: int = 0) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = who
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await ticks(110)
	hero = get_first_node_in_group("player")

func reload() -> void:
	gm.ReturnToMenu()
	await ticks(70)
	gm.ContinueSavedRun()
	await ticks(110)
	hero = get_first_node_in_group("player")

func fights() -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	var layout: String = rooms().DebugLayout()
	for i in layout.length():
		if layout[i] == "1" and i != 40: out.append(Vector2i(i % 9, i / 9))
	return out

func foes() -> Array[Node]:
	return rooms().CurrentRoom.find_children("*", "CharacterBody2D", true, false).filter(func(e: Node) -> bool: return e.is_in_group("enemies") and not e.is_queued_for_deletion())

func kill_all() -> void:
	for e in foes(): e.TakeDamage(1000000.0, false)
	await ticks(12)

func enter(cell: Vector2i) -> void:
	hero.global_position = Vector2(640, 600)
	rooms().EnterRoom(cell, "bottom")
	await ticks(6)

func to_guest(right: bool = false) -> Node2D:
	await enter(rooms().DebugFindRoom(6))
	await ticks(30)
	return stand(right)

## The left stand is the bomb, the right one the key.
func stand(right: bool = false) -> Node2D:
	for n in get_nodes_in_group("event_stands"):
		if not n.is_queued_for_deletion() and rooms().CurrentRoom.is_ancestor_of(n) and (n.position.x > 640) == right: return n
	return null

func choose(s: Node2D) -> void:
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)
	hero.global_position = s.global_position
	await ticks(75)
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)

func coins() -> int: return hero.DebugSnapshot()["coins"]
func state() -> String: return rooms().DebugGuest().get_slice("|", 5)
func hits() -> int: return int(rooms().DebugGuest().get_slice("|", 6))

func hit() -> void:
	hero.DebugInvincible = false
	hero.TakeDamage(1)
	await ticks(3)
	hero.DebugInvincible = true
	await ticks(100)

func run() -> void:
	await ticks(20)
	await start("11")
	var wagers: Array[String] = []
	for s in range(11, 60):
		if rooms().DebugGuestKind(str(s), 1) == "wager": wagers.append(str(s))
	table()
	await won(wagers[0])
	await lost(wagers[0])
	await in_debt(wagers[1])
	await second_floor()
	for who in 8: await everyone(wagers[2], who)
	finish()

## Blades 0, shooters 0/1/3, the Sundered 0/1/2. The Mummer is judged by what they rolled.
func table() -> void:
	var wrong: Array[String] = []
	var wanted := {0: [0, 1, 3], 1: [0, 0, 0]}
	for who: int in wanted:
		for f in 3:
			var got: int = rooms().DebugHitsAllowed(who, [1, 2, 4][f])
			if got != wanted[who][f]: wrong.append("%d on %d: %d" % [who, [1, 2, 4][f], got])
	var all := []
	for who in 8: all.append(rooms().DebugHitsAllowed(who, 4))
	ok("hits_allowed", wrong.is_empty() and 2 in all, "%s %s" % [wrong, all])

func won(with_wager: String) -> void:
	await start(with_wager)
	hero.DebugInvincible = true
	hero.DebugSetCoins(2)
	await enter(fights()[0])
	for e in foes(): e.TakeDamage(1000000.0, false)
	await ticks(2)
	var usual: int = coins() - 2   # what this room pays without a wager
	await start(with_wager)
	hero.DebugInvincible = true
	hero.DebugSetCoins(5)
	var keys: int = hero.DebugSnapshot()["keys"]
	var s := await to_guest(true)
	ok("the_card", s.DebugOffer().contains("you are not hit") and s.DebugOffer().contains("3¢ back and a key") and s.DebugCan(), s.DebugOffer())
	hero.global_position = s.global_position
	await ticks(25)
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(50)
	ok("not_in_passing", coins() == 5 and state() == "", coins())
	await choose(s)
	ok("staked", coins() == 2 and state() == "key", "%d %s" % [coins(), state()])
	ok("one_bet", not s.DebugCan() and not stand(false).DebugCan(), stand(false).DebugOffer())
	await reload()
	ok("saved", coins() == 2 and state() == "key", rooms().DebugGuest())
	await enter(fights()[0])
	var before: int = coins()
	hero.DebugInvincible = true
	for e in foes(): e.TakeDamage(1000000.0, false)
	await ticks(2)
	ok("won", state() == "" and hero.DebugSnapshot()["keys"] == keys + 1 and coins() == before + usual + 3, "%d coins, before %d, the room pays %d" % [coins(), before, usual])
	s = await to_guest()
	ok("no_second_bet", not s.DebugCan() and s.DebugOffer().contains("No more bets"), s.DebugOffer())

func lost(with_wager: String) -> void:
	await start(with_wager)
	hero.DebugInvincible = true
	hero.DebugSetCoins(3)
	var s := await to_guest()
	await hit()
	await choose(s)
	ok("a_hit_before_does_not_count", state() == "bomb" and coins() == 0, rooms().DebugGuest())
	await hit()
	ok("nor_one_outside_a_fight", state() == "bomb", rooms().DebugGuest())
	await enter(fights()[0])
	var bombs: int = hero.DebugSnapshot()["bombs"]
	await hit()
	ok("one_hit_loses_it", state() == "", rooms().DebugGuest())
	await kill_all()
	ok("nothing_back", hero.DebugSnapshot()["bombs"] <= bombs + 1 and state() == "", hero.DebugSnapshot()["bombs"])

## The Broker takes every second coin that comes in, but not of the stake.
func in_debt(with_wager: String) -> void:
	await start(with_wager)
	hero.DebugInvincible = true
	hero.DebugSetCoins(3)
	hero.DebugSetDebt(5)
	var s := await to_guest()
	await choose(s)
	ok("staked_in_debt", state() == "bomb" and coins() == 0, rooms().DebugGuest())
	await enter(fights()[0])
	hero.MoveCoins(3)
	ok("no_share_for_the_broker", coins() == 3 and hero.DebugSnapshot()["debt"] == 5, "%d, debt %s" % [coins(), hero.DebugSnapshot()["debt"]])

## A shooter on floor 2 may be hit once, and the count survives Continue.
func second_floor() -> void:
	var with_it := ""
	for s in range(11, 60):
		if with_it == "" and rooms().DebugGuestKind(str(s), 2) == "wager": with_it = str(s)
	await start(with_it)
	gm.NextFloor()
	await ticks(20)
	hero.DebugInvincible = true
	hero.DebugSetHealthPool(20)
	hero.DebugSetCoins(3)
	var s := await to_guest()
	ok("one_hit_allowed", s != null and s.DebugOffer().contains("hit once at most"), rooms().DebugGuest())
	await choose(s)
	var cell := fights()[0]
	await enter(cell)
	await hit()
	ok("still_on", state() == "bomb" and hits() == 1, rooms().DebugGuest())
	await reload()
	hero.DebugInvincible = true
	ok("the_hit_is_saved", state() == "bomb" and hits() == 1, rooms().DebugGuest())
	hero.DebugSetHealthPool(20)
	await hit()
	ok("the_second_loses_it", state() == "", rooms().DebugGuest())

## Every hero: no coins, no bet; with coins it runs, and the hero still lives at half a heart.
func everyone(with_wager: String, who: int) -> void:
	await start(with_wager, who)
	hero.DebugInvincible = true
	var tithe := who == 6
	hero.DebugSetCoins(5 if tithe else 2)
	hero.DebugSetHealth(1)
	var s := await to_guest()
	await choose(s)
	var poor: bool = state() == "" and coins() == (5 if tithe else 2) and s.DebugOffer().contains("Need More")
	hero.DebugSetCoins(6 if tithe else 3)
	await choose(s)
	ok("hero_%d" % who, poor and state() == "bomb" and coins() == (3 if tithe else 0) and gm.IsRunActive, "%s %d coins" % [rooms().DebugGuest(), coins()])
