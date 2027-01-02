# Veilbound — Live QA Checklist

Manual checks for the things automated headless tests can't cover: real accounts, the live
Cloudflare cloud, offline mode, the exported `.exe`, and how the new content looks and feels.

**How to use:** play in the Godot editor (F5) unless a step says `.exe`. Tick ✅ or ❌ and add notes.
Send me the ❌ rows (with what you saw) and I'll fix them.

> ⚠ Accounts you register here are **real** and appear on the live Hall of Souls leaderboard.
> Use clearly-named test accounts (e.g. `qa_tester1`, `qa_tester2`) or your real one.

---

## A. Registration & sign-in (cloud online)

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| A1 | Launch with no account signed in | Sign-in window opens automatically; badge shows ☁ Cloud Sync Active | | |
| A2 | Register tab → name `ab` → any passwords | "Username must be between 3 and 20 characters." | | |
| A3 | Register → name `qa tester!` | "Username may only use letters, digits, '_' and '-'." | | |
| A4 | Register → valid name, password `123` | "Password must be at least 4 characters long." | | |
| A5 | Register → password and confirm differ | "Passwords do not match." | | |
| A6 | Register `qa_tester1` with a valid password | Success, window closes; menu shows the name | | |
| A7 | Register `qa_tester1` again (after signing out) | Error that the name is taken (message comes from the server) | | |
| A8 | Sign In with the wrong password | Error, not signed in | | |
| A9 | Sign In with empty fields | "Please enter both username and password." | | |
| A10 | Sign out, reopen the window | **Username pre-filled**, cursor in the password box | | |
| A11 | Restart the game | Sign-in window again; username still pre-filled, password empty | | |

## B. Profile editing

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| B1 | Signed in → rename to the same name | "New username matches your current username." | | |
| B2 | Rename to `qa_tester1b` | "Username updated to qa_tester1b."; header updates | | |
| B3 | Sign out → window pre-fills `qa_tester1b` | Pre-filled with the new name | | |
| B4 | Change password, wrong current password | "Current password is incorrect." (or server message) | | |
| B5 | Change password, new one `12` | "New password must be at least 4 characters long." | | |
| B6 | Change password properly, sign out, sign in with the **new** password | Works; old password fails | | |

## C. Runs, scores & Hall of Souls

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| C1 | Signed in: play until you die on Floor 1 | Game-over screen shows score; "Syncing High Score with Cloud…" then a result | | |
| C2 | Open Hall of Souls | Your run is listed with the right floor, hero and difficulty | | |
| C3 | Search your name / filter by difficulty / hero / sort | List updates correctly | | |
| C4 | Reach Floor 3, beat the Veil Sovereign, enter the Victory Portal | Victory screen; run saved as Victory | | |
| C4b | Beat the Veil Sovereign, take the trapdoor and die on Floor 4 | "SUCCUMBED TO THE VEIL" with "Won, fell on floor 4"; the run counts as a win, once | | |
| C5 | Play as **Guest** and die | "Guest run — sign in from the Main Menu to save High Scores." Nothing uploaded | | |

## D. Offline fallback & sync

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| D1 | Turn Wi-Fi/ethernet **off**, launch, sign in with an account used on this PC before | Signs in; badge shows 💾 Offline Mode | | |
| D2 | Offline, sign in with an account never used on this PC | "Cloud unreachable and no matching offline account found on this device." | | |
| D3 | Offline, try to rename or change password | "Cloud unreachable — reconnect …" message | | |
| D4 | Offline, play and die | Run saved locally (not lost) | | |
| D5 | Turn internet **on**, restart, sign in | The offline run uploads and appears in Hall of Souls | | |

## E. Save & Continue

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| E1 | Mid-run with a few relics and an active item, quit to menu | "Continue" button appears | | |
| E2 | Continue | Same floor/room, same hearts/coins; **relic tray, active item + charges, synergies kept** | | |
| E3 | ESC menu after Continue | Relics, synergy ✦ tiles and dash cooldown shown correctly | | |
| E4 | Die after continuing | Save removed (no Continue button) | | |

## F. New content: look & feel

| # | What | Check | ✅/❌ | Notes |
|---|---|---|---|---|
| F1 | Dodge dash (Shift) | Feels responsive; blue trail and cooldown bar under the feet look right; can dash through bullets | | |
| F2 | Chapter banners & torches | Banner on each new floor; torches flicker in each terrain colour | | |
| F3 | Shadow Weaver (Floor 2) | Reappearance ring readable, the rune shows which way spirals turn, webs and egg sacs break under blade and tears, Loom Lattice cells feel safe, gold needles can be parried, phases at 66% and 33% | | |
| F4 | Veil Sovereign (Floor 3) | Red cone readable; Bladesmith slash during the cone shows PARRIED! and stuns; rings' gaps fair; charge lane clear and the boss stays open after hitting a wall; lance circles dodgeable by walking; Verdict Wall's lit lane feels safe and reachable; phases at 70, 40 and 10%, Last Rite is a fair finish | | |
| F5 | Boss deaths | Slow-mo + burst, bullets vanish, game speed returns to normal | | |
| F5a | Boss fight length | Goliath about a minute without items, Sovereign about two; hits visibly do more while the boss is open (ring under it); no fight drags | | |
| F5b | Settings → Screen Shake, Screen Flashes, Boss Damage Numbers | Each changes the fight at once and is kept after a restart; with flashes off the gold parry cue is still clear | | |
| F5b2 | Settings → Calm Picture, Hit Effects | One press sets shake 30%, flashes Reduced and effects Fewer, and the rows show it; fights stay readable, every warning looks as before | | |
| F5b3 | First start on a PC (or after deleting `shader_cache` in the game's user folder) | Dark screen with a bar if it takes long; no freeze at the first bomb, relic, shop or boss | | |
| F5c | Boss sounds (headphones) | Each kind of attack is recognisable by its warning sound; nothing too loud or shrill | | |
| F6 | Horned Charger / Stone Eye Turret | "!" before charges; turret glow before firing; difficulty fair | | |
| F7 | Secret rooms | Cracked wall noticeable but subtle; bomb opens it; "?" on map; reward inside | | |
| F8 | Synergies | Badge above a matching relic; banner on pickup; effects noticeable | | |
| F9 | ESC codex | Guardian name, secret status, synergy tiles, "pairs with" hints | | |
| F10 | Menu → BOSSES | Bosses of floors you reached can be fought alone; the end page shows time and hits; ash, achievements and your saved run stay as they were | | |

## G. Windows `.exe` export

| # | Steps | Expected | ✅/❌ | Notes |
|---|---|---|---|---|
| G1 | Godot editor → **Editor → Manage Export Templates → Download and Install** (4.7.2 .NET) | Templates installed | | |
| G2 | **Project → Export → Windows Desktop → Export Project** (preset already set up, outputs to `build/windows/`) | `Veilbound.exe` + `Veilbound.pck` + `data_Veilbound_windows_x86_64` folder | | |
| G3 | Run the `.exe` outside Godot | Main menu loads; sprites/sounds OK | | |
| G4 | In the `.exe`: sign in, play a run, check Hall of Souls | Cloud works (☁ badge), run uploads | | |
| G5 | Copy the `build/windows` folder to another PC (no Godot/.NET) and run | Starts and works | | |

> Tell me when G1 is done and I can run G2 for you from the command line.
