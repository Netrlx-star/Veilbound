/**
 * Veilbound Cloud REST API (Cloudflare Worker + Cloudflare D1 SQLite)
 *
 * Provides stateless HTTPS JSON endpoints for account registration, PBKDF2 authentication,
 * profile updates, server-validated run scoring, and filtered leaderboard queries.
 */

import { HEROES } from "./heroes.js";
import { dailySeed, dailyHero, utcDate, isAcceptedDailyDate, isValidDate } from "./daily.js";

const VALID_CLASSES = new Set(HEROES);
const VALID_DIFFICULTIES = new Set(["Normal", "Hard", "Nightmare"]);
const PBKDF2_ITERATIONS = 10000;
const SESSION_TTL_DAYS = 30;

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, PUT, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type, Authorization",
};

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const url = new URL(request.url);
    const path = url.pathname.replace(/\/+$/, "") || "/";

    try {
      if (request.method === "GET" && path === "/api/health") {
        await env.DB.prepare("SELECT 1").first();
        return json({ ok: true, service: "veilbound-api", db: "connected" }, 200);
      }

      if (request.method === "POST" && path === "/api/auth/register") {
        return await handleRegister(request, env);
      }

      if (request.method === "POST" && path === "/api/auth/login") {
        return await handleLogin(request, env);
      }

      if (request.method === "POST" && path === "/api/auth/logout") {
        return await handleLogout(request, env);
      }

      if (request.method === "PUT" && path === "/api/profile/username") {
        return await handleUpdateUsername(request, env);
      }

      if (request.method === "PUT" && path === "/api/profile/password") {
        return await handleChangePassword(request, env);
      }

      if (request.method === "POST" && path === "/api/runs") {
        return await handleRecordRun(request, env);
      }

      if (request.method === "GET" && path === "/api/leaderboard") {
        return await handleLeaderboard(url, env);
      }
      if (request.method === "POST" && path === "/api/progress/sync") {
        return await handleProgressSync(request, env);
      }
      if (request.method === "GET" && path === "/api/daily") {
        const date = utcDate();
        return json({ ok: true, date, seed: dailySeed(date), heroClass: dailyHero(date) });
      }

      return json({ ok: false, error: "Endpoint not found." }, 404);
    } catch (err) {
      return json({ ok: false, error: `Server error: ${err?.message || "unknown"}` }, 500);
    }
  },
};

// ══════════════════════════════════════════════
//  AUTH & PROFILE HANDLERS
// ══════════════════════════════════════════════

async function handleRegister(request, env) {
  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const username = String(body.username || "").trim();
  const password = String(body.password || "");
  const confirmPassword = String(body.confirmPassword ?? password);

  const nameError = validateUsername(username);
  if (nameError) return json({ ok: false, error: nameError }, 400);

  if (password.length < 4) {
    return json({ ok: false, error: "Password must be at least 4 characters long." }, 400);
  }
  if (password !== confirmPassword) {
    return json({ ok: false, error: "Passwords do not match." }, 400);
  }

  const existing = await env.DB.prepare("SELECT Id FROM Users WHERE Username = ?1 LIMIT 1")
    .bind(username)
    .first();
  if (existing) {
    return json({ ok: false, error: `Username '${username}' is already taken.` }, 409);
  }

  const { hashBase64, saltBase64 } = await createPasswordHash(password);
  const now = new Date().toISOString();

  const insertRes = await env.DB.prepare(
    `INSERT INTO Users (Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt)
     VALUES (?1, ?2, ?3, 0, 1, 0, 0, ?4, ?4)`
  )
    .bind(username, hashBase64, saltBase64, now)
    .run();

  const userId = insertRes.meta?.last_row_id;
  if (!userId) {
    return json({ ok: false, error: "Failed to create account." }, 500);
  }

  const token = await createSession(env.DB, userId, now);
  const user = {
    id: Number(userId),
    username,
    bestScore: 0,
    bestFloor: 1,
    totalRuns: 0,
    totalKills: 0,
    createdAt: now,
    lastLoginAt: now,
  };

  return json({ ok: true, message: `Welcome to the Veil, ${username}.`, token, user }, 201);
}

