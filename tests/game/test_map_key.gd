extends SceneTree

# One key, one job: Tab opens the stats drawer, the map key opens and closes the map, both can be
# rebound, and the texts on screen name the key that really works.

var gm
var sm
var frame := 0
var step := 0
var results: Array[String] = []
var hud: Node
var presses: Array[Array] = []      # [frame, key]: presses closer together than the steps
var draws := 0

func ok(label: String, cond: bool, detail := "") -> void:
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

func press(key: Key) -> void:
	for down in [true, false]:
		var ev := InputEventKey.new()
		ev.keycode = key; ev.physical_keycode = key; ev.pressed = down
		Input.parse_input_event(ev)
	Input.flush_buffered_events()

func drawer_open() -> bool:
	return hud.find_child("DrawerTabButton", true, false).text == "◀"

func all_text(node: Node) -> String:
	var out := ""
	for n in node.find_children("*", "", true, false):
		if n is Label or n is Button: out += n.text + "\n"
	return out

## Opens, closes and presses twice more while the fade-out runs.
func mash(key: Key) -> void:
	press(key)
	for after in [5, 12, 18]: presses.append([frame + after, key])

func settings() -> Node:
	return hud.get_node("SettingsMenu")

func map_row_button() -> Button:
	for l in settings().find_children("*", "Label", true, false):
		if l.text == "Toggle Map": return l.get_parent().get_child(1)
	return null

func pause_menu() -> Node:
	return hud.find_child("PauseMenu", true, false)

## The text on the open map's own button.
func map_button() -> String:
	for n in hud.find_children("*", "Button", true, false):
		if n.text.contains("RETURN TO DESCENT"): return n.text
	return ""

func _physics_process(_delta: float) -> bool:
	frame += 1
	if frame == 10: gm.StartNewRun()
	for p in presses:
		if p[0] == frame: press(p[1])
	if frame < 120 or (frame - 120) % 30 != 0: return false      # half a second between steps
	step += 1
	match step:
		1:
			for c in current_scene.get_children():
				if "IsTacticalMapOpen" in c: hud = c
			if hud == null: ok("hud_found", false); finish(); return false
			hud.find_child("BombGuideLabel", true, false).draw.connect(func() -> void: draws += 1)
			press(KEY_TAB)
		2:
			ok("tab_opens_the_stats", drawer_open())
			ok("tab_leaves_the_map_closed", not hud.IsTacticalMapOpen)
			var guide := all_text(hud.find_child("StatsDrawer", true, false))
			ok("guide_names_the_map_key", guide.contains("Map: M") and not guide.contains("[TAB]"), guide.get_slice("Bomb", 1).left(40).strip_edges())
			ok("corrected_guide_is_painted", draws >= 2, "%d draws" % draws)     # once with HUD's text, once corrected
			press(KEY_TAB)
		3:
			ok("tab_closes_the_stats", not drawer_open())
			press(KEY_M)
		4:
			ok("map_key_opens_the_map", hud.IsTacticalMapOpen and paused)
			ok("map_names_its_key", map_button().contains("[M]"), map_button())
			press(KEY_M)
		5:
			ok("map_key_closes_the_map", not hud.IsTacticalMapOpen and not paused)
			if hud.IsTacticalMapOpen: hud.CloseTacticalMap()
			press(KEY_M)
		6:
			press(KEY_ESCAPE)
		7:
			ok("escape_closes_the_map_only", not hud.IsTacticalMapOpen and not paused)
			if hud.IsTacticalMapOpen: hud.CloseTacticalMap()
			if InputMap.has_action("toggle_map"): sm.ApplyKeybind("toggle_map", KEY_N, true)
			press(KEY_M)
		8:
			ok("old_key_is_free_after_rebinding", not hud.IsTacticalMapOpen)
			if hud.IsTacticalMapOpen: hud.CloseTacticalMap()
			press(KEY_N)
		9:
			ok("rebound_key_opens_the_map", hud.IsTacticalMapOpen)
			ok("map_names_the_new_key", map_button().contains("[N]"), map_button())
			hud.CloseTacticalMap()
			sm.LoadSettings()
			ok("rebound_key_is_saved", InputMap.has_action("toggle_map") and sm.GetActionKeyName("toggle_map") == "N")
			press(KEY_TAB)
		10:
			var guide := all_text(hud.find_child("StatsDrawer", true, false))
			ok("guide_names_the_new_key", guide.contains("Map: N"), guide.get_slice("Bomb", 1).left(40).strip_edges())
			press(KEY_ESCAPE)
		11:
			ok("escape_opens_the_pause_menu", paused and pause_menu().visible)
			press(KEY_ESCAPE)
		12:
			ok("escape_closes_the_pause_menu", not paused and not pause_menu().visible)
			mash(KEY_N)
		13:
			ok("mashing_the_map_key_never_leaves_the_game_paused", paused == hud.IsTacticalMapOpen, "paused=%s map=%s" % [paused, hud.IsTacticalMapOpen])
			if hud.IsTacticalMapOpen: hud.CloseTacticalMap()
			paused = false
		14:
			mash(KEY_ESCAPE)
		15:
			ok("mashing_escape_never_leaves_the_game_paused", paused == pause_menu().visible, "paused=%s menu=%s" % [paused, pause_menu().visible])
			if pause_menu().visible: pause_menu().Close()
			paused = false
		16:
			settings().Open()        # as from the drawer's "Change Keys...": the game goes on behind it
			map_row_button().pressed.emit()
			press(KEY_N)
		17:
			ok("binding_a_key_does_not_use_it", not hud.IsTacticalMapOpen and not paused and map_row_button().text == "N", map_row_button().text)
			if hud.IsTacticalMapOpen: hud.CloseTacticalMap()
			map_row_button().pressed.emit()
			settings().find_child("BackButton", true, false).pressed.emit()
			press(KEY_K)
		18:
			ok("leaving_the_settings_keeps_the_key", sm.GetActionKeyName("toggle_map") == "N", sm.GetActionKeyName("toggle_map"))
			# A player from before this key existed, with the stats on M: the map was on Tab for them
			var cfg := ConfigFile.new()
			cfg.load("user://settings.cfg")
			cfg.erase_section_key("Keybindings", "toggle_map")
			cfg.set_value("Keybindings", "toggle_stats", KEY_M)
			cfg.save("user://settings.cfg")
			InputMap.load_from_project_settings()
			sm = load("res://scripts/systems/SettingsManager.cs").new()      # as at the next start
			root.add_child(sm)
			ok("old_settings_keep_a_working_map_key", sm.GetActionKeyName("toggle_stats") == "M" and sm.GetActionKeyName("toggle_map") == "Tab", sm.GetActionKeyName("toggle_map"))
			finish()
	return false
