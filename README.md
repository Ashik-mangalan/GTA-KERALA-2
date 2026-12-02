# GTA Kerala — Kayalpuram

An original open-world 3D action-adventure that runs in the browser (desktop and Android). Fictional Kerala-inspired city, fictional police, arcade non-graphic action. Built with plain ES modules + [three.js](https://threejs.org) — no build step, works on GitHub Pages.

## Install (Android APK)
The APK is built automatically by GitHub Actions (`.github/workflows/build-apk.yml`) every time you push to `main`.
1. Open the repo → **Actions** → wait for **Build Android APK** to turn green (about 5–10 min).
2. Open the repo → **Releases** → **GTA Kerala APK (latest)** → download `GTA-Kerala.apk` and install it (allow "install unknown apps" for Chrome when asked).
3. If an older build is installed, uninstall it first (each build is signed with a fresh debug key).

three.js is bundled inside the APK, so the game works offline. For desktop testing run `python3 -m http.server` here and open `http://localhost:8000` (needs internet for three.js).

## Controls
| | Desktop | Phone |
|---|---|---|
| Move / steer | `WASD` | left joystick |
| Look | mouse drag, `Q`/`R` | drag anywhere |
| Run | `Shift` | RUN button |
| Jump / handbrake | `Space` | JUMP / BRAKE |
| Interact / enter / exit | `E` | E button |
| Horn | `H` | HORN (in vehicle) |
| Camera distance | `C` | ⟳ |
| Big map / pause | `M` / `Esc` | tap minimap / ❚❚ |

## What's in the game
- **City**: 8×8-block city with a backwater canal and 9 bridges, ~190 buildings, landmarks (church, temple, lighthouse, Chinese fishing nets, park), coconut palms, hills, traffic signals, crosswalks.
- **Living world**: day/night cycle (emissive windows, street lamps, stars, moon), dynamic weather (clear / cloudy / rain / fog / storm with lightning), pedestrians with a daily routine (commute, work, lunch, evening, asleep), crossings that wait for signals.
- **Vehicles**: hatchback, sedan, taxi, auto-rickshaw, motorbike, bus, cargo truck, police cruiser. Each with its own handling, handbrake slides, crash damage (dents, smoke, fire), tail-lights/brake-lights.
- **Traffic**: AI cars drive on the left, follow lanes, obey the lights, brake for obstacles, can be carjacked.
- **Missions**: 5-part story, delivery jobs (Spice Market), driving challenges (Onam Garage), 16 hidden Kerala Coins, 5 landmarks to discover. Cash + XP + levels (more health/stamina).
- **Police**: 5-star wanted system, patrol cruisers chase and ram, search/evade phase, BUSTED and WASTED.
- **UI**: rotating minimap + big map, health/stamina, speedometer, objectives with timers, toasts, pause, settings, save/load (localStorage + autosave), outfit customisation, shops (hospital, chai, garage repair).
- **Mobile**: touch joystick, buttons, drag-to-look, auto quality (drops shadows / resolution if FPS is low).

## Code layout
| File | Role |
|---|---|
| `index.html`, `style.css` | page, HUD, menus, touch controls, three.js loader |
| `main.js` | boot, game loop, interaction, adaptive quality |
| `config.js` | constants, grid helpers, settings defaults |
| `world.js` | city generation, colliders, bridges, landmarks, markers |
| `env.js` | day/night, sky, lights, fog, weather, rain |
| `player.js`, `camera.js`, `input.js` | character, third-person camera, keyboard/touch input |
| `vehicles.js` | vehicle models, physics, damage, collisions, enter/exit |
| `traffic.js`, `npcs.js`, `police.js` | traffic AI + signals, pedestrians, wanted/chase system |
| `missions.js` | story, jobs, races, collectibles, rewards |
| `ui.js`, `save.js`, `audio.js` | HUD/menus/minimap, persistence, synthesised sound |