async function handleLogin(request, env) {
  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const username = String(body.username || "").trim();
  const password = String(body.password || "");

  if (!username || !password) {
    return json({ ok: false, error: "Please enter both username and password." }, 400);
  }

  const row = await env.DB.prepare(
    `SELECT Id, Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt
     FROM Users WHERE Username = ?1 LIMIT 1`
  )
    .bind(username)
    .first();

  if (!row) {
    return json({ ok: false, error: "Invalid username or password." }, 401);
  }

  const valid = await verifyPassword(password, row.PasswordHash, row.Salt);
  if (!valid) {
    return json({ ok: false, error: "Invalid username or password." }, 401);
  }

  const now = new Date().toISOString();
  await env.DB.prepare("UPDATE Users SET LastLoginAt = ?1 WHERE Id = ?2")
    .bind(now, row.Id)
    .run();

  const token = await createSession(env.DB, row.Id, now);
  const user = formatUser(row, now);

  return json({ ok: true, message: `Signed in as ${row.Username}.`, token, user }, 200);
}

async function handleLogout(request, env) {
  const token = extractBearerToken(request);
  if (token) {
    await env.DB.prepare("DELETE FROM Sessions WHERE Token = ?1").bind(token).run();
  }
  return json({ ok: true }, 200);
}

async function handleUpdateUsername(request, env) {
  const authUser = await authenticateRequest(request, env.DB);
  if (!authUser) return json({ ok: false, error: "Session expired. Please sign in again." }, 401);

  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const newUsername = String(body.newUsername || "").trim();
  const nameError = validateUsername(newUsername);
  if (nameError) return json({ ok: false, error: nameError }, 400);

  if (newUsername === authUser.Username) {
    return json({ ok: false, error: "New username matches your current username." }, 400);
  }

  const conflict = await env.DB.prepare("SELECT Id FROM Users WHERE Username = ?1 AND Id != ?2 LIMIT 1")
    .bind(newUsername, authUser.Id)
    .first();
  if (conflict) {
    return json({ ok: false, error: `Username '${newUsername}' is already taken.` }, 409);
  }

  await env.DB.prepare("UPDATE Users SET Username = ?1 WHERE Id = ?2")
    .bind(newUsername, authUser.Id)
    .run();

  const updated = formatUser({ ...authUser, Username: newUsername }, authUser.LastLoginAt);
  return json({ ok: true, message: `Username updated to ${newUsername}.`, user: updated }, 200);
}

async function handleChangePassword(request, env) {
  const authUser = await authenticateRequest(request, env.DB);
  if (!authUser) return json({ ok: false, error: "Session expired. Please sign in again." }, 401);

  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const currentPassword = String(body.currentPassword || "");
  const newPassword = String(body.newPassword || "");
  const confirmNewPassword = String(body.confirmNewPassword ?? newPassword);

  if (!currentPassword) return json({ ok: false, error: "Enter your current password." }, 400);
  if (newPassword.length < 4) return json({ ok: false, error: "New password must be at least 4 characters long." }, 400);
  if (newPassword !== confirmNewPassword) return json({ ok: false, error: "New passwords do not match." }, 400);

  const valid = await verifyPassword(currentPassword, authUser.PasswordHash, authUser.Salt);
  if (!valid) return json({ ok: false, error: "Current password is incorrect." }, 401);

  const token = extractBearerToken(request);
  const { hashBase64, saltBase64 } = await createPasswordHash(newPassword);
  await env.DB.batch([
    env.DB.prepare("UPDATE Users SET PasswordHash = ?1, Salt = ?2 WHERE Id = ?3")
      .bind(hashBase64, saltBase64, authUser.Id),
    env.DB.prepare("DELETE FROM Sessions WHERE UserId = ?1 AND Token != ?2")
      .bind(authUser.Id, token),
  ]);

  return json({ ok: true, message: "Password updated successfully." }, 200);
}

// ══════════════════════════════════════════════
//  RUN SCORING & LEADERBOARD HANDLERS
// ══════════════════════════════════════════════

