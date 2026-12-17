# PhasmoSoloXP

Windows 10/11 x64 WPF companion for manually tracking a Phasmophobia investigation. It does not read game memory, inject into the game, send gameplay input, or interact with anti-cheat.

## Implemented

- Evidence elimination, difficulty-aware evidence limits, and a next-evidence recommendation based on how well a clue splits the remaining candidates.
- A 27-ghost reference set with Mimic fake Ghost Orbs modeled separately.
- Six difficulty labels. Only evidence count is modeled: Amateur/Intermediate/Professional = 3, Nightmare = 2, Insanity = 1, Custom = user-selected 0–3. Preparation time, sanity, reward multipliers, and other contract settings are not read from the game.
- RoomFinder ranks manually recorded room signals. It deduplicates repeated signal types and requires multiple independent signal types before marking a room as supported; this is a prioritization heuristic, not room confirmation.
- InventoryManager plans a loadout and pickup trips from user-entered carried, deployed, and available equipment.
- MapManager can build routes from manually observed passages; it contains no fabricated floor plans.
- Assisted investigation planner, action log, pause/stop/emergency-stop states, and a guarded controller. Assisted mode suggests; the user performs the action.
- XP/minute from contracts with recorded durations. XPOptimizer ranks offers only when reward, duration, and success-rate estimates are provided; unknown risk is not guessed.
- Contract history and settings persist under `%AppData%\PhasmoSoloXP`.
- Movable always-on-top overlay, optional Windows SAPI speech, and manual desktop-region screenshot capture.
- Process connection card searches for `Phasmophobia.exe`, can show PID/window diagnostics, and captures the selected window instead of a manually entered desktop rectangle. The process must remain running and have a visible main window.
- A single WPF ComboBox style controls the normal, hover, popup, selected, and toggle-arrow states in all current dropdowns.

## Not implemented / safety limits

- Autonomous mode is deliberately blocked: there is no validated screen-state recognizer or game-input backend. The capture button only displays a screenshot; it does not detect game state, rooms, clues, menus, or loss of focus. Emergency Stop controls this helper only.
- Game menus, contract selection, journal entry, evidence reading, item pickup/use, movement, doors, and contract completion remain manual.
- The reference data is for patch **0.15.1.0 (December 2025)** and contains **27** ghosts, not the requested 30. No unsupported ghost profiles were invented.
- The map list is incomplete; room lists and floor plans are not bundled. MapManager only uses passages entered during the session.
- Difficulty values beyond evidence count, custom-contract UI reading, reward multipliers, prestige formulas, and bonus-objective recognition are not implemented.
- Behavior notes are qualitative and do not alter candidate ranking. Displayed candidate shares are equal weights, not calibrated in-game probabilities.
- Russian speech requires an installed Russian Windows SAPI voice and is off by default.

## Build and run

Requires the .NET 8 SDK. On Windows:

```powershell
dotnet run --project src/PhasmoSoloXP.App/PhasmoSoloXP.App.csproj
dotnet run --project tests/PhasmoSoloXP.Tests/PhasmoSoloXP.Tests.csproj
```

The manually triggered **Windows x64 Release** GitHub Actions workflow builds and uploads a self-contained, single-file EXE artifact named `PhasmoSoloXP-win-x64`.
