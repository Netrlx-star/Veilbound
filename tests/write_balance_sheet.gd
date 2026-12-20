extends SceneTree

# Regenerates docs/balance.md from the game's own data (heroes, items, synergies, achievements,
# meta). Run by tests/run_tests.ps1 before the suites, inside the isolated test profile.

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	print("BALANCE wrote ", root.get_node("GameManager").DebugWriteBalanceSheet())
	quit(0)
