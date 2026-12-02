using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GtaKeralaProjectSetup
{
    [MenuItem("Tools/GTA KERALA/Create Prototype Scene")]
    public static void CreatePrototypeScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera camera = Camera.main;
        if (!camera)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
        }
        camera.transform.position = new Vector3(0f, 5f, -8f);
        camera.transform.rotation = Quaternion.Euler(18f, 0f, 0f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Prototype Ground";
        ground.transform.position = new Vector3(0f, -0.12f, 0f);
        ground.transform.localScale = new Vector3(60f, 1f, 60f);

        GameObject cityObject = new GameObject("Veyrapuram City Generator");
        cityObject.AddComponent<VeyrapuramBlockoutBuilder>().Build();

        // Interactive service points positioned at the entrances of the generated city plots.
        CreateServiceLocation("Community Clinic", "Local clinic information and first-aid services.", GtaKeralaServiceType.Information);
        CreateServiceLocation("Malavara Market", "Browse the market stalls and local refreshments.", GtaKeralaServiceType.Market);
        CreateServiceLocation("Veyra Fuels", "Fuel station stop.", GtaKeralaServiceType.Fuel);
        CreateServiceLocation("Veyra Auto Works", "Vehicle workshop stop.", GtaKeralaServiceType.Workshop);

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.9f, -3f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.38f;
        controller.center = Vector3.zero;
        player.AddComponent<GtaKeralaPlayerController>();
        player.AddComponent<GtaKeralaMobileHud>();

        GtaKeralaFollowCamera follow = camera.gameObject.AddComponent<GtaKeralaFollowCamera>();
        follow.target = player.transform;

        GameObject systems = new GameObject("GTA KERALA Game Systems");
        systems.AddComponent<GtaKeralaNavigationHud>();
        systems.AddComponent<GtaKeralaWorldMap>();
        systems.AddComponent<GtaKeralaSettingsMenu>();
        GtaKeralaMissionManager missions = systems.AddComponent<GtaKeralaMissionManager>();
        missions.ConfigureMissionSequence(
            new[] { "veyrapuram_first_visit", "veyrapuram_harbour_visit", "veyrapuram_downtown_visit",
                "malavara_market_visit", "veyra_fuel_stop", "veyra_workshop_check",
                "veyrapuram_coast_gate", "thirumala_coast_story", "thirumala_nalloor_gate",
                "nalloor_paddy_story", "nalloor_karthan_gate", "karthan_freight_story",
                "karthan_meghavan_gate", "meghavan_hills_story", "meghavan_aranyam_gate",
                "aranyam_ranger_story" },
            new[] { "A NEW START", "THE HARBOUR CALL", "CITY CONNECTIONS",
                "MARKET CONNECTION", "KEEP MOVING", "THE CITY GARAGE", "THE COASTAL ROUTE",
                "THE FISHERMAN'S REQUEST", "THE INLAND ROAD", "FIELDS OF NALLOOR",
                "THE INDUSTRIAL ROUTE", "THE FREIGHT CONNECTION", "THE HILL PASS",
                "UP THE HILL ROAD", "THE FOREST ROAD", "FOREST WATCH" },
            new[] { "Reach the Old Town meeting point.", "Visit the Harbour entrance.", "Check in at Downtown square.",
                "Visit the Malavara Market and meet the local traders.", "Stop at Veyra Fuels and check the city route.",
                "Visit Veyra Auto Works to complete the city introduction.",
                "Reach the Thirumala Coast highway gate.", "Meet the harbour elder at the lighthouse.",
                "Follow the northern highway to Nalloor.", "Meet the Nalloor cooperative manager.",
                "Follow the northern highway to Karthan.", "Check in with the Karthan freight supervisor.",
                "Take the mountain road toward Meghavan.", "Meet the Meghavan plantation guide.",
                "Follow the forest road toward Aranyam.", "Visit the Aranyam ranger station." });
        GtaKeralaEnvironmentController environment = systems.AddComponent<GtaKeralaEnvironmentController>();
        systems.AddComponent<GtaKeralaGameManager>();
        systems.AddComponent<GtaKeralaWantedSystem>();
        systems.AddComponent<GtaKeralaPauseMenu>();
        systems.AddComponent<GtaKeralaMobilePerformance>();
        systems.AddComponent<GtaKeralaWorldStreamer>();
        CreateRegionPortal("Thirumala Coast Highway Gate", new Vector3(0f,1f,120f),
            "Region_ThirumalaCoast", new Vector3(0f,1f,109.2f));

        Light sun = RenderSettings.sun;
        if (!sun)
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light candidate in lights)
            {
                if (candidate.type == LightType.Directional)
                {
                    sun = candidate;
                    break;
                }
            }
        }
        if (sun) RenderSettings.sun = sun;

        CreateCar(new Vector3(2f, -0.05f, -1f), "Malavara Starter Car", true);

        GameObject localNpc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        localNpc.name = "Old Town Resident - Ravi";
        localNpc.transform.position = new Vector3(-6f, 1f, 3f);
        Collider npcVisualCollider = localNpc.GetComponent<Collider>();
        if (npcVisualCollider) Object.DestroyImmediate(npcVisualCollider);
        SphereCollider npcRange = localNpc.AddComponent<SphereCollider>();
        npcRange.isTrigger = true;
        npcRange.radius = 3.2f;
        localNpc.AddComponent<GtaKeralaNpcInteraction>();
        CreateResidentNpc("Harbour Worker - Niyas", new Vector3(5f, 1f, 52f), new[]
        {
            "Welcome to Veyrapuram Harbour. The boats leave early in the morning.",
            "The lighthouse marks the old coastal route. Follow the road signs to reach the beach.",
            "The harbour gets busy when the delivery trucks arrive. Keep the junction clear."
        });
        CreateResidentNpc("Downtown Guide - Meera", new Vector3(-52f, 1f, -5f), new[]
        {
            "Welcome to Downtown. This is the business centre of Veyrapuram.",
            "The Civic Plaza is a good landmark if you are exploring the city.",
            "You can use the map button to check your next objective."
        });
        CreateResidentNpc("Market Trader - Basheer", new Vector3(66f, 1f, -25f), new[]
        {
            "Welcome to Malavara Market. Local shops are open through most of the day.",
            "You can buy a snack here and keep it for later.",
            "The fuel station and workshop are marked on your city map."
        });

        GameObject pedestrian = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        pedestrian.name = "Ambient Pedestrian";
        pedestrian.transform.position = new Vector3(-6f, 1f, -8f);
        Object.DestroyImmediate(pedestrian.GetComponent<CapsuleCollider>());
        AddPedestrianCollision(pedestrian);
        GtaKeralaPedestrianWalker walker = pedestrian.AddComponent<GtaKeralaPedestrianWalker>();
        walker.SetWaypoints(CreateRoute("Pedestrian Route", new Vector3[]
        {
            new Vector3(-8f, 0.1f, -8f), new Vector3(-8f, 0.1f, 8f),
            new Vector3(8f, 0.1f, 8f), new Vector3(8f, 0.1f, -8f)
        }));

        // Additional low-cost walkers populate the main pedestrian districts.
        CreatePedestrian("Old Town Shopper", new Vector3(69f, 1f, -18f),
            new Vector3[] { new Vector3(65f, 0.1f, -31f), new Vector3(79f, 0.1f, -31f),
                new Vector3(79f, 0.1f, -17f), new Vector3(65f, 0.1f, -17f) });
        CreatePedestrian("Downtown Commuter", new Vector3(-69f, 1f, -18f),
            new Vector3[] { new Vector3(-79f, 0.1f, -31f), new Vector3(-65f, 0.1f, -31f),
                new Vector3(-65f, 0.1f, -17f), new Vector3(-79f, 0.1f, -17f) });
        CreatePedestrian("Harbour Walker", new Vector3(-69f, 1f, 30f),
            new Vector3[] { new Vector3(-79f, 0.1f, 25f), new Vector3(-65f, 0.1f, 25f),
                new Vector3(-65f, 0.1f, 39f), new Vector3(-79f, 0.1f, 39f) });
        CreatePedestrian("Residential Walker", new Vector3(69f, 1f, 30f),
            new Vector3[] { new Vector3(65f, 0.1f, 25f), new Vector3(79f, 0.1f, 25f),
                new Vector3(79f, 0.1f, 39f), new Vector3(65f, 0.1f, 39f) });

        GameObject trafficCar = CreateCar(new Vector3(-100f, -0.05f, 0f), "Ambient Traffic Car", false);
        GtaKeralaTrafficAgent traffic = trafficCar.AddComponent<GtaKeralaTrafficAgent>();
        traffic.ConfigureDrivingProfile(8f, 5f, 11f);
        traffic.SetRoute(CreateRoute("Traffic Route - Central Avenue", new Vector3[]
        {
            new Vector3(-120f, 0.1f, -1.8f), new Vector3(120f, 0.1f, -1.8f),
            new Vector3(120f, 0.1f, 49.8f), new Vector3(-120f, 0.1f, 49.8f)
        }));

        GameObject taxiCar = CreateCar(new Vector3(110f, -0.05f, -48f), "Veyrapuram Taxi", false);
        SetCarPaint(taxiCar, new Color(0.82f, 0.68f, 0.16f));
        taxiCar.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent taxiTraffic = taxiCar.AddComponent<GtaKeralaTrafficAgent>();
        taxiTraffic.ConfigureDrivingProfile(7f, 4.5f, 11f);
        taxiTraffic.SetRoute(CreateRoute("Traffic Route - Old Town Road", new Vector3[]
        {
            new Vector3(120f, 0.1f, -46.2f), new Vector3(-120f, 0.1f, -46.2f),
            new Vector3(-120f, 0.1f, 1.8f), new Vector3(120f, 0.1f, 1.8f)
        }));

        GameObject deliveryVan = CreateCar(new Vector3(-48f, -0.05f, -110f), "Malavara Delivery Van", false);
        SetCarPaint(deliveryVan, new Color(0.22f, 0.39f, 0.62f));
        deliveryVan.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent vanTraffic = deliveryVan.AddComponent<GtaKeralaTrafficAgent>();
        vanTraffic.ConfigureDrivingProfile(6f, 3.5f, 12f);
        vanTraffic.SetRoute(CreateRoute("Traffic Route - Market Link", new Vector3[]
        {
            new Vector3(-49.8f, 0.1f, -120f), new Vector3(-49.8f, 0.1f, 120f),
            new Vector3(1.8f, 0.1f, 120f), new Vector3(1.8f, 0.1f, -120f)
        }));

        // Distinct Kerala-inspired traffic silhouettes: auto-rickshaw, city bus and motorcycle.
        GameObject autoRickshaw = CreateAutoRickshaw(new Vector3(0f, 0.05f, 105f));
        autoRickshaw.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent rickshawTraffic = autoRickshaw.AddComponent<GtaKeralaTrafficAgent>();
        rickshawTraffic.ConfigureDrivingProfile(6.5f, 4f, 11f);
        rickshawTraffic.SetRoute(CreateRoute("Traffic Route - Coastal Auto", new Vector3[]
        {
            new Vector3(-120f, 0.1f, 94.2f), new Vector3(120f, 0.1f, 94.2f),
            new Vector3(120f, 0.1f, 46.2f), new Vector3(-120f, 0.1f, 46.2f)
        }));

        GameObject cityBus = CreateCityBus(new Vector3(48f, 0.05f, -105f));
        cityBus.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent busTraffic = cityBus.AddComponent<GtaKeralaTrafficAgent>();
        busTraffic.ConfigureDrivingProfile(5f, 2.5f, 13f);
        busTraffic.SetRoute(CreateRoute("Traffic Route - Veyra Transit", new Vector3[]
        {
            new Vector3(46.2f, 0.1f, -120f), new Vector3(46.2f, 0.1f, 120f),
            new Vector3(1.8f, 0.1f, 120f), new Vector3(1.8f, 0.1f, -120f)
        }));

        GameObject motorcycle = CreateMotorcycle(new Vector3(-96f, 0.05f, 0f));
        motorcycle.AddComponent<GtaKeralaVehicle>();
        GtaKeralaTrafficAgent motorcycleTraffic = motorcycle.AddComponent<GtaKeralaTrafficAgent>();
        motorcycleTraffic.ConfigureDrivingProfile(9f, 6f, 10f);
        motorcycleTraffic.SetRoute(CreateRoute("Traffic Route - Market Motorcycle", new Vector3[]
        {
            new Vector3(-97.8f, 0.1f, -120f), new Vector3(-97.8f, 0.1f, 120f),
            new Vector3(-46.2f, 0.1f, 120f), new Vector3(-46.2f, 0.1f, -120f)
        }));

        GameObject checkpoint = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        checkpoint.name = "Old Town Auto Checkpoint";
        checkpoint.transform.position = new Vector3(32f, 0.12f, 0f);
        checkpoint.transform.localScale = new Vector3(3.2f, 0.08f, 3.2f);
        Collider checkpointVisualCollider = checkpoint.GetComponent<Collider>();
        if (checkpointVisualCollider) Object.DestroyImmediate(checkpointVisualCollider);
        SphereCollider checkpointTrigger = checkpoint.AddComponent<SphereCollider>();
        checkpointTrigger.isTrigger = true;
        checkpointTrigger.radius = 2.5f;
        Rigidbody checkpointBody = checkpoint.AddComponent<Rigidbody>();
        checkpointBody.isKinematic = true;
        checkpointBody.useGravity = false;
        checkpoint.AddComponent<GtaKeralaCheckpoint>();

        CreateMissionMarker("Old Town Mission Marker", "veyrapuram_first_visit",
            new Vector3(48f, 0.12f, 0f), missions);
        CreateMissionMarker("Harbour Mission Marker", "veyrapuram_harbour_visit",
            new Vector3(0f, 0.12f, 48f), missions);
        CreateMissionMarker("Downtown Mission Marker", "veyrapuram_downtown_visit",
            new Vector3(-48f, 0.12f, 0f), missions);
        CreateMissionMarker("Malavara Market Mission Marker", "malavara_market_visit",
            new Vector3(72f, 0.12f, -30f), missions);
        CreateMissionMarker("Veyra Fuels Mission Marker", "veyra_fuel_stop",
            new Vector3(-24f, 0.12f, 17f), missions);
        CreateMissionMarker("Veyra Auto Works Mission Marker", "veyra_workshop_check",
            new Vector3(72f, 0.12f, 16f), missions);
        CreateMissionMarker("Thirumala Coast Gate Mission Marker", "veyrapuram_coast_gate",
            new Vector3(0f, 0.12f, 110f), missions);

        GameObject cashPickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cashPickup.name = "Cash Pickup";
        cashPickup.transform.position = new Vector3(0f, 0.8f, 8f);
        cashPickup.transform.localScale = Vector3.one * 0.7f;
        SphereCollider cashCollider = cashPickup.GetComponent<SphereCollider>();
        cashCollider.isTrigger = true;
        cashPickup.AddComponent<GtaKeralaCashPickup>();

        const string folder = "Assets/Scenes";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
        string prototypePath = folder + "/GTAKerala_Prototype.unity";
        EditorSceneManager.SaveScene(scene, prototypePath);
        var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!buildScenes.Exists(item => item.path == prototypePath))
        {
            buildScenes.Insert(0, new EditorBuildSettingsScene(prototypePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("GTA KERALA", "Prototype scene created. Press Play to test movement, vehicles, timed traffic signals, pedestrian avoidance, NPCs, market purchases, fuel, repairs, missions, save/load, day/night and weather. Check the Console for setup issues.", "OK");
    }

    static void CreateRegionPortal(string portalName, Vector3 position, string destinationScene, Vector3 destinationSpawn)
    {
        GameObject portal = new GameObject(portalName);
        portal.transform.position = position;
        BoxCollider trigger = portal.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(12f, 4f, 5f);
        Rigidbody body = portal.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        portal.AddComponent<GtaKeralaRegionPortal>().Configure(destinationScene, destinationSpawn);
    }

    static void CreateMissionMarker(string markerName, string missionId, Vector3 position, GtaKeralaMissionManager manager)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = markerName;
        marker.transform.position = position;
        marker.transform.localScale = new Vector3(2.2f, 0.12f, 2.2f);
        Collider markerCollider = marker.GetComponent<Collider>();
        markerCollider.isTrigger = true;
        Rigidbody body = marker.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        GtaKeralaMissionTrigger trigger = marker.AddComponent<GtaKeralaMissionTrigger>();
        trigger.Configure(missionId, manager);
    }

    static void CreateServiceLocation(string serviceName, string message, GtaKeralaServiceType serviceType)
    {
        Vector3 position;
        switch (serviceName)
        {
            case "Community Clinic": position = new Vector3(-24f, 0.65f, -79f); break;
            case "Malavara Market": position = new Vector3(72f, 0.65f, -30f); break;
            case "Veyra Fuels": position = new Vector3(-24f, 0.65f, 17f); break;
            default: position = new Vector3(72f, 0.65f, 16f); break;
        }

        GameObject service = new GameObject(serviceName + " Interaction Zone");
        service.transform.position = position;
        SphereCollider range = service.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 3.8f;
        Rigidbody body = service.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        service.AddComponent<GtaKeralaServiceLocation>().Configure(serviceName, message, serviceType);
    }

    static GameObject CreateAutoRickshaw(Vector3 position)
    {
        GameObject vehicle = CreateTrafficVehicleRoot("Veyrapuram Auto-Rickshaw", position,
            new Vector3(1.45f, 1.55f, 2.65f), 520f);
        CreatePart(vehicle.transform, "Lower Body", new Vector3(0f, 0.58f, 0f),
            new Vector3(1.35f, 0.62f, 2.25f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Passenger Canopy", new Vector3(0f, 1.48f, -0.05f),
            new Vector3(1.42f, 0.16f, 2.45f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Front Windscreen", new Vector3(0f, 1.08f, 0.91f),
            new Vector3(1.12f, 0.66f, 0.08f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Driver Seat", new Vector3(0f, 0.95f, 0.35f),
            new Vector3(0.62f, 0.2f, 0.48f), PrimitiveType.Cube);
        CreateWheel(vehicle.transform, new Vector3(0f, 0.34f, 1.02f), 0.48f);
        CreateWheel(vehicle.transform, new Vector3(-0.62f, 0.34f, -0.78f), 0.48f);
        CreateWheel(vehicle.transform, new Vector3(0.62f, 0.34f, -0.78f), 0.48f);
        PaintVehicleParts(vehicle, new Color(0.12f, 0.42f, 0.27f));
        return vehicle;
    }

    static GameObject CreateCityBus(Vector3 position)
    {
        GameObject vehicle = CreateTrafficVehicleRoot("Malavara Transit City Bus", position,
            new Vector3(2.55f, 2.55f, 8.8f), 6200f);
        CreatePart(vehicle.transform, "Bus Body", new Vector3(0f, 1.38f, 0f),
            new Vector3(2.45f, 2.35f, 8.5f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Front Windscreen", new Vector3(0f, 2.05f, 4.27f),
            new Vector3(2.05f, 0.88f, 0.06f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Front Bumper", new Vector3(0f, 0.48f, 4.34f),
            new Vector3(2.45f, 0.24f, 0.18f), PrimitiveType.Cube);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
                CreatePart(vehicle.transform, "Passenger Window",
                    new Vector3(side * 1.235f, 2.0f, -3.15f + i * 1.48f),
                    new Vector3(0.045f, 0.72f, 1.18f), PrimitiveType.Cube);
            for (int axle = -1; axle <= 1; axle += 2)
                CreateWheel(vehicle.transform, new Vector3(side * 1.28f, 0.48f, axle * 3.0f), 0.9f);
        }
        CreatePart(vehicle.transform, "Transit Destination Board", new Vector3(0f, 2.67f, 4.3f),
            new Vector3(1.35f, 0.24f, 0.08f), PrimitiveType.Cube);
        PaintVehicleParts(vehicle, new Color(0.78f, 0.22f, 0.12f));
        return vehicle;
    }

    static GameObject CreateMotorcycle(Vector3 position)
    {
        GameObject vehicle = CreateTrafficVehicleRoot("Malavara Commuter Motorcycle", position,
            new Vector3(0.85f, 1.35f, 2.35f), 180f);
        CreateWheel(vehicle.transform, new Vector3(0f, 0.36f, 0.82f), 0.55f);
        CreateWheel(vehicle.transform, new Vector3(0f, 0.36f, -0.82f), 0.55f);
        CreatePart(vehicle.transform, "Motorcycle Frame", new Vector3(0f, 0.72f, 0f),
            new Vector3(0.34f, 0.38f, 1.05f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Fuel Tank", new Vector3(0f, 0.98f, 0.12f),
            new Vector3(0.62f, 0.4f, 0.58f), PrimitiveType.Sphere);
        CreatePart(vehicle.transform, "Seat", new Vector3(0f, 1.12f, -0.48f),
            new Vector3(0.48f, 0.16f, 0.72f), PrimitiveType.Cube);
        CreatePart(vehicle.transform, "Handlebar", new Vector3(0f, 1.2f, 0.72f),
            new Vector3(0.95f, 0.08f, 0.08f), PrimitiveType.Cube);
        PaintVehicleParts(vehicle, new Color(0.12f, 0.22f, 0.58f));
        return vehicle;
    }

    static GameObject CreateTrafficVehicleRoot(string objectName, Vector3 position, Vector3 colliderSize, float mass)
    {
        GameObject vehicle = new GameObject(objectName);
        vehicle.transform.position = position;
        Rigidbody body = vehicle.AddComponent<Rigidbody>();
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        BoxCollider collider = vehicle.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
        collider.size = colliderSize;
        return vehicle;
    }

    static void CreateWheel(Transform parent, Vector3 position, float diameter)
    {
        GameObject wheel = CreatePart(parent, "Wheel", position,
            new Vector3(diameter, diameter, 0.22f), PrimitiveType.Cylinder);
        wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
    }

    static void PaintVehicleParts(GameObject vehicle, Color bodyColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;
        foreach (Transform part in vehicle.transform)
        {
            Renderer renderer = part.GetComponent<Renderer>();
            if (!renderer) continue;
            Material material = new Material(shader);
            material.color = part.name.Contains("Window") || part.name.Contains("Windscreen")
                ? new Color(0.12f, 0.2f, 0.24f) : bodyColor;
            renderer.sharedMaterial = material;
        }
    }

    static void SetCarPaint(GameObject car, Color color)
    {
        Transform body = car.transform.Find("Body");
        if (!body) return;
        Renderer renderer = body.GetComponent<Renderer>();
        if (!renderer) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;
        Material paint = new Material(shader);
        paint.color = color;
        renderer.sharedMaterial = paint;
    }

    static void AddPedestrianCollision(GameObject pedestrian)
    {
        CapsuleCollider capsule = pedestrian.AddComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = 0.28f;
        Rigidbody body = pedestrian.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    static GameObject CreateResidentNpc(string npcName, Vector3 position, string[] dialogue)
    {
        GameObject resident = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        resident.name = npcName;
        resident.transform.position = position;
        Collider visualCollider = resident.GetComponent<Collider>();
        if (visualCollider) Object.DestroyImmediate(visualCollider);
        SphereCollider range = resident.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 3.2f;
        Rigidbody body = resident.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        resident.AddComponent<GtaKeralaNpcInteraction>().Configure(npcName, dialogue);
        return resident;
    }

    static GameObject CreatePedestrian(string pedestrianName, Vector3 spawn, Vector3[] route)
    {
        GameObject pedestrian = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        pedestrian.name = pedestrianName;
        pedestrian.transform.position = spawn;
        Collider visualCollider = pedestrian.GetComponent<Collider>();
        if (visualCollider) Object.DestroyImmediate(visualCollider);
        AddPedestrianCollision(pedestrian);
        GtaKeralaPedestrianWalker walker = pedestrian.AddComponent<GtaKeralaPedestrianWalker>();
        walker.SetWaypoints(CreateRoute(pedestrianName + " Route", route));
        return pedestrian;
    }

    static GameObject CreateCar(Vector3 position, string objectName, bool drivable)
    {
        GameObject car = new GameObject(objectName);
        car.transform.position = position;
        Rigidbody body = car.AddComponent<Rigidbody>();
        body.mass = 1100f;
        BoxCollider box = car.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.7f, 0f);
        box.size = new Vector3(1.9f, 1.2f, 4.1f);
        CreatePart(car.transform, "Body", new Vector3(0f, 0.68f, 0f), new Vector3(1.9f, 0.65f, 4.1f), PrimitiveType.Cube);
        CreatePart(car.transform, "Cabin", new Vector3(0f, 1.28f, -0.35f), new Vector3(1.55f, 0.75f, 1.9f), PrimitiveType.Cube);
        for (int side = -1; side <= 1; side += 2)
        for (int axle = -1; axle <= 1; axle += 2)
        {
            GameObject wheel = CreatePart(car.transform, "Wheel", new Vector3(side * 0.98f, 0.36f, axle * 1.28f),
                new Vector3(0.55f, 0.55f, 0.28f), PrimitiveType.Cylinder);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        if (drivable) car.AddComponent<GtaKeralaVehicle>();
        return car;
    }

    static GameObject CreatePart(Transform parent, string partName, Vector3 localPosition, Vector3 localScale, PrimitiveType type)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Collider collider = part.GetComponent<Collider>();
        if (collider) Object.DestroyImmediate(collider);
        return part;
    }

    static Transform[] CreateRoute(string routeName, Vector3[] positions)
    {
        GameObject root = new GameObject(routeName);
        Transform[] points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject point = new GameObject("Waypoint " + (i + 1));
            point.transform.SetParent(root.transform, false);
            point.transform.position = positions[i];
            points[i] = point.transform;
        }
        return points;
    }

    [MenuItem("Tools/GTA KERALA/Validate Prototype Scene")]
    public static void ValidatePrototypeScene()
    {
        int errors = 0;
        if (!Camera.main) { Debug.LogError("GTA KERALA: Main Camera is missing."); errors++; }
        if (!Object.FindFirstObjectByType<GtaKeralaPlayerController>()) { Debug.LogError("GTA KERALA: Player controller is missing."); errors++; }
        if (!Object.FindFirstObjectByType<GtaKeralaGameManager>()) { Debug.LogError("GTA KERALA: Game manager is missing."); errors++; }
        GtaKeralaMissionManager missionManager = Object.FindFirstObjectByType<GtaKeralaMissionManager>();
        if (!missionManager) { Debug.LogError("GTA KERALA: Mission manager is missing."); errors++; }
        else if (missionManager.MissionCount != 16) { Debug.LogError("GTA KERALA: Expected the sixteen-stage campaign configuration."); errors++; }
        if (!Object.FindFirstObjectByType<GtaKeralaEnvironmentController>()) { Debug.LogError("GTA KERALA: Environment controller is missing."); errors++; }
        if (!Object.FindFirstObjectByType<GtaKeralaWantedSystem>()) { Debug.LogError("GTA KERALA: Wanted system is missing."); errors++; }
        if (!Object.FindFirstObjectByType<GtaKeralaWorldStreamer>()) { Debug.LogError("GTA KERALA: World streamer is missing."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaVehicle>(FindObjectsSortMode.None).Length < 6) { Debug.LogError("GTA KERALA: Expected six player-drivable vehicle types."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaTrafficAgent>(FindObjectsSortMode.None).Length < 6) { Debug.LogError("GTA KERALA: Expected six ambient traffic agents."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaTrafficSignal>(FindObjectsSortMode.None).Length < 9) { Debug.LogError("GTA KERALA: Expected nine timed junction signal controllers."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaServiceLocation>(FindObjectsSortMode.None).Length < 4) { Debug.LogError("GTA KERALA: Expected four interactive service locations."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaPedestrianWalker>(FindObjectsSortMode.None).Length < 5) { Debug.LogError("GTA KERALA: Expected five ambient pedestrian walkers."); errors++; }
        if (Object.FindObjectsByType<GtaKeralaNpcInteraction>(FindObjectsSortMode.None).Length < 4) { Debug.LogError("GTA KERALA: Expected four resident dialogue characters."); errors++; }

        if (errors == 0)
        {
            Debug.Log("GTA KERALA validation passed: core prototype components are present. This does not replace Play Mode or Android testing.");
            EditorUtility.DisplayDialog("GTA KERALA Validation", "Core prototype systems found, including six drivable vehicle types, six traffic agents, nine timed junction signals, the sixteen-stage campaign configuration, four service locations, four resident dialogue characters, the wanted system and the regional world streamer. Now test Play Mode and an Android build.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("GTA KERALA Validation", errors + " issue(s) found. See the Console for details.", "OK");
        }
    }

}