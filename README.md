# PhasmoSoloXP

Windows 10/11 x64 WPF companion for manually tracking a Phasmophobia investigation. It does not read game memory, inject into the game, send gameplay input, or interact with anti-cheat.

## Game data version

The target dataset is **Phasmophobia 0.21.0.0**, verified on **2026-12-17**. The official December 8, 2026 announcement documents the 42 Edgefield Road rework and other changes. A later official **0.21.1.0** patch was released on December 17, 2026, so this 0.21.0.0 database may not exactly describe the currently updated game. The application cannot read the game version; it displays this warning rather than claiming a match.

The 0.21.0.0 community reference set contains **30 ghost profiles**, **13 base maps plus 4 restricted map variants**, and **22 portable equipment items** (3 tiers in the reference catalog). Its roster includes Aswang, Deildegast, and Kormos. The Mimic's extra Ghost Orb is represented as fake evidence, separate from its three primary clues.

## Updated in this dataset

- Ghost evidence, guaranteed evidence, fake Mimic orb, hunt threshold ranges, source-listed speed ranges, and qualitative behavior notes.
- Evidence combination filtering for the three evidence-count presets and custom 0–3 slots. Nightmare/Insanity missing evidence is not treated as negative evidence.
- Map catalog includes Nell's Diner, the Edgefield rework, and the restricted variants found in the cited reference.
- Equipment catalog includes 22 portable tools. Equipment plans account for selected difficulty evidence slots, remaining compatible ghosts, carried/deployed equipment, stock, and free carrying slots; item priority is deterministic and explained.
- 42 Edgefield notes reflect the official patch announcement: its base layout is similar, but the kitchen and basement were redesigned. The patch announcement does not publish a complete canonical room/route list, so no room layout is fabricated.
- Versioned JSON ghost database export validates the target version, profile count, unique names, and three primary evidence types.

## Data limits — not represented as confirmed

- Official 0.21.0.0 patch notes do not publish a complete ghost-stat table. Ghost-level evidence, hunt thresholds, speed notes, maps, and equipment descriptions come from the cited community reference and its linked wiki material; these are not developer-authored guarantees.
- Difficulty profiles confirm only evidence-slot counts (Amateur/Intermediate/Professional 3, Nightmare 2, Insanity 1, Custom 0–3). Preparation time, starting sanity, hunt settings, drain rates, equipment restrictions, doors/exits, and reward multipliers are left `null` because the reviewed 0.21.0.0 sources did not establish them.
- Equipment catalog establishes item names, starter/optional grouping, and three tiers, not a fully verified tier-by-tier stat sheet.
- RoomDatabase lists supported map variants but intentionally has no room-name or route plans: the cited source and official patch notes are insufficient to validate every room and connection. RoomFinder uses player-entered observations and observed passages.
- XPOptimizer ranks only user-provided reward, duration, and success-rate estimates. It does not calculate the game's XP, bonus objectives, photo rewards, prestige progression, or custom multipliers.
- Current behavior notes are qualitative; they do not increase or decrease candidate scores. Candidate percentages are equal shares, not calibrated game probabilities.
- Screenshot capture displays the selected game window; automatic OCR and game-state interpretation are not implemented. Autonomous gameplay remains disabled.

## Sources checked on 2026-12-17

- Official Kinetic Games Steam announcement, **v0.21.0.0**, December Update Patch Notes: https://store.steampowered.com/news/app/739630/view/1851095567591013
- Official Kinetic Games Steam announcement, **v0.21.1.0** Patch Notes: https://store.steampowered.com/news/app/739630/view/1852363463733619
- Community ghost, map, and equipment reference, commit `490db4d` (dated December 2026): https://github.com/slizzedxtr/dxtrslizze/tree/490db4d55e124132478fd0d24faf57e7ed9ed4d0/phasmophobia
- Community version tracker, commit `c886d4e`, linking the Steam v0.21.0.0 announcement: https://github.com/greemeister/greemeister.github.io/blob/c886d4e943bef46732192a7bc074a9995613f005/EvidenceTracker/js/version.mjs

The official changelog is authoritative for the 0.21.0.0 release and Edgefield changes. The community references supply the expanded roster/equipment/map index; any details not corroborated by official patch notes remain community-sourced, not official.

## Build and run

Requires the .NET 8 SDK. On Windows:

```powershell
dotnet run --project src/PhasmoSoloXP.App/PhasmoSoloXP.App.csproj
dotnet run --project tests/PhasmoSoloXP.Tests/PhasmoSoloXP.Tests.csproj
```

The manually triggered **Windows x64 Release** GitHub Actions workflow builds and uploads a self-contained, single-file EXE artifact named `PhasmoSoloXP-win-x64`.
