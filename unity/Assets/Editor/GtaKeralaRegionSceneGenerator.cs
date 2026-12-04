using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates five separate, lightweight region blockout scenes. Each region is kept
/// in its own scene so the world can be streamed instead of loaded as one huge map.
/// </summary>
public static class GtaKeralaRegionSceneGenerator
{
    private const string SceneFolder = "Assets/Scenes/Regions";
    private const string MaterialFolder = "Assets/Scenes/Regions/Materials";
    private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

    private struct Region
    {
        public string name;
        public string scene;
        public Color ground;
        public Color road;
        public Color accent;
        public string landmark;
        public int propCount;
        public float roadLength;
    }

    [MenuItem("Tools/GTA KERALA/World/Generate Five Region Blockouts")]
    public static void GenerateAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolders();
        Region[] regions =
        {
            new Region { name = "Thirumala Coast", scene = "Region_ThirumalaCoast", ground = new Color(.72f,.67f,.43f), road = new Color(.16f,.18f,.18f), accent = new Color(.08f,.43f,.48f), landmark = "Thirumala Lighthouse", propCount = 18, roadLength = 260f },
            new Region { name = "Nalloor", scene = "Region_Nalloor", ground = new Color(.25f,.39f,.20f), road = new Color(.20f,.21f,.19f), accent = new Color(.75f,.63f,.30f), landmark = "Nalloor Paddy Cooperative", propCount = 26, roadLength = 280f },
            new Region { name = "Karthan Industrial Belt", scene = "Region_KarthanIndustrial", ground = new Color(.30f,.31f,.30f), road = new Color(.12f,.13f,.14f), accent = new Color(.83f,.39f,.13f), landmark = "Karthan Freight Terminal", propCount = 22, roadLength = 300f },
            new Region { name = "Meghavan Hills", scene = "Region_MeghavanHills", ground = new Color(.20f,.34f,.22f), road = new Color(.18f,.19f,.18f), accent = new Color(.48f,.35f,.22f), landmark = "Meghavan Hill Viewpoint", propCount = 24, roadLength = 260f },
            new Region { name = "Aranyam", scene = "Region_Aranyam", ground = new Color(.12f,.27f,.16f), road = new Color(.23f,.20f,.15f), accent = new Color(.48f,.55f,.28f), landmark = "Aranyam Forest Ranger Station", propCount = 30, roadLength = 280f }
        };

