-- Veilbound Cloud Relational Schema (Cloudflare D1 / SQLite)
-- Normalized 3-table design: Users 1──N RunScores, Users 1──N Sessions

CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash TEXT NOT NULL,
    Salt TEXT NOT NULL,
    BestScore INTEGER NOT NULL DEFAULT 0,
    BestFloor INTEGER NOT NULL DEFAULT 1,
    TotalRuns INTEGER NOT NULL DEFAULT 0,
    TotalKills INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    LastLoginAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS RunScores (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Score INTEGER NOT NULL,
    FloorReached INTEGER NOT NULL,
    RoomsCleared INTEGER NOT NULL,
    EnemiesKilled INTEGER NOT NULL,
    ItemsCollected INTEGER NOT NULL,
    HeroClass TEXT NOT NULL,
    Difficulty TEXT NOT NULL,
    Victory INTEGER NOT NULL DEFAULT 0,
    DurationSeconds REAL NOT NULL DEFAULT 0,
    PlayedAt TEXT NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Sessions (
    Token TEXT PRIMARY KEY,
    UserId INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL,
    ExpiresAt TEXT NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_runscores_score ON RunScores (Score DESC);
CREATE INDEX IF NOT EXISTS idx_runscores_userid ON RunScores (UserId);
CREATE INDEX IF NOT EXISTS idx_sessions_userid ON Sessions (UserId);
