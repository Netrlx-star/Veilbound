/**
 * Playable heroes the leaderboard accepts, by their save key (Systems.CharacterDef.SaveKey in the game).
 *
 * Keep this in step with scripts/systems/CharacterDef.cs (CharacterCatalog). The game checks it at
 * startup in debug builds (ContentValidator) and reports any hero missing here.
 * After adding a hero: redeploy the Worker BEFORE releasing a game build that has the new hero.
 */
export const HEROES = ["Wanderer", "Bladesmith", "PyreAcolyte", "VowKeeper", "Mummer", "Stormcantor", "TitheWarden", "Sundered"];
