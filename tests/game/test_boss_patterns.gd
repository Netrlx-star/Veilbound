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
			"parry cue", "bullets reach 60 px", "overlap into a band"]:
		ok("audit_catches: " + rule, bad.contains(rule), "")

	var report = lab.PatternReport()
	ok("pattern_report", report.split("\n").size() >= 2, report.replace("\n", " | "))
	ok("clearance_math", absf(lab.Clearance(96.0, 72.0) - 98.85) < 0.1, str(lab.Clearance(96.0, 72.0)))
	ok("ring_gap_removes_tears", lab.BurstSize(20, 3, 0) == 17 and lab.BurstSize(24, 3, 5) == 21, "%d %d" % [lab.BurstSize(20, 3, 0), lab.BurstSize(24, 3, 5)])

	var times = lab.FirstDamageTimes().split(",")
	var too_soon = []
	for t in times:
		var parts = t.split(":")
		var floor_s = 0.40 if parts[0].begins_with("sweep") else 0.35
		if float(parts[1]) < floor_s - 0.001: too_soon.append(t)
	ok("first_damage_after_warning_floor", too_soon.is_empty() and times.size() >= 6, ",".join(times))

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
