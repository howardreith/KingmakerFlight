# Kingmaker Flight — repository instructions

Standalone Unity Mod Manager mod adding tactical flight to Pathfinder: Kingmaker
(Windows, game 2.1.7). Product scope and milestones: the owner's charter 1.2
(`Kingmaker_Flight_Project_Charter_v1_2.docx`). Native contract: `docs/NATIVE-CONTRACT.md`. Validation policy: `docs/VALIDATION.md`.

## Rules for every change

- This repository is **public**. Never commit game or loader binaries, decompiled
  game source, saves, raw game logs, credentials or machine-private paths beyond
  the documented defaults. Reference DLLs are resolved from a local game install
  and verified against `scripts/reference-pins.json` (loader) and `references/game-identity.json` (game).
- Build baseline: .NET Framework 4.7, C# 7.3, compile references UnityModManager
  0.31.1.0 and Harmony12 1.2.0.1 (hash-pinned). The installed loader runtime is
  recorded separately and never raises the compile baseline.
- Keep rule/spatial logic (`src/KingmakerFlight/Core`) free of game types so it is
  covered by offline tests. Game patches, adapters and UI live under
  `src/KingmakerFlight/Native` and stay scoped to participating units.
- One authoritative flight state per unit and one position writer. Cosmetic offsets
  never alter mechanical altitude, reach or movement cost.
- Native experiments run only against the disposable, profile-isolated test copy
  through `scripts/runtime/`. Never launch, modify or save in the owner's live
  installation or campaign profile.
- Do not add dependencies without a concrete benefit. Do not modify sibling mods. Native runs coordinate with other
  Kingmaker labs only through the neutral reservation in `docs/NATIVE-RESERVATION.md`; no lab depends on another.
- Never merge, tag, release, force-push or request human reviewers.

## Commands

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build.ps1      # build + reference/manifest checks
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Test.ps1       # gate: build, reference audit, offline tests
```

Native scenarios and their evidence rules: `docs/VALIDATION.md`.
