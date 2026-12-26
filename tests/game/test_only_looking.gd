extends "res://tests/game/test_boss_fights.gd"

# Whoever only looks changes nothing: the same seeded fights, played by the bot, run off, off, on, with everything that watches (Glass View,
# Play Log) switched on in the third round. Each tick's hero and boss place and health, the attack and the number of tears go into one checksum.
# The two rounds without must match first, or the test would prove nothing. LOOK_BOSS and LOOK_SEEDS choose the fights.

var sum := 0
var seen_ticks := 0
var shown := 0                # ticks on which the Glass View named the running attack
var glass: Node

func note() -> void:
	if hero == null or not is_instance_valid(hero) or not is_instance_valid(boss): return
	seen_ticks += 1
	if glass.DebugText().contains("smallest allowed"): shown += 1
	sum = hash([sum, hero.global_position, hero.DebugHealth(), boss.global_position, boss.CurrentHealth, boss.DebugRunner(), live("enemy_projectiles").size()])

func run() -> void:
	await ticks(30)
	glass = gm.get_node("Showcase").Glass
	gm.DebugSetDemoMode(true)
	physics_frame.connect(note)
	var b := int(OS.get_environment("LOOK_BOSS"))
	bot = "dodge"
	for s in int(OS.get_environment("LOOK_SEEDS")):
		var sums := []
		for look: bool in [false, false, true]:
			watching(look)
			shown = 0
			sum = 0
			seen_ticks = 0
			boss = null
			hero = null
			clock = 0.0
			await fight(b, b % 2, "kit", s, 0, b + 1)
			sums.append("%d:%d" % [seen_ticks, sum])
		ok("%s_%d_repeats" % [BOSSES[b][0], s], sums[0] == sums[1] and seen_ticks > 300, sums)
		ok("%s_%d_only_looking" % [BOSSES[b][0], s], sums[2] == sums[0] and shown > 100, "%s shown %d" % [sums, shown])
	watching(false)
	await ticks(2)
	ok("logs_were_written", DirAccess.get_files_at("user://playlog").size() == int(OS.get_environment("LOOK_SEEDS")), DirAccess.get_files_at("user://playlog"))
	finish()

func watching(on: bool) -> void:
	glass.DebugAlways = on
	root.get_node("SettingsManager").SetPlayLog(on, "T")
	if not on and glass.visible: glass.Toggle()
