// Tests the Worker running LOCALLY (wrangler dev --local, throwaway database). Never the live server.
const BASE = "http://127.0.0.1:8787";
if (!BASE.startsWith("http://127.0.0.1")) throw new Error("local only");
const results = [];
const ok = (label, cond, detail = "") => results.push(`${cond ? "PASS" : "FAIL"} ${label} ${detail}`);

async function call(method, path, body, token) {
  const res = await fetch(BASE + path, {
    method,
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  });
  let json = null;
  try { json = await res.json(); } catch {}
  return { status: res.status, json };
}

for (let i = 0; i < 60; i++) {
  try { const h = await call("GET", "/api/health"); if (h.status === 200) break; } catch {}
  await new Promise((r) => setTimeout(r, 1000));
}

const health = await call("GET", "/api/health");
ok("health", health.status === 200, JSON.stringify(health.json));

const user = "p5_local_" + Date.now().toString(36).slice(-5);
const pass = "Local-Test-Only-1";
const reg = await call("POST", "/api/auth/register", { username: user, password: pass, confirmPassword: pass });
ok("register_local_test_user", reg.status === 201 || reg.status === 200, `${reg.status}`);
const login = await call("POST", "/api/auth/login", { username: user, password: pass });
const token = login.json?.token;
ok("login", !!token, `${login.status}`);

// ── Daily ──
const daily = await call("GET", "/api/daily");
ok("daily_endpoint", daily.json?.ok && /^\d{4}-\d{2}-\d{2}$/.test(daily.json.date) && daily.json.seed && daily.json.heroClass, JSON.stringify(daily.json));
const { date, seed, heroClass } = daily.json;

// ── Progress sync ──
const s1 = await call("POST", "/api/progress/sync", {
  unlocks: ["item:candle_ward", "char:pyre_acolyte", "BAD UNLOCK", "item:"],
  achievements: { first_descent: "2026-12-19T10:00:00Z", "Bad-Id": "x" },
  counters: { kills: 120, max_floor: 3, "bad key": 5 },
  codex: ["relic:veil_tear", "syn:prism_storm", "weird:thing"],
  marks: ["wanderer:Normal", "wanderer:Impossible"],
}, token);
const p1 = s1.json?.progress;
ok("sync_accepts_valid", s1.status === 200 && p1?.unlocks.includes("item:candle_ward") && p1?.counters.kills === 120 && p1?.achievements.first_descent, JSON.stringify(p1));
ok("sync_filters_invalid", p1 && !p1.unlocks.includes("BAD UNLOCK") && !("Bad-Id" in p1.achievements) && !("bad key" in p1.counters)
   && !p1.codex.includes("weird:thing") && !p1.marks.includes("wanderer:Impossible"));
// A second device with a lower kill count and other unlocks: union + max
const s2 = await call("POST", "/api/progress/sync", { unlocks: ["mode:hard"], counters: { kills: 50, deaths: 4 }, codex: [], marks: [], achievements: {} }, token);
const p2 = s2.json?.progress;
ok("sync_merges_union_and_max", p2 && p2.unlocks.includes("item:candle_ward") && p2.unlocks.includes("mode:hard") && p2.counters.kills === 120 && p2.counters.deaths === 4, JSON.stringify(p2?.counters));
const noAuth = await call("POST", "/api/progress/sync", { unlocks: [] });
ok("sync_requires_login", noAuth.status === 401, `${noAuth.status}`);

// ── Runs ──
const run = (extra) => call("POST", "/api/runs", { floorReached: 2, roomsCleared: 8, enemiesKilled: 30, itemsCollected: 3, difficulty: "Normal",
  heroClass: "Wanderer", victory: false, durationSeconds: 400, ...extra }, token);
