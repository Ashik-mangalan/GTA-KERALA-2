# Build Guide

## A. Web prototype → APK (works today, phone-only)
Push to `main` → GitHub Actions builds `Neon-Nexus.apk` (Capacitor) → download from **Releases → Neon Nexus APK (latest)**. Uninstall an older build first (each build uses a fresh debug key).

## B. Unity project (`unity/`)
Requires a computer with **Unity 6.0 LTS** + Android Build Support. Steps are in `unity/README.md`:
1. New Universal 3D (URP) project → copy `unity/Assets` and merge `unity/Packages/manifest.json`.
2. Player Settings → Active Input Handling = **Input Manager (Old)**.
3. Tools → GTA KERALA → Create Prototype Scene; World → Generate Five Region Blockouts; World → Validate Region Scene Setup.
4. Tools → GTA KERALA → Android → Validate Android Build → Build Development APK.

Status: this path has **not** been run by anyone in this repo's history.

## C. Unity APK in CI (not set up)
Needs a Unity licence stored as GitHub secrets (GameCI `unity-builder`) and a pinned `ProjectSettings/ProjectVersion.txt`; the scene generator menus must be invoked with `-executeMethod` before building. Without a computer this is hard because Unity Personal activation requires uploading a licence file in a browser. Decide whether to pursue this before investing in more Unity code.

## D. CI that already exists
- `build-apk.yml` — web APK.
- `unity-syntax-check.yml` — Roslyn syntax parse of `unity/Assets/**/*.cs` (no type resolution).
