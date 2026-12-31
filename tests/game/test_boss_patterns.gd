extends SceneTree

# Boss data and pattern rules, checked without a fight (scripts/bosses/spine/BossLab.cs):
# - The fairness audit passes for every spine boss at every attack tier (warning floors, aim locks,
#   parry cues, damage only after a warning, time to impact, signature openings, ring gaps a hero
#   fits through, gap drift a hero can follow on foot), and it really catches a bad attack.
# - Ring and gap arithmetic.
# - Determinism: the attack order for a run seed is pinned (golden sequence), the deck's shuffles
#   don't change with where the player stands, and a saved stream state replays exactly.

# First 16 Sovereign phase-1 picks for run seed 12345 on floor 3 with the hero always in reach.
# If this changes, a boss's random streams changed: Daily Rite fights would no longer match.
const GOLDEN := "sweep,rings,charge,sweep,rings,sweep,charge,sweep,rings,sweep,charge,sweep,charge,sweep,rings,sweep"
const WEAVER_GOLDEN := "silk_snare,spindle_spiral,veil_step,spindle_spiral,veil_step,silk_snare,veil_step,spindle_spiral,veil_step,silk_snare,spindle_spiral,silk_snare"
const GOLIATH_GOLDEN := "ember_retch,crater_leap,ember_retch,knuckle_sweep,crater_leap,knuckle_sweep,ember_retch,crater_leap,knuckle_sweep,ember_retch,crater_leap,knuckle_sweep"

