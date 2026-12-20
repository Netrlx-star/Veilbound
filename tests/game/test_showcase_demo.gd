extends SceneTree

var gm
var stage := 0
var t0 := 0
var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 40000: print("TEST TIMEOUT"); quit(2); return false
	match stage:
		0:
			if ms < 400: return false
			ok("guest_starts_locked", not gm.DebugIsUnlocked("char:mummer"))
			gm.DebugAddCounter("kills", 3)        # some real guest progress
			gm.DebugSetDemoMode(true)
			ok("demo_unlocks_all", gm.DemoMode and gm.DebugIsUnlocked("char:mummer") and gm.DebugIsUnlocked("mode:nightmare"))
			ok("demo_profile_separate", gm.DebugCounter("kills") == 0, str(gm.DebugCounter("kills")))
			gm.SelectedClass = 4
			gm.StartNewRun()
			stage = 1; t0 = Time.get_ticks_msec()
		1:
			if ms < 1600 or rm() == null or pl() == null: return false
			ok("showcase_seed", gm.DebugRunSeed() == "11", gm.DebugRunSeed())
			var typed = rm().DebugRoomItemsTyped()
			ok("showcase_items", typed.contains("3:splinterglass") and typed.contains("4:hollow_comet") and typed.contains("5:death_scythe"), typed)
			gm.EndRun(false)
			gm.DebugSetDemoMode(false)
			ok("back_to_guest", not gm.DemoMode and gm.DebugCounter("kills") == 3 and not gm.DebugIsUnlocked("char:mummer"),
				"kills=%d" % gm.DebugCounter("kills"))
			for r in results: print("TEST ", r)
			quit(0)
	return false
