# Changelog

## 2026-12-03
- Created this repository (`GTA-KERALA-2`) as the single working repo. `GTA-KERALA` (1) left untouched.
- Added the web prototype (v0.1: one 8×8-block city, vehicles, traffic, pedestrians, police, missions, save/load) at repo root.
- Added GitHub Actions APK build for the web prototype (build verified in CI, APK published).
- Imported the Unity 6 project from `GTA-KERALA` into `unity/` byte-for-byte (37 files, no edits).
- Added syntax-only C# CI check and `docs/`.

## Unity project hygiene (unverified until opened in Unity)
- Replaced obsolete Unity 6 APIs: `FindObjectOfType`/`FindObjectsOfType` → `FindFirstObjectByType`/`FindObjectsByType`, `Rigidbody.velocity` → `linearVelocity` (Integrated, not compiled).
- Added `unity/ProjectSettings/ProjectVersion.txt` (6000.0.23f1; Unity Hub may offer a patch-version upgrade — accept) and standard `com.unity.modules.*` entries so the folder opens from Unity Hub. Not yet opened in Unity.

## Web game: Neon Nexus visual overhaul (Implemented, headless-logic tested; NOT visually verified on device)
- Renamed to NEON NEXUS / Nexus City 2087; all Kerala/Kayalpuram names, landmarks, missions and vehicle names replaced.
- New look: neon-edged roads, dark tech ground, glass skyscrapers with coloured lit windows, neon rims/corner strips/antennas, hologram billboards, energy trees, neon canal and bridges, cyan lamps, purple/magenta sky, game now starts at dusk.
- Vehicles: glossy bodies, tinted glass, neon hubs, side light strips and additive underglow.
- UI recoloured cyan/violet. Android theme: display-cutout "shortEdges" + black window background (fix for white strip beside notch, untested).
- App id kept (`io.github.ashikmangalan.gtakerala`) so the new APK updates the old install only if signed with the same key; otherwise uninstall first. APK file renamed `Neon-Nexus.apk`.
- Test note: `sim.mjs` police-spawn check is flaky (also on the old baseline: player is busted before the check); `police_test.mjs` chase behaviour passes.
