/**
 * Daily Rite: one seeded run per UTC day, the same for everyone.
 * The game computes the same values (Systems.DailyRite): keep both in step.
 */
import { HEROES } from "./heroes.js";

/** FNV-1a 64-bit of a string, as an unsigned decimal string (matches the C# version). */
export function fnv1a64(text) {
  let h = 14695981039346656037n;
  const prime = 1099511628211n;
  const mask = (1n << 64n) - 1n;
  for (const ch of text) {
    h ^= BigInt(ch.charCodeAt(0));
    h = (h * prime) & mask;
  }
  return h === 0n ? "1" : h.toString();
}

/** "YYYY-MM-DD" for a Date in UTC. */
export function utcDate(d = new Date()) {
  return d.toISOString().slice(0, 10);
}

export function isValidDate(s) {
  return typeof s === "string" && /^\d{4}-\d{2}-\d{2}$/.test(s) && !Number.isNaN(Date.parse(s + "T00:00:00Z"));
}

export function dailySeed(date) {
  return fnv1a64("veilbound-daily-" + date);
}

/** The hero of the day rotates through the roster (days since 1970-01-01, UTC). */
export function dailyHero(date) {
  const days = Math.floor(Date.parse(date + "T00:00:00Z") / 86400000);
  return HEROES[((days % HEROES.length) + HEROES.length) % HEROES.length];
}

/** Daily runs may be submitted for today or yesterday (a run started before midnight). */
export function isAcceptedDailyDate(date, now = new Date()) {
  if (!isValidDate(date)) return false;
  const today = utcDate(now);
  const yesterday = utcDate(new Date(now.getTime() - 86400000));
  return date === today || date === yesterday;
}