async function handleRecordRun(request, env) {
  const authUser = await authenticateRequest(request, env.DB);
  if (!authUser) return json({ ok: false, error: "Session expired. Please sign in again." }, 401);

  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const floor = Math.max(1, Math.min(999, Math.trunc(Number(body.floorReached || 1))));
  const rooms = Math.max(0, Math.min(9999, Math.trunc(Number(body.roomsCleared || 0))));
  const kills = Math.max(0, Math.min(99999, Math.trunc(Number(body.enemiesKilled || 0))));
  const items = Math.max(0, Math.min(999, Math.trunc(Number(body.itemsCollected || 0))));
  const victory = Boolean(body.victory);
  const duration = Math.max(0, Number(body.durationSeconds || 0));

  // Unknown heroes are rejected instead of being saved as another hero (that corrupted the boards)
  if (!VALID_CLASSES.has(body.heroClass)) return json({ ok: false, error: "Unknown hero class." }, 400);
  const heroClass = body.heroClass;
  const difficulty = VALID_DIFFICULTIES.has(body.difficulty) ? body.difficulty : "Normal";

  // Mode: "standard" (the main boards) or "daily" (the Daily Rite: today's seed and hero, Normal)
  const mode = body.mode === "daily" ? "daily" : "standard";
  let seed = null, dailyDate = null;
  if (mode === "daily") {
    dailyDate = String(body.dailyDate || "");
    if (!isAcceptedDailyDate(dailyDate)) return json({ ok: false, error: "That Daily Rite has closed." }, 400);
    seed = dailySeed(dailyDate);
    if (String(body.seed || "") !== seed) return json({ ok: false, error: "Daily Rite seed does not match." }, 400);
    if (heroClass !== dailyHero(dailyDate)) return json({ ok: false, error: "Daily Rite hero does not match." }, 400);
    if (difficulty !== "Normal") return json({ ok: false, error: "The Daily Rite is played on Normal." }, 400);
  }

  // Plausibility (light anti-cheat): floors take time, kills are limited by time
  const implausible = (floor > 1 && duration < (floor - 1) * 12) || kills > Math.max(20, duration * 4);
  if (implausible) return json({ ok: false, error: "Run failed plausibility checks." }, 400);

  const score = calculateRunScore(floor, rooms, kills, items, difficulty, victory);
  const isNewPersonalBest = mode === "standard" && score > Number(authUser.BestScore || 0);
  const playedAt = typeof body.playedAt === "string" && body.playedAt.length > 10
    ? body.playedAt
    : new Date().toISOString();

  // A game that got no answer in time sends the run again. The same player can't end two runs at the same
  // moment, so a run with a known PlayedAt is counted once. Users goes first: both look for the stored run.
  await env.DB.batch([
    env.DB.prepare(
      `UPDATE Users
       SET TotalRuns = TotalRuns + 1,
           TotalKills = TotalKills + ?1,
           BestScore = CASE WHEN ?2 > BestScore THEN ?2 ELSE BestScore END,
           BestFloor = CASE WHEN ?3 > BestFloor THEN ?3 ELSE BestFloor END
       WHERE Id = ?4 AND NOT EXISTS (SELECT 1 FROM RunScores WHERE UserId = ?4 AND PlayedAt = ?5)`
    ).bind(kills, mode === "standard" ? score : 0, floor, authUser.Id, playedAt),
    env.DB.prepare(
      `INSERT INTO RunScores
        (UserId, Score, FloorReached, RoomsCleared, EnemiesKilled, ItemsCollected, HeroClass, Difficulty, Victory, DurationSeconds, PlayedAt, Mode, Seed, DailyDate)
       SELECT ?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9, ?10, ?11, ?12, ?13, ?14
       WHERE NOT EXISTS (SELECT 1 FROM RunScores WHERE UserId = ?1 AND PlayedAt = ?11)`
    ).bind(authUser.Id, score, floor, rooms, kills, items, heroClass, difficulty, victory ? 1 : 0, duration, playedAt, mode, seed, dailyDate),
  ]);

  // Rank within the run's own board (standard runs, or that day's Daily Rite)
  const rankRow = mode === "daily"
    ? await env.DB.prepare("SELECT COUNT(1) + 1 AS Rank FROM RunScores WHERE Mode = 'daily' AND DailyDate = ?1 AND Score > ?2").bind(dailyDate, score).first()
    : await env.DB.prepare("SELECT COUNT(1) + 1 AS Rank FROM RunScores WHERE COALESCE(Mode, 'standard') = 'standard' AND Score > ?1").bind(score).first();

  const freshUser = await env.DB.prepare(
    `SELECT Id, Username, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt
     FROM Users WHERE Id = ?1 LIMIT 1`
  )
    .bind(authUser.Id)
    .first();

  return json(
    {
      ok: true,
      score,
      isNewPersonalBest,
      globalRank: Number(rankRow?.Rank || 1),
      user: formatUser(freshUser, freshUser?.LastLoginAt),
    },
    201
  );
}

