extends SceneTree

# Smoke tour: every hero, every relic at once, every active, attacks, enemies, floors 1-3,
# pause menu, save + continue, a win. Pass = no script errors / exceptions in the log.
const RELICS = ["veil_tear", "quickening_shard", "astral_boots", "soul_vessel", "ghost_needle", "twin_prism", "trinity_core",
	"death_scythe", "rubber_core", "viper_fang", "solar_core", "frost_needle", "hollow_comet", "splinterglass", "wraithglass_lens",
	"swelling_ember", "sermon_bell", "second_hand", "folded_veil", "heavy_reliquary", "thorned_rosary", "stormglass_vial", "winters_hymn", "witchfire_wick",
	"carrion_moths", "ossuary_drum", "bloodlust_sigil", "executioners_brand", "vampiric_thorn", "candle_ward", "shroud_of_ash",
	"last_vigil", "lucky_knucklebone", "gilded_edge", "tithe_purse", "gargoyle_pup", "orbiting_skull", "lantern_wisp",
	"hollowed_heart", "blindfold_veil", "gravebloom_seed", "returning_sickle", "lingering_shade", "bramble_mail", "bone_cage",
	"gravediggers_spade", "wardens_keyring", "grave_moth", "spectral_blade", "pact_of_hunger", "gamblers_eye", "bargain_of_bones", "ember_covenant"]
const ACTIVES = ["astral_burst", "hourglass_of_time", "alchemists_crucible", "bloodbound_dagger", "bellshatter",
	"shadowstep_charm", "ember_censer", "crimson_chalice", "coin_eater_idol", "mirror_of_rebuke", "rite_candle", "gravecall_horn"]
const TRINKETS = ["cracked_bell", "moth_eaten_glove", "wax_seal", "corroded_spur", "pilgrims_token", "gallows_reprieve"]
const OMENS = ["omen_of_the_lantern", "omen_of_the_hearth", "omen_of_plenty", "omen_of_the_veil"]
var gm
var hero := 0
var stage := 0
var t0 := 0
var step := 0
var log := []

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func spawn_wave():
	var scenes = ["FlyEnemy", "ChaserEnemy", "ShooterEnemy", "SlimeEnemy", "ChargerEnemy", "TurretEnemy", "GuardEnemy"]
	for i in scenes.size():
		var e = load("res://scenes/enemies/%s.tscn" % scenes[i]).instantiate()
		rm().CurrentRoom.add_child(e)
		e.global_position = pl().global_position + Vector2.from_angle(i * TAU / scenes.size()) * 170

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec(); step = 0

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 240000:
		print("TEST TIMEOUT hero=", hero, " stage=", stage); quit(2); return false
	match stage:
		0:
			if ms < 400: return false
			gm.DebugUnlockAll()
			gm.SelectedClass = hero
			gm.SelectedDifficulty = 2   # Nightmare: harshest numbers
			gm.DebugSetNextSeed(str(1000 + hero))
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1600 or pl() == null or rm() == null: return false
			for id in RELICS: pl().GrantRelic(id)
			pl().DebugSetTrinket(TRINKETS[hero % TRINKETS.size()])
			spawn_wave()
			next_stage()
		2:
			# 40 attack/active steps, 120 ms apart, all directions; actives cycled
			if ms < 120: return false
			t0 = Time.get_ticks_msec()
			var p = pl()
			if p == null: return false
			p.DebugSetHealth(6)
			p.DebugAttack(Vector2.from_angle(step * 0.7))
			if step % 4 == 0:
				p.GrantActiveItem(ACTIVES[(step / 4) % ACTIVES.size()], -1)
				p.DebugSetCoins(20)
				p.DebugUseActive()
			if step % 10 == 5:
				p.DebugSetOmen(OMENS[(step / 10) % OMENS.size()])
				p.UseOmen()
			if step % 13 == 0: spawn_wave()
			step += 1
			if step >= 40: next_stage()
		3:
			if ms < 300: return false
			var pause = current_scene.find_child("PauseMenu", true, false)
			if pause and pause.has_method("Open"):
				pause.Open()
			next_stage()
		4:
			if ms < 500: return false
			var pause = current_scene.find_child("PauseMenu", true, false)
			if pause and pause.has_method("Close"): pause.Close()
			elif pause: pause.visible = false
			paused = false
			gm.NextFloor()
			next_stage()
		5:
			if ms < 1200: return false
			spawn_wave()
			pl().DebugAttack(Vector2.RIGHT)
			gm.NextFloor()
			next_stage()
		6:
			if ms < 1200: return false
			gm.ReturnToMenu()
			next_stage()
		7:
			if ms < 1200: return false
			gm.ContinueSavedRun()
			next_stage()
		8:
			if ms < 1600 or pl() == null: return false
			var s = pl().DebugSnapshot()
			log.append("hero=%s floor=%d relics=%d synergies=%d companions=%s" % [s["hero"], gm.CurrentFloor, s["relics"].size(), s["synergies"].size(), str(s["companions"])])
			spawn_wave()
			for i in 6: pl().DebugAttack(Vector2.from_angle(i))
			next_stage()
		9:
			if ms < 800: return false
			gm.EndRun(true)
			hero += 1
			if hero >= 8:
				for l in log: print("TEST ", l)
				print("TEST TOUR DONE")
				quit(0)
			else:
				stage = 0; t0 = Time.get_ticks_msec()
	return false
