extends SceneTree

# The first ten minutes: arrows win over F and old settings move once, the first room's floor names the real keys, every item
# explains itself before it is taken, every hit has a name for "Felled by", hints never overlap, and no text is under 12 px.

const FOES := "res://scenes/enemies/%s.tscn"
const BOSSES := ["BossEnemy", "ShadowWeaverBoss", "VeilSovereignBoss"]
var gm
var sm
var results := []

func ok(label: String, cond: bool, detail = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func hero(): return get_first_node_in_group("player")
func keys() -> Node: return current_scene.find_child("FloorKeys", true, false)
func cap(id: String) -> String:
	var n = keys().find_child(id, false, false) if keys() != null else null
	return n.get_node("Keys").text if n != null else ""
func room() -> Node2D:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c.CurrentRoom
	return null
func guide() -> Label: return current_scene.find_child("GuideHint", true, false)
func parry() -> Label: return current_scene.find_child("ParryHint", true, false)

func start() -> void:
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(110)

func small_texts(from: Node, where: String) -> Array:
	var bad := []
	for c in from.find_children("*", "Control", true, false):
		if not (c is Label or c is Button or c is LineEdit): continue
		if c.get_theme_font_size("font_size") < 12: bad.append("%s:%s=%d" % [where, c.name, c.get_theme_font_size("font_size")])
	return bad

func aim() -> void:
	ok("a_new_player_has_arrows_and_F", sm.ShootingMode == 2)
	var f := ConfigFile.new()
	f.load("user://settings.cfg")
	f.set_value("Gameplay", "ShootingMode", 0)
	f.set_value("Gameplay", "ControlsVersion", 1)   # an old file has no marker, which reads as 1
	f.save("user://settings.cfg")
	sm.LoadSettings()
	ok("an_old_file_moves_to_both", sm.ShootingMode == 2)
	sm.SetShootingMode(0)
	sm.LoadSettings()
	ok("a_later_choice_stays", sm.ShootingMode == 0)
	sm.SetShootingMode(2)

func floor_marks() -> void:
	ok("first_room_names_the_keys", cap("move") == "W A S D" and cap("attack") == "CLICK, ARROWS or F" and cap("dash") == "SHIFT or RIGHT CLICK", "%s | %s | %s" % [cap("move"), cap("attack"), cap("dash")])
	Input.action_press("move_right")
	await ticks(3)
	Input.action_release("move_right")
	Input.action_press("shoot_facing")
	Input.action_press("shoot_up")
	await ticks(2)
	var dirs := []
	for i in 60:
		for n in current_scene.get_children():
			if n.get_script() != null and n.get_script().resource_path.ends_with("/Projectile.cs"): dirs.append(n.Direction)
		await physics_frame
	Input.action_release("shoot_facing")
	Input.action_release("shoot_up")
	ok("a_held_arrow_beats_F", dirs.size() > 0 and dirs.all(func(d): return d.y < -0.7), str(dirs.slice(0, 2)))
	await ticks(70)
	ok("used_marks_are_gone", cap("move") == "" and cap("attack") == "" and cap("dash") != "")
	await start()
	ok("and_stay_gone", cap("move") == "" and cap("attack") == "" and cap("dash") != "")
	sm.ShowHintsAgain()
	sm.ApplyKeybind("move_up", KEY_I, false)
	gm.DebugStartTrial("oath_of_steel")
	await ticks(110)
	ok("a_rebound_key_shows_its_name", cap("move").begins_with("I "), cap("move"))
	ok("no_dash_mark_without_a_dash", cap("dash") == "" and cap("attack") != "")
	sm.ApplyKeybind("move_up", KEY_W, false)
	paused = true
	sm.SetShootingMode(0)
	await process_frame
	paused = false
	await ticks(2)
	ok("marks_follow_a_change_in_the_pause", cap("attack") == "F" and cap("move") == "W A S D", "%s | %s" % [cap("attack"), cap("move")])
	sm.SetShootingMode(2)

func cards() -> void:
	hero().DebugInvincible = true
	var scene := load("res://scenes/items/ItemPedestal.tscn")
	var mid := Vector2(640, 360)
	hero().global_position = mid + Vector2(0, 120)
	var a = scene.instantiate()
	a.SetRelic("Veil Tear")
	room().add_child(a)
	a.global_position = mid
	await ticks(3)
	ok("a_free_item_explains_itself", a.CardText.contains("Veil Tear") and a.CardText.contains("RELIC") and a.CardText.contains("Damage"), a.CardText.replace("\n", " / "))
	var bad := []
	var tallest := 0.0
	for size in 3:
		sm.SetTextSize(size)
		for id in a.DebugCatalog():
			a.DebugShow(id)
			await ticks(3)
			var r: Rect2 = a.DebugCardRect()
			tallest = maxf(tallest, r.size.y)
			if a.CardText == "" or r.size.x > 260 or r.size.y > 170 or not Rect2(0, 0, 1280, 720).encloses(r): bad.append("%d:%s %s" % [size, id, r])
	sm.SetTextSize(1)
	ok("every_item_fits_its_card", bad.is_empty(), "tallest %.0f %s" % [tallest, str(bad.slice(0, 4))])
	for y in [40.0, 680.0]:
		a.global_position = Vector2(30, y)
		hero().global_position = Vector2(100, clampf(y, 120, 600))
		await ticks(4)
		if a.CardText != "": ok("card_stays_on_screen_%d" % y, Rect2(0, 0, 1280, 720).encloses(a.DebugCardRect()), str(a.DebugCardRect()))
	a.global_position = mid
	hero().global_position = mid + Vector2(0, 120)
	var b = scene.instantiate()
	b.SetRelic("Astral Boots")
	room().add_child(b)
	b.global_position = mid + Vector2(120, 0)
	await ticks(4)
	ok("only_the_nearest_shows_a_card", a.CardText != "" and b.CardText == "")
	hero().global_position = mid + Vector2(-250, 0)   # not down: there is a door
	await ticks(4)
	ok("no_card_from_afar", a.CardText == "" and b.CardText == "")
	b.queue_free()
	hero().GrantActiveItem("Bellshatter", -1)
	a.SetActive("Hourglass of Time")
	hero().global_position = mid + Vector2(0, 120)
	await ticks(4)
	var chalice := "Crimson Chalice"
	hero().GrantRelic("thorned_rosary")
	hero().GrantActiveItem(chalice, -1)
	a.SetActive("Bloodbound Dagger")
	await ticks(4)
	ok("a_replaced_item_no_longer_counts_for_its_set", a.CardText.contains("Bloodsworn 2 of 3") and not a.CardText.contains("Completes"), a.CardText.replace("\n", " / "))
	hero().GrantActiveItem("Bellshatter", -1)
	a.SetActive("Hourglass of Time")
	await ticks(4)
	ok("it_names_what_it_replaces", a.CardText.contains("Replaces your Bellshatter"), a.CardText.replace("\n", " / "))
	a.queue_free()
	await ticks(3)

func causes() -> void:
	hero().DebugInvincible = false
	hero().DebugSetHealthPool(400)
	var names := {}
	for kind in ["SlimeEnemy", "FlyEnemy", "ChaserEnemy", "ShooterEnemy", "ChargerEnemy", "TurretEnemy", "GuardEnemy"]:
		var foe = load(FOES % kind).instantiate()
		room().add_child(foe)
		foe.HarmlessFor = 0.0
		var hp: int = hero().DebugHealth()
		for i in 300:
			foe.global_position = hero().global_position + Vector2(24, 0)
			await physics_frame
			if hero().DebugHealth() < hp: break
		names[kind] = hero().DebugHurtBy
		foe.queue_free()
		for n in get_nodes_in_group("enemy_projectiles"): n.queue_free()
		await ticks(70)
	ok("every_foe_has_a_name", names.values().all(func(n): return n != "" and n != "the dark"), str(names))
	var shooter = load(FOES % "ShooterEnemy").instantiate()
	room().add_child(shooter)
	shooter.global_position = hero().global_position + Vector2(220, 0)
	for i in 400:
		await physics_frame
		if get_nodes_in_group("enemy_projectiles").size() > 0: break
	shooter.queue_free()
	await ticks(150)
	ok("a_dead_shooters_shot_has_a_name", hero().DebugHurtBy == "a Shooter's tear", hero().DebugHurtBy)
	for scene in BOSSES:
		var seen := {}
		var boss = load("res://scenes/bosses/%s.tscn" % scene).instantiate()
		room().add_child(boss)
		boss.global_position = Vector2(640, 260)
		await ticks(10)
		boss.DebugEndIntro()
		var hp: int = hero().DebugHealth()
		for i in 2400:
			hero().global_position = Vector2(640, 420)
			await physics_frame
			if hero().DebugHealth() < hp: seen[hero().DebugHurtBy] = true
			hp = hero().DebugHealth()
			if hp < 60: hero().DebugSetHealth(400); hp = 400
		ok(scene + "_attacks_have_names", seen.size() > 1 and not seen.has("") and not seen.has("the dark"), str(seen.keys()))
		boss.queue_free()
		for n in get_nodes_in_group("enemies") + get_nodes_in_group("enemy_projectiles"): n.queue_free()
		await ticks(20)

func hints() -> void:
	sm.ShowHintsAgain()
	await start()
	hero().TakeDamage(1)
	await ticks(3)
	ok("losing_health_explains_the_rally", guide().visible and guide().text.contains("Hit back"), guide().text)
	ok("counted", sm.HintsLeft("rally") == 2)
	hero().DebugStrikeBack(false)
	await ticks(3)
	ok("one_hit_is_not_enough", sm.HintsLeft("rally") == 2)
	hero().DebugStrikeBack(false)
	await ticks(3)
	ok("hitting_back_ends_it_for_good", sm.HintsLeft("rally") == 0)
	await ticks(40)
	parry().visible = true
	hero().GrantActiveItem("Bellshatter", -1)
	hero().DebugUseActive()
	var both := false
	for i in 60:
		await physics_frame
		if parry().visible and guide().visible: both = true
	ok("never_two_hints_at_once", not both)
	parry().visible = false
	await start()
	hero().GrantActiveItem("Rite Candle", -1)
	hero().DebugUseActive()
	await ticks(5)
	ok("a_burnt_out_item_is_not_said_to_recharge", not guide().visible and sm.HintsLeft("recharge") > 0, guide().text)
	hero().GrantActiveItem("Bellshatter", -1)
	hero().DebugUseActive()
	await ticks(5)
	ok("a_used_item_explains_recharging", guide().visible and guide().text.contains("recharge"), guide().text)
	hero().GrantActiveItem("Hourglass of Time", -1)
	await ticks(5)
	ok("another_item_is_no_recharge", sm.HintsLeft("recharge") > 0)

func texts() -> void:
	var bad := small_texts(current_scene, "game")
	for s in ["MainMenu", "PauseMenu", "SettingsMenu", "GameOverScreen", "AccountModal", "LeaderboardModal"]:
		var ui = load("res://scenes/ui/%s.tscn" % s).instantiate()
		var layer := CanvasLayer.new()
		root.add_child(layer)
		layer.add_child(ui)
		await ticks(6)
		bad += small_texts(ui, s)
		if s == "MainMenu":
			var account = ui.find_child("AccountModal", true, false)
			ok("no_account_window_at_start", account != null and not account.visible)
			ok("plain_play_button", ui.find_child("PlayButton", true, false).text.contains("PLAY"))
		layer.queue_free()
		await ticks(2)
	ok("no_text_under_12_px", bad.is_empty(), str(bad.slice(0, 8)))

func the_end() -> void:
	hero().DebugInvincible = false
	await ticks(70)
	hero().DebugSetHealth(1)
	var foe = load(FOES % "SlimeEnemy").instantiate()
	room().add_child(foe)
	foe.HarmlessFor = 0.0
	for i in 300:
		if is_instance_valid(foe): foe.global_position = hero().global_position + Vector2(24, 0)
		await physics_frame
		if hero().DebugHealth() <= 0: break
	var line := ""
	for i in 400:
		await physics_frame
		var screen = root.find_child("GameOverScreen", true, false)
		if screen != null and screen.visible: line = screen.find_child("SubtitleLabel", true, false).text; break
	ok("the_end_screen_names_the_killer", line.begins_with("Felled by a Slime") and line.contains("\n"), line)

func run() -> void:
	await ticks(10)
	aim()
	await start()
	await floor_marks()
	await start()
	await cards()
	await causes()
	await hints()
	await texts()
	await the_end()
	finish()
