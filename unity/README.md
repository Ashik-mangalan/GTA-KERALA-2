# GTA KERALA — Unity 6 URP Prototype

A mobile-first 3D open-world game prototype set in Malavara, a fictional Kerala-inspired state. This repository contains Unity C# source and an Editor scene generator. It is not a finished game or prebuilt APK.

## Open the project
1. Install Unity 6.0 LTS with Android Build Support (Android SDK, NDK and OpenJDK).
2. Create a **Universal 3D / URP** project.
3. Copy this repository's `Assets` folder and `Packages/manifest.json` into the new project, replacing the generated manifest only after backing it up.
4. Open **Edit → Project Settings → Player → Other Settings → Configuration** and set **Active Input Handling** to **Input Manager (Old)**. The current runtime HUD uses Unity's legacy uGUI Standalone Input Module. Do not select **Both** for Android.
5. Wait for package resolution and script compilation.
6. Run **Tools → GTA KERALA → Create Prototype Scene**.
7. Open `Assets/Scenes/GTAKerala_Prototype.unity` and press Play.
8. Run **Tools → GTA KERALA → World → Generate Five Region Blockouts** to generate the five additional region scenes and register them in Build Settings. The generator returns the Editor to the prototype scene.
9. Run **Tools → GTA KERALA → World → Validate Region Scene Setup** to check that all six scenes are present and enabled in Build Settings.

## Prototype features in source
- Third-person CharacterController movement and follow camera.
- Runtime touch joystick, camera-look zone, run, jump, enter/exit, save and load controls.
- Arcade Rigidbody vehicle prototype with generated placeholder visuals.
- Procedural Veyrapuram road grid, building blocks, markings and street lights.
- District-specific greybox architecture: taller Downtown offices, compact Old Town shopfronts and awnings, Harbour warehouse forms, residential facades and tropical street trees.
- First-pass road infrastructure: continuous sidewalks, raised kerbs, road-edge lines, zebra crossings, central-junction traffic signal assemblies, stop lines, directional road signs and named Veyra Central / Old Town Link bus shelters.
- District landmarks: Veyrapuram Civic Plaza clock tower, Old Town Market Gateway, Harbour Beacon Tower and Residential Green Park.
- City services and businesses: Community Clinic, Malavara Market, Veyra Fuels and Veyra Auto Works, with proximity interaction zones. Malavara Market sells snacks for in-game cash; snack inventory is saved. Vehicles consume fuel while driven, can refuel at Veyra Fuels, and lose condition from hard collisions; Veyra Auto Works repairs vehicle condition. The clinic currently provides location information only.
- Five ambient pedestrian characters across the prototype city (one interaction NPC plus four waypoint walkers). Ambient walkers have basic obstacle sensing, left/right sidestep steering and stop behaviour when blocked. Six traffic vehicle silhouettes (sedan, taxi, delivery van, auto-rickshaw, city bus and motorcycle) follow separate directional lane loops with vehicle-specific speed profiles. Traffic agents use adaptive obstacle-following speed, braking distance and corner-speed reduction. Timed junction signals cycle through green, amber and all-red phases, and traffic agents stop when their approach has no green phase. Full lane-changing, junction reservation and pedestrian-crossing priority are still future work.
- Sixteen-stage introductory campaign: six Veyrapuram city objectives, a Coast gateway objective, and one story objective in each of five additional regions.
- Resident NPC interaction with a short branching-through-lines dialogue sequence.
- Objective navigation HUD showing direction and approximate distance.
- Schematic Veyrapuram world map with live player and active-objective markers; open it using MAP on the mobile HUD.
- Automatic Old Town checkpoint that saves player position and current progress.
- Cash pickup and status HUD.
- JSON save/load for player location, active streamed region, cash, snack inventory, vehicle fuel/condition, multi-stage mission progress, cash pickup state, time and weather; save versions 1–6 are supported.
- Pause menu with resume, save, load and settings actions.
- Persistent settings: Low/Medium/High graphics preset, shadow toggle, master audio volume and camera-look sensitivity.
- Conservative mobile performance defaults (60 FPS target, no MSAA or real-time shadows).
- Day/night cycle and clear/monsoon/mist fog presets.

## Android build workflow
After Unity has generated the prototype and all five region scenes:
1. Confirm Android Build Support, Android SDK & NDK Tools, and OpenJDK are installed through Unity Hub.
2. Run **Tools → GTA KERALA → Android → Validate Android Build**. Resolve every issue reported in the Console.
3. Run **Tools → GTA KERALA → Android → Build Development APK**.
4. The build script selects Android, configures a unique package ID, IL2CPP and ARM64, registers the six expected scenes, and writes a development APK to `Build/Android/GTA-KERALA.apk`.
5. Install the APK on a device and test controls, region transitions, saving/loading, traffic and performance. A successful build only proves that Unity produced a package; it does not prove these gameplay systems work correctly.

The APK builder is an Editor utility. It has been added to source control but has not itself been compiled or run in Unity in this environment.

## Android build baseline
- Switch Build Profile / Build Settings to Android.
- Use ARM64 and IL2CPP for a release build.
- Set a unique package identifier under Player Settings.
- Start with a conservative render scale, shadows and texture sizes; profile on the actual target phone before increasing quality.
- Use Development Build for initial device testing and inspect the Unity Console / Android log output.

## Controls
- Editor: WASD / arrow keys, Left Shift to run, E near a car to enter or exit, F to interact with nearby NPCs and services.
- Android: left joystick to move, right side drag to rotate camera, RUN / JUMP / ENTER (TALK / USE nearby) buttons, SAVE / LOAD.

## Important status
The Editor menus create the prototype and region scenes locally; generated scene files are not committed automatically. Region streaming, vehicle transfer, save restoration and AI loops still require Unity Play Mode validation. Source changes pushed to GitHub have not been compiled in Unity or tested on a physical Android device in this environment. Treat all gameplay systems as prototypes until those checks pass.


## Latest gameplay systems
- Six ambient vehicle types can be entered and driven; their waypoint AI resumes after the player exits.
- Player health is affected by collisions with traffic vehicles. Snacks restore health, the Community Clinic restores health, and reaching zero health triggers recovery at the starting area.
- Completing each story objective awards ₹150. Player health is stored in save version 6; older save versions remain supported.
- Monsoon weather includes a lightweight rain-particle effect that follows the player; clear and mist presets remain available.

- The introductory campaign now has sixteen sequential objectives across Veyrapuram, Thirumala Coast, Nalloor, Karthan Industrial Belt, Meghavan Hills and Aranyam.
- Five separate region greybox scenes are generated with additive scene streaming gates, resident dialogue, two basic traffic agents and two pedestrian walkers per region. Driven vehicles can travel through region gates with the player.
- Each regional story mission is completed by talking through the resident's full dialogue sequence; travel objectives between regions point to the next highway gate.
- A wanted-level system responds to traffic collisions, dispatches one or two pursuing police patrol cars, flashes emergency lights and gradually clears after the player avoids further incidents.
- Player-driven vehicles now have a spatial engine loop whose pitch responds to speed; dispatched police vehicles use flashing lights and a spatial siren.
- Four named resident characters provide district-specific dialogue in Old Town, Harbour, Downtown and Malavara Market.
