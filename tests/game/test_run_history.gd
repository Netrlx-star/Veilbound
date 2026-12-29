extends SceneTree

# Every finished run is remembered on this PC, for guests too: health lost and won back add up, relics keep their order, a continued run
# goes on counting, a showcase leaves nothing, and an older database is upgraded with a backup. Started with --seed=77.

var gm: Node
var results := []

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
func hero() -> Node: return get_first_node_in_group("player")
func start(seed_text := "") -> void:
	if seed_text != "": gm.DebugSetNextSeed(seed_text)
	gm.StartNewRun()
	await ticks(130)
func adds_up(r: Dictionary) -> bool:
	return int(r.StartHealth) + int(r.HealthWon) - int(r.HealthLost) == int(r.Health)
func stored() -> Array: return gm.DebugRunHistory()

func run() -> void:
	await ticks(30)
	gm.SelectedClass = 0
	await start("11")
	var h := hero()
	var first: int = h.DebugSnapshot()["hp"]
	h.TakeDamage(2)
	await ticks(80)
	h.UseHeart(1)
	h.TakeDamage(1)
	h.WinBack()
	h.GrantRelic("viper_fang")
	h.GrantRelic("veil_tear")
	await ticks(80)
	gm.DebugFinishSaving()
	gm.ReturnToMenu()
	await ticks(70)
	ok("a_run_left_behind_is_not_stored", stored().is_empty())
	gm.ContinueSavedRun()
	await ticks(130)
	h = hero()
	h.DebugSetHealth(1)
	h.TakeDamage(9)
	await ticks(60)
	var all := stored()
	ok("one_run", all.size() == 1, all.size())
	var r: Dictionary = all[0]
	print(r)
	ok("guest", r.ProfileKey == "guest")
	ok("what_it_was", r.Hero == "wanderer" and r.Difficulty == "Normal" and r.Kind == "standard" and r.Seed == "11" and r.ContentVersion == str(gm.DebugContentVersion()))
	ok("how_it_ended", r.Victory == "0" and r.Floor == "1" and r.KilledBy == "the dark")
	ok("health_adds_up", adds_up(r) and int(r.StartHealth) == first and r.Health == "0", r)
	ok("counted_over_the_break", int(r.HealthLost) >= 4 and r.RallyWon == "1" and int(r.HealthWon) >= 2)
	ok("lowest", r.LowestHealth == "0" and r.LowestFloor == "1")
	ok("relics_in_order", r.Relics == "viper_fang,veil_tear", r.Relics)

	ok("damage_wards_coins", r.Damage.split(",").size() == 5 and r.Wards == "0" and r.Coins == "0" and r.GivenUp == "0" and r.Partial == "0", r)
	ok("one_attack", r.Attack.begins_with("One attack 4 > ") and r.Attack.contains(" · every 0.36 s"), r.Attack)
	ok("no_pair", r.Synergies == "" and r.Burdens == "")

	# The seed from the command line
	await start()
	gm.EndRun(true)
	await ticks(10)
	r = stored()[-1]
	ok("chosen_seed", r.Seed == "77" and r.Kind == "seeded" and r.Victory == "1" and r.KilledBy == "" and adds_up(r), r)
	ok("nothing_lost", r.HealthLost == "0" and r.LowestFloor == "0")

	# A showcase
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugSetDemoMode(true)
	await start()
	gm.EndRun(false)
	await ticks(10)
	ok("a_showcase_stores_nothing", stored().size() == 2)
	gm.DebugSetDemoMode(false)
	await ticks(10)

	# A run that gives way to a new one is given up, from its first won room on
	await start("21")
	gm.ReturnToMenu()
	await ticks(70)
	await start("22")
	ok("left_in_the_first_room", stored().size() == 2, stored().size())
	hero().GrantRelic("viper_fang")
	hero().GrantRelic("solar_core")
	gm.OnRoomCleared()
	await ticks(10)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()
	await start("23")
	r = stored()[-1]
	ok("given_up", stored().size() == 3 and r.GivenUp == "1" and r.Victory == "0" and r.Seed == "22" and r.Rooms == "1" and r.Relics == "viper_fang,solar_core", r)
	ok("its_pair", r.Synergies == "caustic_flame", r.Synergies)
	gm.EndRun(false)
	await ticks(5)
	ok("only_once", stored().size() == 4)
	await start("24")
	gm.OnRoomCleared()   # and no door since
	hero().GrantRelic("viper_fang")
	gm.RestartRun()
	await ticks(130)
	r = stored()[-1]
	ok("restart_gives_it_up_as_it_stands", stored().size() == 5 and r.GivenUp == "1" and r.Seed == "24" and r.Rooms == "1" and r.Relics == "viper_fang", r)
	gm.EndRun(false)
	await ticks(5)
	var many := stored().size()

	# A database of release 4 or 5 keeps its runs
	gm.DebugUpgradeFromVersion4()
	var after := stored()
	ok("old_runs_are_kept", gm.DebugSchemaVersion() == 6 and after.size() == many and after[2].Relics == "viper_fang,solar_core" and after[2].Synergies == "" and after[2].Damage == "", after)
	var saved := false
	for f in DirAccess.get_files_at("user://"): saved = saved or f.ends_with(".bak-v4")
	ok("with_a_backup", saved)
	gm.DebugUpgradeFromVersion5()
	ok("runs_of_release_6_are_kept", gm.DebugSchemaVersion() == 6 and stored().size() == many and stored()[2].Path == "")
	gm.DebugMoveGuestRuns("user:999")
	after = stored()
	ok("a_merge_takes_them_along", after.size() == many and after.all(func(x: Dictionary) -> bool: return x.ProfileKey == "user:999"))

	# An older database: the backup is kept, the tables come back, runs are stored again
	gm.DebugUpgradeFromVersion3()
	ok("upgraded", gm.DebugSchemaVersion() == 6 and stored().is_empty())
	var kept := false
	for f in DirAccess.get_files_at("user://"): kept = kept or f.ends_with(".bak-v3")
	ok("backup_is_kept", kept, DirAccess.get_files_at("user://"))
	gm.DebugRegister("SomePlayer", "Local-Test-Only-3")
	var until := Time.get_ticks_msec() + 15000
	while not gm.DebugIsSignedIn() and Time.get_ticks_msec() < until: await process_frame
	await ticks(30)
	await start()
	gm.EndRun(true)
	await ticks(60)
	ok("a_chosen_seed_is_never_ranked", gm.DebugIsSignedIn() and gm.DebugLastRecordedRun() == "", gm.DebugLastRecordedRun())
	gm.ReturnToMenu()
	await ticks(70)
	await start("12")
	gm.EndRun(false)
	await ticks(60)
	ok("others_are", gm.DebugLastRecordedRun() != "")
	ok("own_profile", stored().size() == 2 and stored()[1].ProfileKey.begins_with("user:"), stored())
	finish()
