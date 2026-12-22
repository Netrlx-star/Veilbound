extends SceneTree

# Save and continue: a run with 6 relics and an active item auto-saves on entering a room;
# continuing restores the same loadout, its synergies and items left lying in rooms.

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
# separate user data folder, so the player's own saves are never touched.

var frame := 0
var gm
var before := ""
var memo_drops := ""

func _initialize():
	gm = root.get_node_or_null("GameManager")
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not using the isolated test data folder"); quit(3)

func player():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		var s = c.get_script()
		if s and s.resource_path.ends_with("RoomManager.cs") and not c.is_queued_for_deletion(): return c
	return null

func _physics_process(_delta):
	frame += 1
	if frame >= 600:
		ok("timeout", false); finish(); return false
	if frame == 10:
		gm.StartNewRun()
	if frame == 60:
		var p = player()
		for r in ["Viper Fang", "Solar Core", "Death Scythe", "Twin Prism", "Trinity Core", "Rubber Core"]:
			p.GrantRelic(r)
		p.GrantActiveItem("Hourglass of Time", 2)
		before = p.DebugLoadoutSummary()
		for i in 3: p.DebugAttack(Vector2.RIGHT)   # the Wanderer's next attack is a Bright Star
		var r = rm()
		r.RegisterDropped("trinket", "cracked_bell", 0, Vector2(300, 300))   # an item swapped out and left here
		memo_drops = r.DebugDropState()
		r.EnterRoom(r.CurrentRoomPos, "center")  # triggers the real auto-save
	if frame == 80:
		ok("autosave_written", FileAccess.file_exists("user://veilbound_run_guest.json"))
		gm.ContinueSavedRun()
	if frame == 140:
		var p = player()
		var after = p.DebugLoadoutSummary()
		ok("loadout_identical_after_continue", after == before, after)
		ok("power_still_ready", p.DebugSnapshot()["power_ready"])
		ok("synergies_restored", p.HasSynergy("caustic_flame") and p.HasSynergy("reaper_ricochet") and p.HasSynergy("prism_storm"))
		ok("left_behind_items_restored", rm().DebugDropState() == memo_drops and memo_drops.ends_with("left=1"), memo_drops + " -> " + rm().DebugDropState())
		finish()
	return false