const std = await run({});
ok("standard_run_accepted", std.status === 201, `${std.status} ${JSON.stringify(std.json)}`);
const again = { playedAt: "2026-12-30T10:00:00.1234567Z", enemiesKilled: 31 };
const sent = await run(again), sentAgain = await run(again);
ok("a_run_sent_twice_counts_once", sent.status === 201 && sentAgain.status === 201 && sent.json.user.totalRuns === 2 && sentAgain.json.user.totalRuns === 2
   && sentAgain.json.user.totalKills === 61, `${sentAgain.status} ${JSON.stringify(sentAgain.json?.user)}`);
const later = await run({ ...again, playedAt: "2026-12-30T10:00:00.1234568Z" });
ok("an_equal_run_at_another_time_counts", later.json?.user.totalRuns === 3, `${later.json?.user.totalRuns}`);
// The same numbers as in tests/game/test_win_stays.gd: the game shows this score before the server answers
const long = { floorReached: 5, roomsCleared: 30, enemiesKilled: 150, itemsCollected: 12, difficulty: "Hard", durationSeconds: 2400 };
const won = await run({ ...long, victory: true }), lost = await run(long);
ok("a_won_run_scores_like_in_the_game", won.status === 201 && won.json.score === 20453 && lost.json?.score === 17753, `${won.status} ${won.json?.score} ${lost.json?.score}`);
const tooFast = await run({ floorReached: 5, durationSeconds: 20 });
ok("implausible_fast_floors_rejected", tooFast.status === 400, `${tooFast.status}`);
const tooManyKills = await run({ enemiesKilled: 5000, durationSeconds: 100 });
ok("implausible_kills_rejected", tooManyKills.status === 400, `${tooManyKills.status}`);
const unknownHero = await run({ heroClass: "Gravewright" });   // not a hero (all 8 real heroes are accepted)
ok("unknown_hero_rejected", unknownHero.status === 400, `${unknownHero.status}`);
const d1 = await run({ mode: "daily", dailyDate: date, seed, heroClass, enemiesKilled: 40 });
ok("daily_run_accepted", d1.status === 201, `${d1.status} ${JSON.stringify(d1.json)}`);
const d2 = await run({ mode: "daily", dailyDate: date, seed, heroClass, enemiesKilled: 10 }); // a worse attempt
ok("second_daily_attempt_accepted", d2.status === 201, `${d2.status}`);
const badSeed = await run({ mode: "daily", dailyDate: date, seed: "123", heroClass });
ok("daily_wrong_seed_rejected", badSeed.status === 400, `${badSeed.status}`);
const otherHeroes = ["Wanderer", "Bladesmith", "PyreAcolyte", "VowKeeper", "Mummer"].filter((h) => h !== heroClass);
const badHero = await run({ mode: "daily", dailyDate: date, seed, heroClass: otherHeroes[0] });
ok("daily_wrong_hero_rejected", badHero.status === 400, `${badHero.status}`);
const oldDay = await run({ mode: "daily", dailyDate: "2026-01-01", seed, heroClass });
ok("daily_closed_day_rejected", oldDay.status === 400, `${oldDay.status}`);
const hardDaily = await run({ mode: "daily", dailyDate: date, seed, heroClass, difficulty: "Hard" });
ok("daily_must_be_normal", hardDaily.status === 400, `${hardDaily.status}`);

// ── Boards ──
const lbStd = await call("GET", "/api/leaderboard?limit=50");
const lbDaily = await call("GET", `/api/leaderboard?mode=daily&dailyDate=${date}&limit=50`);
const mine = (lb) => (lb.json?.entries || []).filter((e) => e.username === user);
ok("standard_board_has_no_daily_runs", mine(lbStd).length === 5, `mine=${mine(lbStd).length}`);
ok("daily_board_best_per_player", mine(lbDaily).length === 1 && mine(lbDaily)[0].enemiesKilled === 40, JSON.stringify(mine(lbDaily).map((e) => e.enemiesKilled)));

for (const r of results) console.log("TEST " + r);
const fails = results.filter((r) => r.startsWith("FAIL")).length;
console.log(`TEST SUMMARY ${results.length - fails}/${results.length} passed`);
process.exitCode = fails === 0 ? 0 : 1;
console.log(`DAILY ${date} ${seed} ${heroClass}`);
