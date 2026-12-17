# PhasmoSoloXP

Windows 10/11 x64 WPF assistant for manually tracking a Phasmophobia investigation. The application does not read game memory, inject into the game, or interact with anti-cheat.

## What works

- Manual evidence checklist and deterministic candidate elimination for 27 ghost profiles.
- Mimic's always-present fake Ghost Orb is modeled separately from its three real evidence types.
- Standard, Nightmare, Insanity, and custom evidence-slot settings.
- Candidate percentages show equal shares among evidence-compatible ghosts; they are **not** calibrated game probabilities and behavior observations do not change them.
- Russian behavior notes and limited-evidence guaranteed clue references.
- Map selection from the included map list, with editable map and room names.
- Manual contract XP/outcome entry, JSON history, and summary statistics.
- Movable, always-on-top overlay with adjustable opacity.
- Windows desktop-region screenshot capture by manually entered screen coordinates.
- Optional Windows SAPI speech notifications, using the system's installed voice.
- User settings, contract history, and error log are stored under `%AppData%\PhasmoSoloXP`.

## Explicit limitations

- The included evidence database is referenced to Phasmophobia patch **0.15.1.0 (December 2025)** and contains **27**, not 30, verified ghost profiles. Do not treat it as current if the game has changed since that patch.
- Screenshot capture only displays the selected image. Automatic OCR, clue detection, room recognition, and screen-based measurement are **not implemented**.
- Room names are entered manually; map room lists are not bundled.
- XP is entered from the contract screen. Automatic game XP calculation, prestige level tracking, and efficiency scoring are not implemented because no verified current formula is embedded.
- SAPI speech depends on Windows and an installed Russian voice; speech is disabled by default.
- Behavior notes are qualitative hints, not proof and not part of candidate probabilities.

## Build and run

Requires the .NET 8 SDK. On Windows:

```powershell
dotnet run --project src/PhasmoSoloXP.App/PhasmoSoloXP.App.csproj
dotnet run --project tests/PhasmoSoloXP.Tests/PhasmoSoloXP.Tests.csproj
```

The manual GitHub Actions workflow `Windows x64 Release` publishes a self-contained, single-file Windows x64 executable and uploads it as the `PhasmoSoloXP-win-x64` artifact. Run it from **Actions → Windows x64 Release → Run workflow**.