async function handleLeaderboard(url, env) {
  const search = (url.searchParams.get("search") || "").trim();
  const difficulty = url.searchParams.get("difficulty") || "All";
  const heroClass = url.searchParams.get("heroClass") || "All";
  const sort = url.searchParams.get("sort") || "Score";
  const userIdParam = url.searchParams.get("userId");
  const limit = Math.max(1, Math.min(200, Math.trunc(Number(url.searchParams.get("limit") || 60))));

  const conditions = ["1 = 1"];
  const params = [];

  // Separate boards: standard runs, or one day's Daily Rite (best run per player)
  const mode = url.searchParams.get("mode") === "daily" ? "daily" : "standard";
  if (mode === "daily") {
    const date = url.searchParams.get("dailyDate") || utcDate();
    if (!isValidDate(date)) return json({ ok: false, error: "Invalid date." }, 400);
    params.push(date);
    const p = params.length;
    conditions.push(`r.Mode = 'daily' AND r.DailyDate = ?${p}`);
    conditions.push(`r.Id = (SELECT r2.Id FROM RunScores r2 WHERE r2.UserId = r.UserId AND r2.Mode = 'daily' AND r2.DailyDate = ?${p} ORDER BY r2.Score DESC, r2.Id ASC LIMIT 1)`);
  } else {
    conditions.push("COALESCE(r.Mode, 'standard') = 'standard'");
  }

  if (search) {
    params.push(`%${search}%`);
    conditions.push(`u.Username LIKE ?${params.length}`);
  }
  if (difficulty && difficulty !== "All" && VALID_DIFFICULTIES.has(difficulty)) {
    params.push(difficulty);
    conditions.push(`r.Difficulty = ?${params.length}`);
  }
  if (heroClass && heroClass !== "All" && VALID_CLASSES.has(heroClass)) {
    params.push(heroClass);
    conditions.push(`r.HeroClass = ?${params.length}`);
  }
  if (userIdParam && Number(userIdParam) > 0) {
    params.push(Math.trunc(Number(userIdParam)));
    conditions.push(`r.UserId = ?${params.length}`);
  }

  let orderBy = "ORDER BY r.Score DESC, r.FloorReached DESC";
  if (sort === "Floor") orderBy = "ORDER BY r.FloorReached DESC, r.Score DESC";
  else if (sort === "Kills") orderBy = "ORDER BY r.EnemiesKilled DESC, r.Score DESC";
  else if (sort === "Recent") orderBy = "ORDER BY r.PlayedAt DESC";

  params.push(limit);
  const sql = `
    SELECT r.Id, r.UserId, u.Username, r.Score, r.FloorReached, r.RoomsCleared,
           r.EnemiesKilled, r.ItemsCollected, r.HeroClass, r.Difficulty,
           r.Victory, r.DurationSeconds, r.PlayedAt
    FROM RunScores r
    INNER JOIN Users u ON u.Id = r.UserId
    WHERE ${conditions.join(" AND ")}
    ${orderBy}
    LIMIT ?${params.length};
  `;

  const rowsRes = await env.DB.prepare(sql).bind(...params).all();
  const userCountRow = await env.DB.prepare("SELECT COUNT(*) AS TotalUsers FROM Users").first();
  const runCountRow = await env.DB.prepare("SELECT COUNT(*) AS TotalRuns FROM RunScores").first();

  const entries = (rowsRes.results || []).map((r) => ({
    id: Number(r.Id),
    userId: Number(r.UserId),
    username: r.Username,
    score: Number(r.Score),
    floorReached: Number(r.FloorReached),
    roomsCleared: Number(r.RoomsCleared),
    enemiesKilled: Number(r.EnemiesKilled),
    itemsCollected: Number(r.ItemsCollected),
    heroClass: r.HeroClass,
    difficulty: r.Difficulty,
    victory: Number(r.Victory) === 1,
    durationSeconds: Number(r.DurationSeconds),
    playedAt: r.PlayedAt,
  }));

  return json(
    {
      ok: true,
      entries,
      totalUsers: Number(userCountRow?.TotalUsers || 0),
      totalRuns: Number(runCountRow?.TotalRuns || 0),
    },
    200
  );
}

// ══════════════════════════════════════════════
//  PROGRESS SYNC
// ══════════════════════════════════════════════

const PROGRESS_LIMIT = 500;           // entries per list in one sync
const COUNTER_MAX = 10_000_000;
const RE_UNLOCK = /^(item|char|mode|title):[a-z0-9_]{1,40}$/;
const RE_ID = /^[a-z0-9_]{1,40}$/;
const RE_CODEX = /^(relic|active|trinket|omen|syn):[a-z0-9_]{1,40}$/;
const RE_MARK = /^[a-z0-9_]{1,40}:(Normal|Hard|Nightmare)$/;

