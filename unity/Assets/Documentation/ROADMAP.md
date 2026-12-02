# GTA KERALA Development Roadmap

## Source prototype systems
- [x] Third-person player movement and follow camera.
- [x] Runtime Android HUD with joystick, look drag, run, jump and vehicle interaction.
- [x] Arcade vehicle prototype with enter/exit.
- [x] Six traffic vehicle types can be taken over and driven; AI resumes when the player exits.
- [x] Procedural Veyrapuram greybox road/building layout with district-specific architecture; generated city meshes are marked static for batching.
- [x] First-pass road infrastructure: sidewalks, raised kerbs, edge lines, junction zebra crossings, signal assemblies, stop lines, directional signs and two named bus shelters.
- [x] First Veyrapuram landmarks: civic plaza clock tower, Old Town market gateway, Harbour beacon tower and Residential Green Park.
- [x] Waypoint pedestrian and traffic prototypes.
- [x] Six ambient traffic silhouettes: starter sedan, taxi, delivery van, auto-rickshaw, city bus and motorcycle, using road waypoint loops.
- [x] Adaptive traffic obstacle following with distance-based speed reduction and braking.
- [x] Corner-aware traffic speed reduction before waypoint turns.
- [x] Separate directional waypoint lanes and vehicle-specific traffic speed profiles.
- [x] Timed horizontal/vertical junction signals with amber and all-red phases; traffic agents stop for red and amber.
- [x] Pedestrian obstacle probes with simple left/right sidestep steering and stop behaviour when both sides are blocked.
- [x] Unity Editor scene generator.
- [x] Sixteen-stage introductory campaign: six Veyrapuram objectives, a Coast gateway, and one location objective in each of five additional regions.
- [x] Police wanted-level HUD, traffic-collision incident reporting, one/two patrol dispatch, flashing emergency lights, spatial siren audio and timed wanted-level decay.
- [x] Procedural spatial engine loop for player-driven vehicles with speed-linked pitch.
- [x] Four resident NPCs with proximity interaction and district-specific dialogue UI.
- [x] Four additional ambient pedestrian walkers with district-specific waypoint loops (basic waypoint motion; no crowd avoidance yet).
- [x] Objective direction and distance HUD with throttled target scanning.
- [x] Old Town automatic checkpoint save trigger.
- [x] Cash pickup and JSON save/load.
- [x] Day/night cycle and clear/monsoon/mist atmosphere presets.
- [x] Lightweight monsoon rain particle effect that follows the player and is disabled outside monsoon weather.
- [x] Mobile save/load controls and Android input setup correction.
- [x] Pause menu with resume/save/load.
- [x] Baseline mobile performance profile.
- [x] Runtime Veyrapuram schematic world map with live player and active-objective markers.
- [x] Persistent settings menu for graphics presets, shadows, master volume and camera-look sensitivity.
- [x] Interactive Malavara Market snack purchase with cash deduction and save-persistent snack inventory.
- [x] Player health, vehicle-collision damage, snack-based recovery, clinic healing and respawn recovery.
- [x] Mission completion cash rewards and persistent player health.
- [x] Vehicle fuel consumption, refuelling at Veyra Fuels, collision-based condition loss and repairs at Veyra Auto Works.
- [x] Community Clinic proximity interaction with local service information.

- [x] Five separate region greybox scene generators for Thirumala Coast, Nalloor, Karthan Industrial Belt, Meghavan Hills and Aranyam.
- [x] Region transition gates and additive scene streaming source; prototype and region scenes are registered in Build Settings.
- [x] Region-specific resident dialogue, sequential regional story objectives and four inter-region travel objectives.
- [x] Two basic traffic waypoint agents and two pedestrian waypoint walkers generated in each regional blockout.
- [x] Version 6 save data records the active streamed region for scene-aware restore.

## Next production milestones
1. Open in Unity 6 URP, resolve package and compile errors, generate the Veyrapuram prototype and five region scenes, then run Play Mode. Validate region gates and unload/reload behaviour before treating streaming as production-ready.
2. Test touch input, camera, vehicle entry/exit, save/load and mission trigger on Android.
3. Replace primitive placeholder art with original optimized Malavara assets and animations.
4. Expand district blockout with detailed storefront signs, lane-specific markings, junction turn lanes and a more varied road hierarchy.
5. Upgrade traffic with lane-aware steering, junction turning, safe passing and pedestrian-crossing priority.
6. Convert location objectives into NPC-driven missions with dialogue choices, mission states, and region-specific rewards.
7. Expand NPC dialogue, pedestrian crowd navigation and road rules; add vehicle audio and mission-specific characters.
8. Add weather visuals, monsoon rain, wet-road material response, audio ambience and more detailed lighting.
9. Expand Veyrapuram into named sub-districts, then add the remaining five regions only after performance targets are met.

## Quality gates
- No feature is declared complete until it compiles and runs in Unity.
- Validate Android input on a physical device.
- Profile CPU, GPU, memory, thermals and frame time on the target phone.
- Keep a known-good commit before major changes.
- Use LODs, occlusion, pooled NPC/traffic, baked lighting and streamed world sectors before expanding the map.