        foreach (Region region in regions)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildRegion(region);
            EditorSceneManager.SaveScene(scene, SceneFolder + "/" + region.scene + ".unity");
        }

        RegisterRegionScenesInBuildSettings(regions);
        AssetDatabase.SaveAssets();
        string prototypePath = "Assets/Scenes/GTAKerala_Prototype.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(prototypePath))
            EditorSceneManager.OpenScene(prototypePath, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("GTA KERALA", "Created five separate region blockout scenes, added them to Build Settings, and placed transition gates between the regions. The prototype scene has been reopened. Runtime travel still needs Play Mode validation.", "OK");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder(SceneFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Regions");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder(SceneFolder, "Materials");
        MaterialCache.Clear();
    }

    private static void BuildRegion(Region region)
    {
        GameObject root = new GameObject(region.name + " - Region Blockout");
        root.transform.position = Vector3.zero;
        Material ground = MakeMaterial(region.ground);
        Material road = MakeMaterial(region.road);
        Material accent = MakeMaterial(region.accent);
        Material concrete = MakeMaterial(new Color(.48f,.48f,.45f));
        Material dark = MakeMaterial(new Color(.12f,.14f,.14f));

        GameObject terrain = GameObject.CreatePrimitive(PrimitiveType.Plane);
        terrain.name = region.name + " Terrain";
        terrain.transform.SetParent(root.transform, false);
        terrain.transform.localScale = new Vector3(32f, 1f, 32f);
        terrain.GetComponent<Renderer>().sharedMaterial = ground;
        terrain.isStatic = true;

        MakePart(root.transform, "Main Regional Highway", PrimitiveType.Cube,
            new Vector3(0f,.03f,0f), new Vector3(14f,.12f,region.roadLength), road, true);
        MakePart(root.transform, "Highway Centre Line", PrimitiveType.Cube,
            new Vector3(0f,.105f,0f), new Vector3(.18f,.025f,region.roadLength-8f), accent, false);
        MakePart(root.transform, "Regional Side Road East", PrimitiveType.Cube,
            new Vector3(44f,.035f,0f), new Vector3(7f,.13f,region.roadLength*.55f), road, true);
        MakePart(root.transform, "Regional Side Road West", PrimitiveType.Cube,
            new Vector3(-48f,.035f,12f), new Vector3(7f,.13f,region.roadLength*.42f), road, true);

        string northScene = GetNorthRegion(region.scene);
        string southScene = GetSouthRegion(region.scene);
        CreatePortal(root.transform, "Northbound Region Gate", new Vector3(0f,1f,-region.roadLength*.48f),
            northScene, new Vector3(0f,1f,GetRegionLength(northScene)*.42f));
        CreatePortal(root.transform, "Southbound Region Gate", new Vector3(0f,1f,region.roadLength*.48f),
            southScene, new Vector3(0f,1f,-GetRegionLength(southScene)*.42f));
        if (region.scene == "Region_ThirumalaCoast")
            CreatePortal(root.transform, "Veyrapuram City Gate", new Vector3(42f,1f,0f),
                "GTAKerala_Prototype", new Vector3(112f,1f,96f));
        if (region.scene == "Region_Aranyam")
            CreatePortal(root.transform, "Veyrapuram City Gate", new Vector3(-42f,1f,0f),
                "GTAKerala_Prototype", new Vector3(-112f,1f,-96f));

        for (int i = 0; i < 12; i++)
        {
            float z = -region.roadLength*.46f + i*(region.roadLength*.92f/11f);
            MakePart(root.transform, "Highway Edge Marker", PrimitiveType.Cube,
                new Vector3(-6.75f,.12f,z), new Vector3(.16f,.025f,2.2f), concrete, false);
            MakePart(root.transform, "Highway Edge Marker", PrimitiveType.Cube,
                new Vector3(6.75f,.12f,z), new Vector3(.16f,.025f,2.2f), concrete, false);
        }

        MakePart(root.transform, region.landmark, PrimitiveType.Cube,
            new Vector3(0f,3f,region.roadLength*.28f), new Vector3(12f,6f,8f), accent, true);
        MakePart(root.transform, "Landmark Entrance", PrimitiveType.Cube,
            new Vector3(0f,1.5f,region.roadLength*.28f-4.1f), new Vector3(3f,3f,.25f), dark, false);
        MakePart(root.transform, "Regional Bus Shelter", PrimitiveType.Cube,
            new Vector3(11f,1.5f,-region.roadLength*.18f), new Vector3(5f,3f,2.5f), concrete, true);

        string missionId = GetRegionMissionId(region.scene);
        CreateRegionMissionMarker(root.transform, missionId,
            new Vector3(16.5f,.12f,region.roadLength*.28f), false);
        string exitMissionId = GetRegionExitMissionId(region.scene);
        if (!string.IsNullOrEmpty(exitMissionId))
            CreateRegionMissionMarker(root.transform, exitMissionId,
                new Vector3(0f,.12f,-region.roadLength*.44f), true);
        CreateRegionResident(root.transform, GetResidentName(region.scene),
            new Vector3(18f,1f,region.roadLength*.28f), GetResidentDialogue(region.scene), missionId);
        CreateRegionTraffic(root.transform, region, road, accent);
        CreateRegionPedestrian(root.transform, "Regional Pedestrian A",
            new Vector3(10.5f,1f,region.roadLength*.28f-8f), region.roadLength*.28f);
        CreateRegionPedestrian(root.transform, "Regional Pedestrian B",
            new Vector3(-10.5f,1f,region.roadLength*.28f+8f), region.roadLength*.28f);

        // A deterministic, low-poly roadside set gives every region a distinct silhouette.
        for (int i = 0; i < region.propCount; i++)
        {
            float z = -region.roadLength*.43f + (i/(float)Mathf.Max(1,region.propCount-1))*region.roadLength*.86f;
            int side = (i%2==0) ? -1 : 1;
            float x = side*(22f + (i%4)*8f);
            if (region.scene == "Region_KarthanIndustrial")
            {
                MakePart(root.transform, "Industrial Warehouse", PrimitiveType.Cube,
                    new Vector3(x,3.2f,z), new Vector3(15f,6.4f,12f), i%3==0?accent:concrete, true);
                MakePart(root.transform, "Warehouse Roof Unit", PrimitiveType.Cube,
                    new Vector3(x,6.55f,z), new Vector3(5f,.35f,4f), dark, false);
            }
            else if (region.scene == "Region_MeghavanHills")
            {
                MakePart(root.transform, "Hill Rock Outcrop", PrimitiveType.Sphere,
                    new Vector3(x,2f,z), new Vector3(13f,5f,10f), i%3==0?accent:ground, false);
                MakePart(root.transform, "Plantation Cottage", PrimitiveType.Cube,
                    new Vector3(x+side*7f,1.5f,z+7f), new Vector3(5f,3f,5f), concrete, true);
            }
            else if (region.scene == "Region_ThirumalaCoast")
            {
                MakePart(root.transform, "Coastal Fishing Hut", PrimitiveType.Cube,
                    new Vector3(x,1.5f,z), new Vector3(7f,3f,6f), concrete, true);
                MakePart(root.transform, "Fishing Boat Hull", PrimitiveType.Cube,
                    new Vector3(x+side*7f,.35f,z+5f), new Vector3(3f,.7f,9f), accent, false);
            }
            else if (region.scene == "Region_Nalloor")
            {
                MakePart(root.transform, "Paddy Field Plot", PrimitiveType.Cube,
                    new Vector3(x,.08f,z), new Vector3(17f,.12f,13f), accent, false);
                MakePart(root.transform, "Village House", PrimitiveType.Cube,
                    new Vector3(x+side*10f,1.4f,z+8f), new Vector3(6f,2.8f,5f), concrete, true);
            }
            else
            {
                MakePart(root.transform, "Forest Canopy", PrimitiveType.Sphere,
                    new Vector3(x,5f,z), new Vector3(11f,10f,11f), i%3==0?accent:ground, false);
                MakePart(root.transform, "Forest Tree Trunk", PrimitiveType.Cylinder,
                    new Vector3(x,2f,z), new Vector3(1.1f,4f,1.1f), concrete, false);
            }
        }

        GameObject sunObject = new GameObject("Regional Sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sunObject.transform.rotation = Quaternion.Euler(48f,-32f,0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientLight = new Color(.48f,.48f,.48f);
    }




    private static void CreateRegionTraffic(Transform parent, Region region, Material road, Material paint)
    {
        float half = region.roadLength * .42f;
        CreateTrafficVehicle(parent, region.name + " Northbound Traffic",
            new Vector3(-3.2f,.05f,-half*.45f), paint,
            new[] { new Vector3(-3.2f,.1f,-half), new Vector3(-3.2f,.1f,half) });
        CreateTrafficVehicle(parent, region.name + " Southbound Traffic",
            new Vector3(3.2f,.05f,half*.45f), road,
            new[] { new Vector3(3.2f,.1f,half), new Vector3(3.2f,.1f,-half) });
    }

    private static void CreateTrafficVehicle(Transform parent, string name, Vector3 spawn,
        Material paint, Vector3[] routePoints)
    {
        GameObject vehicle = new GameObject(name);
        vehicle.transform.SetParent(parent, false);
        vehicle.transform.localPosition = spawn;
        Rigidbody body = vehicle.AddComponent<Rigidbody>();
        body.mass = 1050f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        BoxCollider collider = vehicle.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f,.65f,0f);
        collider.size = new Vector3(1.85f,1.25f,4.1f);
        MakePart(vehicle.transform, "Traffic Body", PrimitiveType.Cube,
            new Vector3(0f,.68f,0f), new Vector3(1.85f,.62f,4.1f), paint, false, false);
        MakePart(vehicle.transform, "Traffic Cabin", PrimitiveType.Cube,
            new Vector3(0f,1.2f,-.35f), new Vector3(1.5f,.55f,1.8f), MakeMaterial(new Color(.08f,.1f,.14f)), false, false);
        vehicle.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent agent = vehicle.AddComponent<GtaKeralaTrafficAgent>();
        agent.ConfigureDrivingProfile(7.5f,4.5f,11f);
        agent.SetRoute(CreateWaypointRoute(parent, name + " Route", routePoints));
    }

    private static void CreateRegionPedestrian(Transform parent, string name, Vector3 spawn, float centreZ)
    {
        GameObject pedestrian = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        pedestrian.name = name;
        pedestrian.transform.SetParent(parent, false);
        pedestrian.transform.localPosition = spawn;
        Collider visual = pedestrian.GetComponent<Collider>();
        if (visual) Object.DestroyImmediate(visual);
        CapsuleCollider capsule = pedestrian.AddComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = .28f;
        Rigidbody body = pedestrian.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        GtaKeralaPedestrianWalker walker = pedestrian.AddComponent<GtaKeralaPedestrianWalker>();
        float x = spawn.x;
        walker.SetWaypoints(CreateWaypointRoute(parent, name + " Route", new[]
        {
            new Vector3(x, .1f, centreZ-9f),
            new Vector3(x, .1f, centreZ+9f),
            new Vector3(x, .1f, centreZ-9f)
        }));
    }

    private static Transform[] CreateWaypointRoute(Transform parent, string name, Vector3[] positions)
    {
        GameObject route = new GameObject(name);
        route.transform.SetParent(parent, false);
        Transform[] points = new Transform[positions.Length];
        for (int i=0;i<positions.Length;i++)
        {
            GameObject point = new GameObject("Waypoint " + (i+1));
            point.transform.SetParent(route.transform, false);
            point.transform.localPosition = positions[i];
            points[i] = point.transform;
        }
        return points;
    }


    [MenuItem("Tools/GTA KERALA/World/Validate Region Scene Setup")]
    public static void ValidateRegionSceneSetup()
    {
        string[] required =
        {
            "Assets/Scenes/GTAKerala_Prototype.unity",
            SceneFolder + "/Region_ThirumalaCoast.unity",
            SceneFolder + "/Region_Nalloor.unity",
            SceneFolder + "/Region_KarthanIndustrial.unity",
            SceneFolder + "/Region_MeghavanHills.unity",
            SceneFolder + "/Region_Aranyam.unity"
        };
        var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int errors = 0;
        foreach (string path in required)
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                Debug.LogError("GTA KERALA: Missing generated scene asset: " + path);
                errors++;
            }
            if (!buildScenes.Exists(item => item.path == path && item.enabled))
            {
                Debug.LogError("GTA KERALA: Scene is missing or disabled in Build Settings: " + path);
                errors++;
            }
        }

        if (errors == 0)
        {
            Debug.Log("GTA KERALA: Prototype and all five region scenes are present and enabled in Build Settings.");
            EditorUtility.DisplayDialog("GTA KERALA Region Validation",
                "Prototype scene and all five region scenes are present and enabled in Build Settings. This checks scene setup only; it does not compile or test streaming behaviour.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("GTA KERALA Region Validation",
                errors + " setup issue(s) found. Check the Console and regenerate missing scenes.", "OK");
        }
    }

    private static string GetRegionMissionId(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast": return "thirumala_coast_story";
            case "Region_Nalloor": return "nalloor_paddy_story";
            case "Region_KarthanIndustrial": return "karthan_freight_story";
            case "Region_MeghavanHills": return "meghavan_hills_story";
            default: return "aranyam_ranger_story";
        }
    }

    private static string GetResidentName(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast": return "Harbour Elder - Kunjumon";
            case "Region_Nalloor": return "Cooperative Manager - Sreedevi";
            case "Region_KarthanIndustrial": return "Freight Supervisor - Shafi";
            case "Region_MeghavanHills": return "Plantation Guide - Anjali";
            default: return "Forest Ranger - Dev";
        }
    }

    private static string[] GetResidentDialogue(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast":
                return new[] { "Welcome to Thirumala Coast. The fishing boats return before sunset.",
                    "The lighthouse has guided the local boats for generations.",
                    "The Nalloor road follows the inland route. Watch for the junction signs." };
            case "Region_Nalloor":
                return new[] { "Welcome to Nalloor. These fields support many families.",
                    "The cooperative helps local growers bring their harvest to market.",
                    "The industrial belt is connected by the northern highway." };
            case "Region_KarthanIndustrial":
                return new[] { "This is the Karthan freight belt. Deliveries move through the terminal all day.",
                    "Keep the loading lanes clear and follow the marked access road.",
                    "The hill route begins beyond the northern junction." };
            case "Region_MeghavanHills":
                return new[] { "Welcome to Meghavan. Take the hill road slowly and enjoy the view.",
                    "The plantations are spread across the slopes and valley roads.",
                    "The forest route continues beyond the ridge." };
            default:
                return new[] { "Welcome to Aranyam. This station helps protect the forest region.",
                    "Please stay on marked visitor routes and respect the local wildlife.",
                    "The road back toward Veyrapuram follows the southern connection." };
        }
    }

    private static string GetRegionExitMissionId(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast": return "thirumala_nalloor_gate";
            case "Region_Nalloor": return "nalloor_karthan_gate";
            case "Region_KarthanIndustrial": return "karthan_meghavan_gate";
            case "Region_MeghavanHills": return "meghavan_aranyam_gate";
            default: return "";
        }
    }

    private static void CreateRegionMissionMarker(Transform parent, string missionId,
        Vector3 position, bool completeOnArrival)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Mission Marker - " + missionId;
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = position;
        marker.transform.localScale = new Vector3(2.4f,.12f,2.4f);
        Collider collider = marker.GetComponent<Collider>();
        collider.isTrigger = true;
        Rigidbody body = marker.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        marker.AddComponent<GtaKeralaMissionTrigger>().Configure(missionId, null, completeOnArrival);
    }

    private static void CreateRegionResident(Transform parent, string npcName, Vector3 position, string[] dialogue, string missionId)
    {
        GameObject resident = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        resident.name = npcName;
        resident.transform.SetParent(parent, false);
        resident.transform.localPosition = position;
        Collider visual = resident.GetComponent<Collider>();
        if (visual) Object.DestroyImmediate(visual);
        SphereCollider range = resident.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 3.2f;
        Rigidbody body = resident.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        resident.AddComponent<GtaKeralaNpcInteraction>().Configure(npcName, dialogue, missionId);
    }

    private static string GetNorthRegion(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast": return "Region_Nalloor";
            case "Region_Nalloor": return "Region_KarthanIndustrial";
            case "Region_KarthanIndustrial": return "Region_MeghavanHills";
            case "Region_MeghavanHills": return "Region_Aranyam";
            default: return "Region_ThirumalaCoast";
        }
    }

    private static string GetSouthRegion(string scene)
    {
        switch (scene)
        {
            case "Region_ThirumalaCoast": return "Region_Aranyam";
            case "Region_Nalloor": return "Region_ThirumalaCoast";
            case "Region_KarthanIndustrial": return "Region_Nalloor";
            case "Region_MeghavanHills": return "Region_KarthanIndustrial";
            default: return "Region_MeghavanHills";
        }
    }

    private static float GetRegionLength(string scene)
    {
        switch (scene)
        {
            case "Region_Nalloor":
            case "Region_Aranyam": return 280f;
            case "Region_KarthanIndustrial": return 300f;
            default: return 260f;
        }
    }

    private static void CreatePortal(Transform parent, string portalName, Vector3 position,
        string targetScene, Vector3 targetSpawn)
    {
        GameObject gate = new GameObject(portalName + " -> " + targetScene);
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = position;
        BoxCollider trigger = gate.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(12f, 4f, 5f);
        Rigidbody body = gate.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        gate.AddComponent<GtaKeralaRegionPortal>().Configure(targetScene, targetSpawn);
        MakePart(gate.transform, "Gate Sign", PrimitiveType.Cube, new Vector3(0f,2.5f,0f),
            new Vector3(8f,.65f,.35f), MakeMaterial(new Color(.08f,.28f,.22f)), false, false);
    }

    private static void RegisterRegionScenesInBuildSettings(Region[] regions)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (Region region in regions)
        {
            string path = SceneFolder + "/" + region.scene + ".unity";
            bool exists = scenes.Exists(item => item.path == path);
            if (!exists) scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        string prototypePath = "Assets/Scenes/GTAKerala_Prototype.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(prototypePath) &&
            !scenes.Exists(item => item.path == prototypePath))
            scenes.Insert(0, new EditorBuildSettingsScene(prototypePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Material MakeMaterial(Color color)
    {
        string key = ColorUtility.ToHtmlStringRGBA(color);
        if (MaterialCache.TryGetValue(key, out Material cached) && cached) return cached;

        string path = MaterialFolder + "/RegionMat_" + key + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("GTA KERALA: No compatible shader was found for region materials.");
                return null;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        MaterialCache[key] = material;
        return material;
    }

    private static void MakePart(Transform parent, string name, PrimitiveType type,
        Vector3 position, Vector3 scale, Material material, bool collider, bool markStatic = true)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.isStatic = markStatic;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer) renderer.sharedMaterial = material;
        if (!collider)
        {
            Collider shape = part.GetComponent<Collider>();
            if (shape) Object.DestroyImmediate(shape);
        }
    }
}