/**
 * Two-way merge of a player's progression. The client sends everything it has; the server keeps the
 * union of unlocks/achievements/codex/marks and the larger value of each counter, then returns the
 * merged result. Every value only grows, so the order of syncs from several devices doesn't matter.
 */
async function handleProgressSync(request, env) {
  const authUser = await authenticateRequest(request, env.DB);
  if (!authUser) return json({ ok: false, error: "Session expired. Please sign in again." }, 401);
  const body = await readJson(request);
  if (!body) return json({ ok: false, error: "Invalid JSON payload." }, 400);

  const list = (v, re) => (Array.isArray(v) ? v : []).filter((x) => typeof x === "string" && re.test(x)).slice(0, PROGRESS_LIMIT);
  const unlocks = list(body.unlocks, RE_UNLOCK);
  const codex = list(body.codex, RE_CODEX);
  const marks = list(body.marks, RE_MARK);
  const achievements = Object.entries(body.achievements && typeof body.achievements === "object" ? body.achievements : {})
    .filter(([id, at]) => RE_ID.test(id) && typeof at === "string" && at.length <= 40).slice(0, PROGRESS_LIMIT);
  const counters = Object.entries(body.counters && typeof body.counters === "object" ? body.counters : {})
    .filter(([k, v]) => RE_ID.test(k) && Number.isFinite(Number(v))).slice(0, PROGRESS_LIMIT)
    .map(([k, v]) => [k, Math.max(0, Math.min(COUNTER_MAX, Math.trunc(Number(v))))]);

  const now = new Date().toISOString();
  const uid = authUser.Id;
  const stmts = [];
  for (const u of unlocks) stmts.push(env.DB.prepare("INSERT OR IGNORE INTO ProgressUnlocks (UserId, UnlockId, UnlockedAt) VALUES (?1, ?2, ?3)").bind(uid, u, now));
  for (const c of codex) stmts.push(env.DB.prepare("INSERT OR IGNORE INTO ProgressCodex (UserId, EntryId, FirstSeenAt) VALUES (?1, ?2, ?3)").bind(uid, c, now));
  for (const m of marks) stmts.push(env.DB.prepare("INSERT OR IGNORE INTO ProgressMarks (UserId, MarkId, EarnedAt) VALUES (?1, ?2, ?3)").bind(uid, m, now));
  for (const [id, at] of achievements) stmts.push(env.DB.prepare("INSERT OR IGNORE INTO ProgressAchievements (UserId, AchievementId, EarnedAt) VALUES (?1, ?2, ?3)").bind(uid, id, at));
  for (const [k, v] of counters) stmts.push(env.DB.prepare(
    "INSERT INTO ProgressCounters (UserId, CounterKey, Value) VALUES (?1, ?2, ?3) ON CONFLICT(UserId, CounterKey) DO UPDATE SET Value = MAX(Value, excluded.Value)"
  ).bind(uid, k, v));
  // D1 runs each batch as one transaction; keep batches modest
  for (let i = 0; i < stmts.length; i += 50) await env.DB.batch(stmts.slice(i, i + 50));

  const all = async (sql) => (await env.DB.prepare(sql).bind(uid).all()).results || [];
  const merged = {
    unlocks: (await all("SELECT UnlockId FROM ProgressUnlocks WHERE UserId = ?1")).map((r) => r.UnlockId),
    codex: (await all("SELECT EntryId FROM ProgressCodex WHERE UserId = ?1")).map((r) => r.EntryId),
    marks: (await all("SELECT MarkId FROM ProgressMarks WHERE UserId = ?1")).map((r) => r.MarkId),
    achievements: Object.fromEntries((await all("SELECT AchievementId, EarnedAt FROM ProgressAchievements WHERE UserId = ?1")).map((r) => [r.AchievementId, r.EarnedAt])),
    counters: Object.fromEntries((await all("SELECT CounterKey, Value FROM ProgressCounters WHERE UserId = ?1")).map((r) => [r.CounterKey, Number(r.Value)])),
  };
  return json({ ok: true, progress: merged }, 200);
}

// ══════════════════════════════════════════════
//  SHARED HELPERS & CRYPTO
// ══════════════════════════════════════════════

