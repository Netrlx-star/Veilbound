extends SceneTree

# Enemies: the Charger telegraphs ("!") then charges; the Turret never moves (not even
# when knocked back) and fires; killed enemies are removed.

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

var frame := 0
var player
var arena: Node2D
var charger
var turret
var charger_top_speed := 0.0
var turret_start := Vector2.ZERO
var turret_max_drift := 0.0
var max_proj := 0
var charger_alert_seen := false

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	var scene = load("res://scenes/Game.tscn").instantiate()
	root.add_child(scene)
	current_scene = scene

func _physics_process(_delta):
	frame += 1
	if frame >= 900:
		ok("timeout", false); finish(); return false
	if frame == 20:
		for n in get_nodes_in_group("player"):
			player = n
		arena = Node2D.new()
		current_scene.add_child(arena)
		charger = load("res://scenes/enemies/ChargerEnemy.tscn").instantiate()
		charger.global_position = player.global_position + Vector2(-330, 0)  # same row as the player
		arena.add_child(charger)
		turret = load("res://scenes/enemies/TurretEnemy.tscn").instantiate()
		turret.global_position = player.global_position + Vector2(0, -200)
		arena.add_child(turret)
		turret_start = turret.global_position
		ok("enemy_sprites", charger.get_node("Sprite2D").texture != null and turret.get_node("Sprite2D").texture != null)
	if frame > 20 and frame < 600:
		if is_instance_valid(charger):
			# It wanders at random before its first charge and may drift off the hero's row: put it back
			if not charger_alert_seen and frame % 60 == 0: charger.global_position.y = player.global_position.y
			charger_top_speed = max(charger_top_speed, charger.velocity.length())
			for c in charger.get_children():
				if c is Label and c.text == "!": charger_alert_seen = true
		if is_instance_valid(turret):
			turret_max_drift = max(turret_max_drift, turret.global_position.distance_to(turret_start))
		max_proj = max(max_proj, get_nodes_in_group("enemy_projectiles").size())
		if frame == 200 and is_instance_valid(turret):
			turret.ApplyKnockback(Vector2.RIGHT, 500.0)  # should not budge
		if frame % 30 == 0: player.Heal(10)
	if frame == 600:
		ok("charger_telegraphs", charger_alert_seen)
		ok("charger_charges", charger_top_speed > 300.0, str(snapped(charger_top_speed, 1)))
		ok("turret_never_moves", turret_max_drift < 0.5, str(snapped(turret_max_drift, 0.1)))
		ok("turret_fires", max_proj >= 1, str(max_proj))
		# Kill both cleanly
		charger.TakeDamage(999.0, false)
		turret.TakeDamage(999.0, false)
	if frame == 800:
		ok("killed_enemies_removed", not is_instance_valid(charger) and not is_instance_valid(turret))
		finish()
	return false
