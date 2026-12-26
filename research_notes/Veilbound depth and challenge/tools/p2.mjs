import fs from 'fs'
let s=fs.readFileSync('whole.gd','utf8').replace(/\r/g,'')
function sub(a,b){if(s.split(a).length!=2)throw a;s=s.split(a).join(b)}
sub('var bossing := false\n',`var bossing := false
var cause := {}
var rows := []
var low_life := 99
var flo := [0,0,0]
`)
sub('		add("gross", -d)\n		add("boss"',`		add("gross", -d)
		cause[hero.DebugHurtBy] = cause.get(hero.DebugHurtBy, 0) - d
		if not bossing: flo[fl - 1] -= d
		add("boss"`)
sub('		life = mini(top, life + d)\n','		life = mini(top, life + d)\n		low_life = mini(low_life, life)\n')
sub('	if around > 0.0:\n',`	if env("W_DODGE", "0") == "1":
		var push := Vector2.ZERO
		var me: Vector2 = hero.global_position
		for p in live("enemy_projectiles"):
			if not p.visible or p.IsDeflected: continue
			var rel: Vector2 = me - p.global_position
			var dir: Vector2 = p.Direction
			var along := rel.dot(dir)
			if along < 0.0 or along > p.Speed * 0.45: continue
			var off := rel - dir * along
			if off.length() < 30.0: push += off.normalized() if off.length() > 1.0 else dir.rotated(PI / 2.0)
		for e in foes():
			if not "harger" in e.scene_file_path: continue
			var rel2: Vector2 = me - e.global_position
			var fast: bool = e.velocity.length() > 250.0
			if not (e.DebugWindingUp or fast) or rel2.length() > 420.0: continue
			var ax := Vector2(signf(rel2.x), 0) if absf(rel2.x) > absf(rel2.y) else Vector2(0, signf(rel2.y))
			var off2 := rel2 - ax * rel2.dot(ax)
			if off2.length() < 46.0: push += (off2.normalized() if off2.length() > 1.0 else ax.rotated(PI / 2.0)) * 2.0
		if push.length() > 0.2: v = push.normalized(); around = 0.0
	if around > 0.0:
`)
sub('		runs += 1\n','		runs += 1\n		var g0 = stats.get("gross", 0); var ral0 = stats.get("rally", 0); low_life = 99\n')
sub('		if deaths.is_empty(): clean += 1\n','		rows.append("%d:%d:%d:%d:%d" % [sd, stats.get("gross", 0) - g0, stats.get("rally", 0) - ral0, low_life, deaths.size()])\n		if deaths.is_empty(): clean += 1\n')
sub('	quit()','	print("CAUSE|%s|floors=%.1f/%.1f/%.1f" % [cause, flo[0] / r, flo[1] / r, flo[2] / r])\n	print("ROWS|" + ",".join(rows))\n	quit()')
fs.writeFileSync('whole.gd',s)