function calculateRunScore(floor, rooms, kills, items, difficulty, victory) {
  const basePoints = floor * 500 + rooms * 120 + kills * 35 + items * 150 + (victory ? 2000 : 0);
  const mult = difficulty === "Nightmare" ? 1.75 : difficulty === "Hard" ? 1.35 : 1.0;
  return Math.max(0, Math.round(basePoints * mult));
}

function validateUsername(username) {
  if (!username) return "Username cannot be empty.";
  if (username.length < 3 || username.length > 20) return "Username must be between 3 and 20 characters.";
  if (!/^[A-Za-z0-9_-]+$/.test(username)) return "Username may only use letters, digits, '_' and '-'.";
  return null;
}

async function createSession(db, userId, nowIso) {
  const raw = new Uint8Array(32);
  crypto.getRandomValues(raw);
  const token = Array.from(raw, (b) => b.toString(16).padStart(2, "0")).join("");
  const expiresAt = new Date(Date.now() + SESSION_TTL_DAYS * 86400_000).toISOString();

  await db.prepare("INSERT INTO Sessions (Token, UserId, CreatedAt, ExpiresAt) VALUES (?1, ?2, ?3, ?4)")
    .bind(token, userId, nowIso, expiresAt)
    .run();

  return token;
}

async function authenticateRequest(request, db) {
  const token = extractBearerToken(request);
  if (!token) return null;

  const row = await db.prepare(
    `SELECT u.Id, u.Username, u.PasswordHash, u.Salt, u.BestScore, u.BestFloor,
            u.TotalRuns, u.TotalKills, u.CreatedAt, u.LastLoginAt, s.ExpiresAt
     FROM Sessions s
     INNER JOIN Users u ON u.Id = s.UserId
     WHERE s.Token = ?1
     LIMIT 1`
  )
    .bind(token)
    .first();

  if (!row) return null;
  if (Date.parse(row.ExpiresAt) <= Date.now()) {
    await db.prepare("DELETE FROM Sessions WHERE Token = ?1").bind(token).run();
    return null;
  }
  return row;
}

function extractBearerToken(request) {
  const auth = request.headers.get("Authorization") || "";
  if (!auth.startsWith("Bearer ")) return "";
  return auth.slice(7).trim();
}

async function createPasswordHash(password) {
  const salt = new Uint8Array(16);
  crypto.getRandomValues(salt);
  const hashBytes = await pbkdf2Sha256(password, salt);
  return {
    hashBase64: bytesToBase64(hashBytes),
    saltBase64: bytesToBase64(salt),
  };
}

async function verifyPassword(password, storedHashBase64, storedSaltBase64) {
  try {
    const salt = base64ToBytes(storedSaltBase64);
    const expected = base64ToBytes(storedHashBase64);
    const candidate = await pbkdf2Sha256(password, salt);
    if (candidate.length !== expected.length) return false;
    let diff = 0;
    for (let i = 0; i < candidate.length; i++) {
      diff |= candidate[i] ^ expected[i];
    }
    return diff === 0;
  } catch {
    return false;
  }
}

async function pbkdf2Sha256(password, saltBytes) {
  const keyMaterial = await crypto.subtle.importKey(
    "raw",
    new TextEncoder().encode(password),
    "PBKDF2",
    false,
    ["deriveBits"]
  );
  const bits = await crypto.subtle.deriveBits(
    {
      name: "PBKDF2",
      salt: saltBytes,
      iterations: PBKDF2_ITERATIONS,
      hash: "SHA-256",
    },
    keyMaterial,
    256
  );
  return new Uint8Array(bits);
}

function bytesToBase64(bytes) {
  let binary = "";
  for (let i = 0; i < bytes.length; i++) binary += String.fromCharCode(bytes[i]);
  return btoa(binary);
}

function base64ToBytes(b64) {
  const binary = atob(b64);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return bytes;
}

function formatUser(row, lastLoginAt) {
  if (!row) return null;
  return {
    id: Number(row.Id),
    username: row.Username,
    bestScore: Number(row.BestScore),
    bestFloor: Number(row.BestFloor),
    totalRuns: Number(row.TotalRuns),
    totalKills: Number(row.TotalKills),
    createdAt: row.CreatedAt,
    lastLoginAt: lastLoginAt || row.LastLoginAt || "",
  };
}

async function readJson(request) {
  try {
    return await request.json();
  } catch {
    return null;
  }
}

function json(payload, status = 200) {
  return new Response(JSON.stringify(payload), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      ...CORS_HEADERS,
    },
  });
}
