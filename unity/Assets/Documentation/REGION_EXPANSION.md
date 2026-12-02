# GTA KERALA — Region Expansion

## Generate the world

In Unity 6, import the repository and run these editor commands in order:

1. **Tools → GTA KERALA → Create Prototype Scene** — creates Veyrapuram, the world streamer and the Coast exit gate; it also registers the prototype scene in Build Settings.
2. **Tools → GTA KERALA → World → Generate Five Region Blockouts** — creates five separate region scenes, reusable material assets, resident dialogue characters, mission markers, two traffic vehicles and two pedestrian waypoint loops per region, transition gates and Build Settings entries.
3. Run **Tools → GTA KERALA → Validate Prototype Scene** and **Tools → GTA KERALA → World → Validate Region Scene Setup**.
4. Test in Play Mode and check the Console.

## Regions and story objectives

- **Thirumala Coast** — coastal highway, fishing huts, boat silhouettes, lighthouse landmark and harbour elder.
- **Nalloor** — village roads, paddy plots, houses, agricultural landmark and cooperative manager.
- **Karthan Industrial Belt** — freight/warehouse blocks, industrial landmark and freight supervisor.
- **Meghavan Hills** — hillside rock forms, plantation cottages, viewpoint and plantation guide.
- **Aranyam** — forest canopy, ranger-station landmark and forest ranger.

The campaign now has sixteen sequential objectives: six Veyrapuram introduction objectives, a Coast gateway objective, and one story objective in each of the five new regions. Each regional story objective points to its resident. The marker guides the player to the NPC, and completing the full dialogue sequence completes the mission and awards the standard mission reward. Four additional travel objectives guide the player to the next region gate.

## Region streaming

The regions are separate additive scenes. Each has two inter-region gates; Thirumala Coast and Aranyam also have gates back to Veyrapuram. The game manager and world streamer stay in the prototype/bootstrap scene. On-foot travel keeps the player there; when driving, the occupied vehicle and player hierarchy move into the loaded region. Save files use version 6 and record the active region so a region save can restore the correct scene.

## Current implementation limits

- Region geometry is still greybox art made from Unity primitives. These are not finished GTA-scale environments.
- Region gates detect the player on foot or the vehicle currently being driven. A driven vehicle is moved with the player hierarchy into the destination scene.
- Each region has only a small two-vehicle traffic loop and two basic pedestrian walkers; it does not yet have a full traffic network, signals, crowds, or advanced pedestrian schedules.
- Region-specific weather and deeper NPC schedules are not yet populated.
- Additive loading, trigger behaviour, scene unloading, camera follow and save/load across region transitions have not been tested in Unity Play Mode.
- Android memory, loading time, thermal behaviour and frame rate have not been profiled.
- Generated scene and material assets are created when the editor menu is run. The source-code commit alone does not contain generated Unity scene assets.
