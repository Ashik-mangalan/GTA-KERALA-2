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
