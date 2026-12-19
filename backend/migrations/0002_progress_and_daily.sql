-- Migration 0002 (2026-12): cloud progress sync + Daily Rite runs.
-- Apply ONCE to an existing database (after schema.sql):
--   npx wrangler d1 execute veilbound-db --remote --file=./migrations/0002_progress_and_daily.sql
-- Progress rows only grow: sets are inserted once, counters keep the larger value.

ALTER TABLE RunScores ADD COLUMN Mode TEXT NOT NULL DEFAULT 'standard';
ALTER TABLE RunScores ADD COLUMN Seed TEXT;
ALTER TABLE RunScores ADD COLUMN DailyDate TEXT;
CREATE INDEX IF NOT EXISTS idx_runscores_mode_daily ON RunScores (Mode, DailyDate, Score DESC);

CREATE TABLE IF NOT EXISTS ProgressUnlocks (
    UserId INTEGER NOT NULL, UnlockId TEXT NOT NULL, UnlockedAt TEXT NOT NULL,
    PRIMARY KEY (UserId, UnlockId),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS ProgressAchievements (
    UserId INTEGER NOT NULL, AchievementId TEXT NOT NULL, EarnedAt TEXT NOT NULL,
    PRIMARY KEY (UserId, AchievementId),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS ProgressCounters (
    UserId INTEGER NOT NULL, CounterKey TEXT NOT NULL, Value INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (UserId, CounterKey),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS ProgressCodex (
    UserId INTEGER NOT NULL, EntryId TEXT NOT NULL, FirstSeenAt TEXT NOT NULL,
    PRIMARY KEY (UserId, EntryId),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS ProgressMarks (
    UserId INTEGER NOT NULL, MarkId TEXT NOT NULL, EarnedAt TEXT NOT NULL,
    PRIMARY KEY (UserId, MarkId),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
