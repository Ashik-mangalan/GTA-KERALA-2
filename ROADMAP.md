# GTA Kerala — Development Roadmap

Honest status. "Done" means implemented and exercised by headless logic tests; **none of it has been visually tested with real WebGL yet** (first thing to do after deploying: play it on a phone and report FPS/visual bugs).

## Done (version 0.1 — one city, "Kayalpuram")
- 8×8-block city, canal + 9 bridges, ~190 buildings, 5 landmarks, parks, trees, signals, crosswalks
- Day/night, 5 weather types, rain, lightning
- On-foot controller (walk/run/jump/stamina), third-person camera with collision, outfit customisation
- 8 vehicle types with physics, damage, enter/exit/carjack
- AI traffic (left-hand, lanes, signals), pedestrians with daily-routine density, crossings
- 5-star police, chase, search/evade, busted/wasted
- 5 story missions, delivery jobs, 3 race types, 16 coins, 5 discoverable landmarks, XP/levels
- HUD, minimap, big map, pause/settings, save/load, touch controls, PWA files

## Not done (nothing below exists yet)
| Area | Missing |
|---|---|
| World scale | Multiple cities, towns, villages, mountains, forests, highways, airport, harbour, rural roads — current map is ~0.9 km² |
| Buildings | All buildings are exterior-only. No interiors, no furniture, no luxury mansions/apartments/hotels/restaurants as distinct types |
| Story | No characters with dialogue, no cutscenes, no relationships, no gangs, no chapters beyond 5 short missions |
| Vehicles | No bicycles, helicopters, airplanes, boats; no dealerships; no vehicle customisation |
| Living city | No NPCs inside buildings/shops, no shop workers/customers, no ambulance/fire services, no foot police, no dynamic events |
| Player | No swimming, no inventory, no property ownership |
| Tech | Procedural box-based art (no real models/textures), no chunk streaming, no LOD |

## Plan (each phase must be tested and playable before the next)
1. **Verify v0.1 on a real phone** — fix rendering/performance problems. *(next)*
2. **Interiors** — enter/exit via doors into separate interior cells (shop, hospital, police station, house) with furniture, shopkeeper NPC, buying items, inventory.
3. **Story engine** — dialogue boxes, simple scripted cutscenes (camera paths), characters + relationship values, chapter 1–2 (~10 missions).
4. **Properties & economy** — buy houses/garages, save points, income, shops stock.
5. **More vehicles** — bicycle, dealership + customisation, boats + swimming.
6. **World streaming** — chunk-based map so multiple regions fit on mobile.
7. **Region 2: coast/port town** (harbour, boats). **Region 3: hill/forest villages** (rural roads, mountains).
8. **Air vehicles + airport.**
9. **Emergency services, foot police, dynamic events, more chapters.**
10. **Optimisation pass** on low-end Android; replace placeholder art with proper models.

Full "San Andreas scale" is a multi-year, multi-person project; this roadmap grows toward it in playable steps.