var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	var lab = load("res://scripts/bosses/spine/BossLab.cs").new()

	ok("spine_bosses_listed", lab.BossCount() >= 1, str(lab.BossCount()))
	var audit = lab.AuditAll()
	ok("audit_clean_all_tiers", audit == "", audit)

	var bad = lab.AuditBadExample()
	for rule in ["under the 0.35 s floor", "aim locks", "first damage", "deals damage before any warning",
			"following the drifting gap", "signature move leaves", "unknown attack", "ring gap leaves",
			"parry cue", "bullets reach 60 px", "overlap into a band", "spiral arms are a wall", "spiral arms pass", "warning has no sound"]:
		ok("audit_catches: " + rule, bad.contains(rule), "")

	# Fights can be learnt by ear: moves of one family share a sound across bosses
	var cues = {}
	for line in lab.CueReport().split("\n"): cues[line.split(":")[0]] = line.split(":")[1].split("+")
	ok("one_sound_per_family", cues["knuckle_sweep"][0] == "WarnBlade" and cues["sweep"][0] == "WarnBlade" and cues["sweep2"] == PackedStringArray(["WarnBlade", "WarnBlade"])
		and cues["ember_retch"][0] == cues["veil_step"][1] and cues["cinder_rain"][0] == cues["judgement_lances"][0] and cues["charge"][0] == cues["triple_verdict"][2], str(cues))

	var report = lab.PatternReport()
	ok("pattern_report", report.split("\n").size() >= 2, report.replace("\n", " | "))
	ok("clearance_math", absf(lab.Clearance(96.0, 72.0) - 98.85) < 0.1, str(lab.Clearance(96.0, 72.0)))
	ok("ring_gap_removes_tears", lab.BurstSize(20, 3, 0) == 17 and lab.BurstSize(24, 3, 5) == 21, "%d %d" % [lab.BurstSize(20, 3, 0), lab.BurstSize(24, 3, 5)])

	var times = lab.FirstDamageTimes().split(",")
	var too_soon = []
	for t in times:
		var parts = t.split(":")
		var floor_s = 0.40 if parts[0].contains("sweep") else 0.35
		if float(parts[1]) < 0.0: continue   # never hurts by itself (webs, egg sacs)
		if float(parts[1]) < floor_s - 0.001: too_soon.append(t)
	ok("first_damage_after_warning_floor", too_soon.is_empty() and times.size() >= 12, ",".join(times))

	# The Goliath (floor 1): its data, pinned
	ok("goliath_in_catalog", lab.BossCount() >= 2, str(lab.BossCount()))
	var g_close = lab.DeckSequence("BossEnemy", "12345", 1, 0, 12, "close").split("|")[0]
	var g_far = lab.DeckSequence("BossEnemy", "12345", 1, 0, 12, "far").split("|")[0]
	print("GOLIATH_GOLDEN_CANDIDATE ", g_close, " / ", g_far)
	ok("goliath_golden_sequence", g_close == GOLIATH_GOLDEN, g_close)
	ok("goliath_far_never_sweeps", not g_far.contains("knuckle_sweep") and g_far.split(",").size() == 12, g_far)
	var g2 = lab.DeckSequence("BossEnemy", "12345", 1, 1, 14, "close").split("|")[0]
	ok("goliath_phase2_deck", g2.contains("twin_leap") and g2.contains("cinder_rain") and g2.contains("ember_retch2") and not g2.contains("crater_leap"), g2)
	var cinder = lab.GoliathCinderReport().split(",")
	ok("cinder_spots_six_spaced", int(cinder[0]) == 6 and float(cinder[1]) >= 40.0 - 0.01, ",".join(cinder))
	ok("cinder_spots_near_hero", float(cinder[2]) <= 260.0 and int(cinder[3]) == 500, ",".join(cinder))
	ok("retch_plus_outer_tears_fragile", lab.FanKinds(7, 1) == "FNNNNNF" and lab.FanKinds(5, 0) == "NNNNN", lab.FanKinds(7, 1))

	# The Shadow Weaver (floor 2): her data, pinned, and the layouts she draws on the floor
	var harmless = []
	for t in times:
		if float(t.split(":")[1]) < 0.0: harmless.append(t.split(":")[0])
	ok("weaver_only_silk_and_eggs_never_hurt", ",".join(harmless) == "silk_snare,egg_clutch,silk_snare2,silk_snare,egg_clutch,silk_snare2", ",".join(harmless))
	var w1 = lab.DeckSequence("ShadowWeaverBoss", "12345", 2, 0, 12, "close").split("|")[0]
	print("WEAVER_GOLDEN_CANDIDATE ", w1)
	ok("weaver_golden_sequence", w1 == WEAVER_GOLDEN, w1)
	var w2 = lab.DeckSequence("ShadowWeaverBoss", "12345", 2, 1, 16, "close").split("|")[0]
	var w3 = lab.DeckSequence("ShadowWeaverBoss", "12345", 2, 2, 14, "close").split("|")[0]
	ok("weaver_phase2_deck", w2.contains("egg_clutch") and w2.contains("loom_lattice") and w2.contains("veil_step2") and not w2.contains("widows_crown"), w2)
	ok("weaver_phase3_deck", w3.contains("widows_crown") and w3.contains("loom_lattice2") and w3.contains("spindle_spiral2") and w3.contains("silk_snare2"), w3)
	for per_set in [2, 3]:
		var lat = lab.WeaverLatticeReport(per_set).split(",")
		ok("lattice_%d_lanes_96_wide" % (per_set * 2), int(lat[0]) == per_set * 2 and float(lat[1]) >= 96.0, ",".join(lat))
		ok("lattice_%d_shelter_a_few_steps_away" % (per_set * 2), float(lat[2]) <= 60.0 and int(lat[3]) == 2000 and int(lat[4]) == 0, ",".join(lat))
	var eggs = lab.WeaverEggReport().split(",")
	ok("egg_sacs_away_from_hero_and_each_other", int(eggs[0]) == 3 and float(eggs[1]) >= 120.0 and float(eggs[2]) >= 90.0 and float(eggs[3]) <= 225.0 and int(eggs[4]) == 0, ",".join(eggs))
	var veil = lab.WeaverVeilReport().split(",")
	ok("veil_step_never_beside_hero", float(veil[0]) >= 190.0 and int(veil[1]) == 0 and float(veil[2]) >= 190.0, ",".join(veil))
	var crown = lab.WeaverCrownReport().split(",")
	ok("crown_spiral_has_room", float(crown[0]) <= 180.0 and float(crown[1]) >= 80.0, ",".join(crown))

	# The Veil Sovereign (floor 3): decks of the later phases, fragile rings and Verdict Wall's lanes
	var s2 = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 1, 12, "close").split("|")[0]
	var s3 = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 2, 14, "close").split("|")[0]
	var s4 = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 3, 3, "far").split("|")[0]
	ok("sovereign_phase2_deck", s2.contains("judgement_lances") and s2.contains("sweep2") and s2.contains("rings3") and s2.contains("charge") and not s2.contains("verdict"), s2)
	ok("sovereign_phase3_deck", s3.contains("verdict_wall") and s3.contains("triple_verdict") and s3.contains("judgement_lances"), s3)
	ok("sovereign_last_stand_repeats_one_move", s4 == "last_rite,last_rite,last_rite", s4)
	for tier in [0, 2]:
		var kinds = lab.RingKinds("VeilSovereignBoss", "rings3", tier)
		ok("rings_plus_four_fragile_t%d" % tier, kinds.count("F") == 4 and kinds.length() == (21 if tier == 2 else 17), kinds)
	var wall = lab.SovereignLaneReport().split(",")
	ok("verdict_lane_96_wide", float(wall[0]) >= 96.0 and int(wall[5]) == 0, ",".join(wall))
	ok("verdict_lane_a_few_steps_away", float(wall[1]) <= 110.0, ",".join(wall))   # the lanes show 1.6 s ahead
	ok("verdict_lane_moves_at_most_one_width", float(wall[2]) >= 40.0 and float(wall[3]) <= 110.1, ",".join(wall))
	ok("verdict_no_way_round_the_lane", float(wall[4]) < 28.0, ",".join(wall))

	var close = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 16, "close").split("|")
	print("GOLDEN_CANDIDATE ", close[0])
	ok("golden_sequence", close[0] == GOLDEN, close[0])
	ok("same_seed_same_sequence", lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 16, "close") == lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 16, "close"))
	ok("other_seed_other_sequence", lab.DeckSequence("VeilSovereignBoss", "999", 3, 0, 16, "close").split("|")[0] != close[0])

	# Where the hero stands changes which cards can be played, never the shuffles themselves
	# ("far" keeps its sweeps in the bag, so it only ever shuffles once; compare close vs alternate)
	var log_close = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 40, "close").split("|")[1].split(";")
	var log_alt = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 40, "alternate").split("|")[1].split(";")
	var log_far = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 40, "far").split("|")[1].split(";")
	var common = min(log_close.size(), log_alt.size())
	var same = common >= 2 and log_far[0] == log_close[0]
	for i in common:
		if log_close[i] != log_alt[i]: same = false
	ok("shuffles_independent_of_position", same, "%d shared shuffles" % common)
	var far = lab.DeckSequence("VeilSovereignBoss", "12345", 3, 0, 16, "far").split("|")[0]
	ok("far_never_sweeps", not far.contains("sweep"), far)
	var repeats = 0
	var fp = far.split(",")
	for i in range(1, fp.size()):
		if fp[i] == fp[i - 1]: repeats += 1
	ok("far_fallback_varies", repeats == 0, far)

	ok("stream_state_restores", lab.StreamRestore("12345") == "ok", lab.StreamRestore("12345"))

	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
