# Scripts behind the measurements

Rough research scripts, kept so the numbers can be measured again. Paths inside point to a temporary folder and must be changed first.

- `whole.gd`, `run.sh`: a bot plays whole runs (note `gap_3`). `patch.mjs`, `p2.mjs`, `ed.mjs`: the changes tried on a copy of the game. `an.mjs`: reads the logs.
- `rooms.gd`, `boss2.gd`, `dps.gd`: single rooms, bosses and damage (note `own_power_curve`).
- `sim3.js`: relic choice as a simulation (note `builds_and_items`).

`.gdignore` keeps Godot from importing this folder.
