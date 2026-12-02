using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class VeyrapuramBlockoutBuilder : MonoBehaviour
{
    [Header("City grid")]
    [SerializeField, Min(1)] int blocksX = 5;
    [SerializeField, Min(1)] int blocksZ = 5;
    [SerializeField, Min(28f)] float blockSpacing = 48f;
    [SerializeField, Min(6f)] float roadWidth = 10f;
    [SerializeField] int seed = 2026;
    [Header("District look")]
    [SerializeField] bool createStreetLights = true;
    [SerializeField] bool createRoadMarkings = true;

    readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
    readonly List<Material> ownedMaterials = new List<Material>();

    [ContextMenu("Build Veyrapuram Greybox")]
    public void Build()
    {
        ClearGenerated();
        Random.State previousRandomState = Random.state;
        Random.InitState(seed);

        float width = blocksX * blockSpacing + roadWidth;
        float depth = blocksZ * blockSpacing + roadWidth;
        CreatePart("City Ground", PrimitiveType.Cube, new Vector3(0f, -0.55f, 0f),
            new Vector3(width + 40f, 1f, depth + 40f), new Color(0.19f, 0.28f, 0.20f));

        float startX = -((blocksX - 1) * blockSpacing) * 0.5f;
        float startZ = -((blocksZ - 1) * blockSpacing) * 0.5f;

        for (int z = 0; z < blocksZ; z++)
        {
            float roadZ = startZ + z * blockSpacing;
            CreatePart("East West Road " + z, PrimitiveType.Cube, new Vector3(0f, -0.035f, roadZ),
                new Vector3(width, 0.12f, roadWidth), new Color(0.12f, 0.13f, 0.14f));
            if (createRoadMarkings) CreateLaneMarks(true, roadZ, width);
        }

        for (int x = 0; x < blocksX; x++)
        {
            float roadX = startX + x * blockSpacing;
            CreatePart("North South Road " + x, PrimitiveType.Cube, new Vector3(roadX, -0.025f, 0f),
                new Vector3(roadWidth, 0.14f, depth), new Color(0.12f, 0.13f, 0.14f));
            if (createRoadMarkings) CreateLaneMarks(false, roadX, depth);
        }

        CreateRoadInfrastructure(startX, startZ, width, depth);
        CreateTrafficSignalsAndSigns(startX, startZ);

        for (int x = 0; x < blocksX - 1; x++)
        for (int z = 0; z < blocksZ - 1; z++)
        {
            float centerX = startX + (x + 0.5f) * blockSpacing;
            float centerZ = startZ + (z + 0.5f) * blockSpacing;
            CreateBlock(x, z, centerX, centerZ);
        }

        CreateDistrictLandmarks(startX, startZ);
        if (createStreetLights) CreateLights(startX, startZ, width, depth);
        Random.state = previousRandomState;
    }

    void CreateBlock(int x, int z, float centerX, float centerZ)
    {
        float plotSize = blockSpacing - roadWidth - 3f;
        string district = GetDistrictName(x, z);
        Color pavement = new Color(0.38f, 0.39f, 0.37f);
        CreatePart(district + " Pavement " + x + "-" + z, PrimitiveType.Cube,
            new Vector3(centerX, 0.04f, centerZ), new Vector3(plotSize, 0.18f, plotSize), pavement);

        bool landmarkBlock = (x == 0 && z == 0) || (x == 2 && z == 0) ||
            (x == 0 && z == 2) || (x == 2 && z == 2);
        bool serviceBlock = IsServiceBlock(x, z);
        if (serviceBlock)
        {
            CreateDistrictService(x, z, centerX, centerZ);
        }
        int buildingCount = landmarkBlock || serviceBlock ? (landmarkBlock ? 1 : 0) : Random.Range(2, 5);
        for (int i = 0; i < buildingCount; i++)
        {
            float sx = Random.Range(7f, 13f);
            float sz = Random.Range(7f, 13f);
            float height = GetBuildingHeight(district);
            float localX = landmarkBlock ? plotSize * 0.31f :
                Random.Range(-plotSize * 0.28f, plotSize * 0.28f);
            float localZ = landmarkBlock ? plotSize * 0.31f :
                Random.Range(-plotSize * 0.28f, plotSize * 0.28f);
            Color facade = GetFacadeColor(district);
            Vector3 buildingPosition = new Vector3(centerX + localX, 0.18f + height * 0.5f, centerZ + localZ);
            CreatePart(district + " Building " + x + "-" + z + "-" + i, PrimitiveType.Cube,
                buildingPosition, new Vector3(sx, height, sz), facade);

            // Simple projecting shop awnings make the Old Town streets read as a market area.
            if (district == "OLD TOWN" && i % 2 == 0)
                CreatePart("Old Town Shop Awning", PrimitiveType.Cube,
                    new Vector3(buildingPosition.x, 1.9f, buildingPosition.z - sz * 0.52f),
                    new Vector3(sx * 0.9f, 0.35f, 1.4f), new Color(0.65f, 0.22f, 0.16f));
            if (district == "DOWNTOWN" && height > 35f)
                CreatePart("Office Roof Feature", PrimitiveType.Cube,
                    new Vector3(buildingPosition.x, 0.18f + height + 1.2f, buildingPosition.z),
                    new Vector3(sx * 0.45f, 2.4f, sz * 0.45f), new Color(0.2f, 0.28f, 0.32f));
        }

        if (district == "RESIDENTIAL" || district == "OLD TOWN")
            CreateStreetTree(new Vector3(centerX + plotSize * 0.32f, 0f, centerZ + plotSize * 0.3f));
        if (district == "HARBOUR" && !(x == 0 && z == 2))
            CreatePart("Harbour Warehouse", PrimitiveType.Cube,
                new Vector3(centerX, 3.8f, centerZ), new Vector3(13f, 7.5f, 12f),
                new Color(0.42f, 0.48f, 0.48f));
    }

    bool IsServiceBlock(int x, int z)
    {
        return (x == 1 && z == 0) || // civic clinic
            (x == 3 && z == 1) ||    // Old Town market shops
            (x == 1 && z == 2) ||    // fuel station
            (x == 3 && z == 2);      // vehicle workshop
    }

    void CreateDistrictService(int x, int z, float cx, float cz)
    {
        if (x == 1 && z == 0) CreateClinic(cx, cz);
        else if (x == 3 && z == 1) CreateMarketShops(cx, cz);
        else if (x == 1 && z == 2) CreateFuelStation(cx, cz);
        else if (x == 3 && z == 2) CreateVehicleWorkshop(cx, cz);
    }

    void CreateClinic(float x, float z)
    {
        Color cream = new Color(0.82f, 0.82f, 0.72f);
        CreatePart("Veyrapuram Community Clinic", PrimitiveType.Cube,
            new Vector3(x, 4.2f, z), new Vector3(15f, 8f, 13f), cream);
        CreatePart("Clinic Entrance Canopy", PrimitiveType.Cube,
            new Vector3(x, 2.9f, z - 6.8f), new Vector3(6f, 0.35f, 2f),
            new Color(0.16f, 0.42f, 0.58f), false);
        CreatePart("Clinic Medical Cross Vertical", PrimitiveType.Cube,
            new Vector3(x, 7.2f, z - 6.62f), new Vector3(0.55f, 2f, 0.18f),
            new Color(0.78f, 0.12f, 0.12f), false);
        CreatePart("Clinic Medical Cross Horizontal", PrimitiveType.Cube,
            new Vector3(x, 7.2f, z - 6.64f), new Vector3(2f, 0.55f, 0.18f),
            new Color(0.78f, 0.12f, 0.12f), false);
        CreateServiceLabel(new Vector3(x, 5.8f, z - 6.72f), "COMMUNITY CLINIC");
    }

    void CreateMarketShops(float x, float z)
    {
        Color wall = new Color(0.72f, 0.57f, 0.38f);
        Color awning = new Color(0.62f, 0.19f, 0.13f);
        for (int i = 0; i < 3; i++)
        {
            float shopX = x + (i - 1) * 7f;
            CreatePart("Old Town Shop Unit", PrimitiveType.Cube,
                new Vector3(shopX, 3.2f, z), new Vector3(6.4f, 6.2f, 9f), wall);
            CreatePart("Old Town Shop Awning Detail", PrimitiveType.Cube,
                new Vector3(shopX, 2.2f, z - 4.8f), new Vector3(5.8f, 0.45f, 1.1f), awning, false);
            CreatePart("Old Town Shopfront Window", PrimitiveType.Cube,
                new Vector3(shopX, 1.55f, z - 4.58f), new Vector3(3.7f, 1.6f, 0.12f),
                new Color(0.25f, 0.48f, 0.52f), false);
        }
        CreateServiceLabel(new Vector3(x, 5.6f, z - 4.65f), "MALAVARA MARKET");
    }

    void CreateFuelStation(float x, float z)
    {
        Color canopy = new Color(0.08f, 0.32f, 0.29f);
        CreatePart("Veyra Fuels Forecourt", PrimitiveType.Cube,
            new Vector3(x, 0.18f, z), new Vector3(25f, 0.22f, 20f),
            new Color(0.43f, 0.45f, 0.42f), false);
        CreatePart("Veyra Fuels Canopy", PrimitiveType.Cube,
            new Vector3(x, 5.4f, z), new Vector3(21f, 0.65f, 13f), canopy);
        for (int side = -1; side <= 1; side += 2)
        for (int row = -1; row <= 1; row += 2)
            CreatePart("Fuel Canopy Support", PrimitiveType.Cylinder,
                new Vector3(x + side * 9f, 2.7f, z + row * 5f),
                new Vector3(0.28f, 2.7f, 0.28f), new Color(0.72f, 0.73f, 0.68f), false);
        for (int i = -1; i <= 1; i++)
        {
            float pumpX = x + i * 6f;
            CreatePart("Fuel Pump Base", PrimitiveType.Cube,
                new Vector3(pumpX, 0.85f, z), new Vector3(1.25f, 1.7f, 1.15f),
                new Color(0.82f, 0.83f, 0.78f), false);
            CreatePart("Fuel Pump Display", PrimitiveType.Cube,
                new Vector3(pumpX, 1.35f, z - 0.61f), new Vector3(0.72f, 0.42f, 0.06f),
                new Color(0.08f, 0.13f, 0.15f), false);
        }
        CreateServiceLabel(new Vector3(x, 6.15f, z - 6.65f), "VEYRA FUELS");
    }

    void CreateVehicleWorkshop(float x, float z)
    {
        Color wall = new Color(0.48f, 0.53f, 0.55f);
        CreatePart("Veyrapuram Auto Workshop", PrimitiveType.Cube,
            new Vector3(x, 3.8f, z), new Vector3(17f, 7.5f, 14f), wall);
        for (int i = -1; i <= 1; i++)
        {
            CreatePart("Workshop Roller Door", PrimitiveType.Cube,
                new Vector3(x + i * 5f, 2.1f, z - 7.08f), new Vector3(4.2f, 4.1f, 0.16f),
                new Color(0.19f, 0.24f, 0.27f), false);
            CreatePart("Workshop Door Highlight", PrimitiveType.Cube,
                new Vector3(x + i * 5f, 4.15f, z - 7.18f), new Vector3(4.2f, 0.12f, 0.08f),
                new Color(0.82f, 0.62f, 0.2f), false);
        }
        CreateServiceLabel(new Vector3(x, 6.4f, z - 7.25f), "VEYRA AUTO WORKS");
    }

    void CreateServiceLabel(Vector3 position, string value)
    {
        GameObject labelObject = new GameObject("District Service Sign - " + value);
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = position;
        labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.text = value;
        label.fontSize = 36;
        label.characterSize = 0.065f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
    }

    string GetDistrictName(int x, int z)
    {
        if (x == 0 && z >= 2) return "HARBOUR";
        if (x >= 2 && z <= 1) return "OLD TOWN";
        if (x <= 1 && z <= 1) return "DOWNTOWN";
        if (x >= 2 && z >= 2) return "RESIDENTIAL";
        return "INDUSTRIAL";
    }

    float GetBuildingHeight(string district)
    {
        switch (district)
        {
            case "DOWNTOWN": return Random.Range(28f, 58f);
            case "OLD TOWN": return Random.Range(6f, 15f);
            case "HARBOUR": return Random.Range(8f, 20f);
            case "RESIDENTIAL": return Random.Range(7f, 23f);
            default: return Random.Range(10f, 28f);
        }
    }

    Color GetFacadeColor(string district)
    {
        switch (district)
        {
            case "DOWNTOWN":
                return new Color(Random.Range(0.32f, 0.48f), Random.Range(0.4f, 0.58f), Random.Range(0.48f, 0.68f));
            case "OLD TOWN":
                return new Color(Random.Range(0.62f, 0.78f), Random.Range(0.48f, 0.65f), Random.Range(0.32f, 0.48f));
            case "HARBOUR":
                return new Color(Random.Range(0.42f, 0.58f), Random.Range(0.52f, 0.66f), Random.Range(0.58f, 0.7f));
            case "RESIDENTIAL":
                return new Color(Random.Range(0.48f, 0.68f), Random.Range(0.58f, 0.75f), Random.Range(0.48f, 0.64f));
            default:
                return new Color(Random.Range(0.38f, 0.55f), Random.Range(0.4f, 0.5f), Random.Range(0.4f, 0.48f));
        }
    }

    void CreateStreetTree(Vector3 position)
    {
        CreatePart("Tropical Tree Trunk", PrimitiveType.Cylinder, position + Vector3.up * 2f,
            new Vector3(0.35f, 2f, 0.35f), new Color(0.3f, 0.2f, 0.12f));
        CreatePart("Tropical Tree Canopy", PrimitiveType.Sphere, position + Vector3.up * 4.2f,
            new Vector3(3.1f, 2.5f, 3.1f), new Color(0.12f, 0.34f, 0.18f), false);
    }

    void CreateRoadInfrastructure(float startX, float startZ, float width, float depth)
    {
        Color sidewalk = new Color(0.48f, 0.48f, 0.44f);
        Color curb = new Color(0.68f, 0.66f, 0.59f);
        Color roadEdge = new Color(0.78f, 0.76f, 0.65f);

        // Continuous footpaths and raised kerbs on both sides of every road.
        for (int z = 0; z < blocksZ; z++)
        {
            float roadZ = startZ + z * blockSpacing;
            for (int side = -1; side <= 1; side += 2)
            {
                float sideZ = roadZ + side * (roadWidth * 0.5f + 1.35f);
                CreatePart("East West Sidewalk", PrimitiveType.Cube,
                    new Vector3(0f, 0.015f, sideZ), new Vector3(width, 0.16f, 2.2f), sidewalk);
                CreatePart("East West Kerb", PrimitiveType.Cube,
                    new Vector3(0f, 0.11f, roadZ + side * (roadWidth * 0.5f + 0.12f)),
                    new Vector3(width, 0.22f, 0.24f), curb);
                CreatePart("East West Road Edge Line", PrimitiveType.Cube,
                    new Vector3(0f, 0.045f, roadZ + side * (roadWidth * 0.5f - 0.55f)),
                    new Vector3(width, 0.025f, 0.12f), roadEdge, false);
            }
        }

        for (int x = 0; x < blocksX; x++)
        {
            float roadX = startX + x * blockSpacing;
            for (int side = -1; side <= 1; side += 2)
            {
                float sideX = roadX + side * (roadWidth * 0.5f + 1.35f);
                CreatePart("North South Sidewalk", PrimitiveType.Cube,
                    new Vector3(sideX, 0.015f, 0f), new Vector3(2.2f, 0.16f, depth), sidewalk);
                CreatePart("North South Kerb", PrimitiveType.Cube,
                    new Vector3(roadX + side * (roadWidth * 0.5f + 0.12f), 0.11f, 0f),
                    new Vector3(0.24f, 0.22f, depth), curb);
                CreatePart("North South Road Edge Line", PrimitiveType.Cube,
                    new Vector3(roadX + side * (roadWidth * 0.5f - 0.55f), 0.055f, 0f),
                    new Vector3(0.12f, 0.025f, depth), roadEdge, false);
            }
        }

        // Zebra crossings at each major junction.
        for (int x = 0; x < blocksX; x++)
        for (int z = 0; z < blocksZ; z++)
        {
            float roadX = startX + x * blockSpacing;
            float roadZ = startZ + z * blockSpacing;
            CreateCrosswalk(new Vector3(roadX, 0.06f, roadZ), true);
            CreateCrosswalk(new Vector3(roadX, 0.06f, roadZ), false);
        }

        // Two simple, low-cost bus shelters on the main east-west corridor.
        if (blocksX >= 3 && blocksZ >= 3)
        {
            float mainRoadZ = startZ + (blocksZ / 2) * blockSpacing;
            CreateBusStop(new Vector3(-blockSpacing * 0.5f, 0f,
                mainRoadZ + roadWidth * 0.5f + 1.45f), "VEYRA CENTRAL");
            CreateBusStop(new Vector3(blockSpacing * 0.5f, 0f,
                mainRoadZ - roadWidth * 0.5f - 1.45f), "OLD TOWN LINK");
        }
    }

    void CreateTrafficSignalsAndSigns(float startX, float startZ)
    {
        Color pole = new Color(0.12f, 0.14f, 0.15f);
        Color red = new Color(0.82f, 0.12f, 0.1f);
        Color amber = new Color(0.95f, 0.58f, 0.08f);
        Color green = new Color(0.12f, 0.62f, 0.24f);

        // Timed signals at the central junctions. Horizontal and vertical traffic
        // receive separate phases; traffic agents read the same controller state.
        for (int x = 1; x < blocksX - 1; x++)
        for (int z = 1; z < blocksZ - 1; z++)
        {
            float roadX = startX + x * blockSpacing;
            float roadZ = startZ + z * blockSpacing;
            GameObject signalRoot = new GameObject("Timed Traffic Signal - " + x + "-" + z);
            signalRoot.transform.SetParent(transform, false);
            signalRoot.transform.localPosition = new Vector3(roadX, 0f, roadZ);

            Renderer[] hRed = new Renderer[2];
            Renderer[] hAmber = new Renderer[2];
            Renderer[] hGreen = new Renderer[2];
            Renderer[] vRed = new Renderer[2];
            Renderer[] vAmber = new Renderer[2];
            Renderer[] vGreen = new Renderer[2];

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 horizontalPole = new Vector3(0f, 0f,
                    side * (roadWidth * 0.5f + 0.65f));
                CreatePart("Traffic Signal Pole", PrimitiveType.Cylinder,
                    new Vector3(roadX, 2.25f, roadZ) + horizontalPole,
                    new Vector3(0.12f, 2.25f, 0.12f), pole, false);
                CreatePart("Traffic Signal Housing", PrimitiveType.Cube,
                    new Vector3(roadX, 4.55f, roadZ) + horizontalPole,
                    new Vector3(0.52f, 1.45f, 0.34f), pole, false);
                int index = side < 0 ? 0 : 1;
                hRed[index] = CreateSignalLamp("Horizontal Red", new Vector3(roadX, 5.05f, roadZ) + horizontalPole + new Vector3(0f, 0f, -0.19f), red);
                hAmber[index] = CreateSignalLamp("Horizontal Amber", new Vector3(roadX, 4.55f, roadZ) + horizontalPole + new Vector3(0f, 0f, -0.19f), amber);
                hGreen[index] = CreateSignalLamp("Horizontal Green", new Vector3(roadX, 4.05f, roadZ) + horizontalPole + new Vector3(0f, 0f, -0.19f), green);

                Vector3 verticalPole = new Vector3(side * (roadWidth * 0.5f + 0.65f), 0f,
                    0f);
                CreatePart("Traffic Signal Pole", PrimitiveType.Cylinder,
                    new Vector3(roadX, 2.25f, roadZ) + verticalPole,
                    new Vector3(0.12f, 2.25f, 0.12f), pole, false);
                CreatePart("Traffic Signal Housing", PrimitiveType.Cube,
                    new Vector3(roadX, 4.55f, roadZ) + verticalPole,
                    new Vector3(0.52f, 1.45f, 0.34f), pole, false);
                vRed[index] = CreateSignalLamp("Vertical Red", new Vector3(roadX, 5.05f, roadZ) + verticalPole + new Vector3(0f, 0f, -0.19f), red);
                vAmber[index] = CreateSignalLamp("Vertical Amber", new Vector3(roadX, 4.55f, roadZ) + verticalPole + new Vector3(0f, 0f, -0.19f), amber);
                vGreen[index] = CreateSignalLamp("Vertical Green", new Vector3(roadX, 4.05f, roadZ) + verticalPole + new Vector3(0f, 0f, -0.19f), green);
            }

            GtaKeralaTrafficSignal controller = signalRoot.AddComponent<GtaKeralaTrafficSignal>();
            controller.Configure(Vector3.right, hRed, hAmber, hGreen, vRed, vAmber, vGreen,
                (x * 3f + z * 5f) % 12f);

            CreateStopLine(new Vector3(roadX, 0.065f, roadZ - roadWidth * 0.5f + 1.15f), true);
            CreateStopLine(new Vector3(roadX - roadWidth * 0.5f + 1.15f, 0.065f, roadZ), false);
        }

        CreateRoadSign(new Vector3(startX - 2f, 0f, 0f), "DOWNTOWN", "OLD TOWN");
        CreateRoadSign(new Vector3(-startX + 2f, 0f, 0f), "HARBOUR", "VEYRA CENTRAL");
    }

    Renderer CreateSignalLamp(string lampName, Vector3 localPosition, Color color)
    {
        GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lamp.name = lampName;
        lamp.transform.SetParent(transform, false);
        lamp.transform.localPosition = localPosition;
        lamp.transform.localScale = Vector3.one * 0.27f;
        Collider collider = lamp.GetComponent<Collider>();
        if (collider)
        {
            if (Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider);
        }

        int key = color.GetHashCode();
        if (!materials.TryGetValue(key, out Material material))
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                material = new Material(shader) { color = color };
                materials[key] = material;
                ownedMaterials.Add(material);
            }
        }
        Renderer lampRenderer = lamp.GetComponent<Renderer>();
        if (material) lampRenderer.sharedMaterial = material;
        return lampRenderer;
    }

    void CreateStopLine(Vector3 position, bool horizontal)
    {
        Vector3 scale = horizontal
            ? new Vector3(roadWidth * 0.72f, 0.035f, 0.22f)
            : new Vector3(0.22f, 0.035f, roadWidth * 0.72f);
        CreatePart("Junction Stop Line", PrimitiveType.Cube, position, scale,
            new Color(0.9f, 0.89f, 0.82f), false);
    }

    void CreateRoadSign(Vector3 position, string upperText, string lowerText)
    {
        Color signGreen = new Color(0.08f, 0.32f, 0.22f);
        CreatePart("Road Sign Post", PrimitiveType.Cylinder,
            position + Vector3.up * 1.8f, new Vector3(0.1f, 1.8f, 0.1f), new Color(0.18f, 0.19f, 0.18f), false);
        CreatePart("Road Direction Sign", PrimitiveType.Cube,
            position + new Vector3(0f, 3.35f, 0f), new Vector3(4.4f, 1.25f, 0.18f), signGreen, false);
        CreateSignText(position + new Vector3(0f, 3.55f, -0.105f), upperText + "  →");
        CreateSignText(position + new Vector3(0f, 3.05f, -0.105f), lowerText + "  ↑");
    }

    void CreateSignText(Vector3 position, string value)
    {
        GameObject textObject = new GameObject("Road Sign Text - " + value);
        textObject.transform.SetParent(transform, false);
        textObject.transform.localPosition = position;
        textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh label = textObject.AddComponent<TextMesh>();
        label.text = value;
        label.fontSize = 42;
        label.characterSize = 0.075f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
    }

    void CreateDistrictLandmarks(float startX, float startZ)
    {
        float downtownX = startX + blockSpacing * 0.5f;
        float downtownZ = startZ + blockSpacing * 0.5f;
        CreatePart("Veyrapuram Civic Plaza", PrimitiveType.Cylinder,
            new Vector3(downtownX, 0.12f, downtownZ), new Vector3(8f, 0.12f, 8f),
            new Color(0.62f, 0.62f, 0.56f));
        CreatePart("Civic Plaza Clock Tower", PrimitiveType.Cube,
            new Vector3(downtownX, 9f, downtownZ), new Vector3(3.2f, 18f, 3.2f),
            new Color(0.72f, 0.69f, 0.58f));
        CreatePart("Civic Tower Clock Face", PrimitiveType.Cylinder,
            new Vector3(downtownX, 15.5f, downtownZ - 1.72f),
            new Vector3(1.45f, 0.12f, 1.45f), new Color(0.9f, 0.86f, 0.68f), false);

        float oldTownX = startX + blockSpacing * 2.5f;
        float oldTownZ = startZ + blockSpacing * 0.5f;
        CreatePart("Old Town Market Gateway", PrimitiveType.Cube,
            new Vector3(oldTownX, 3.2f, oldTownZ), new Vector3(12f, 0.7f, 1.1f),
            new Color(0.58f, 0.27f, 0.16f));
        for (int side = -1; side <= 1; side += 2)
            CreatePart("Market Gateway Pillar", PrimitiveType.Cube,
                new Vector3(oldTownX + side * 5.2f, 1.7f, oldTownZ),
                new Vector3(1f, 3.4f, 1f), new Color(0.7f, 0.57f, 0.39f));

        float harbourX = startX + blockSpacing * 0.5f;
        float harbourZ = startZ + blockSpacing * 2.5f;
        CreatePart("Harbour Beacon Tower", PrimitiveType.Cylinder,
            new Vector3(harbourX, 7f, harbourZ), new Vector3(1.15f, 7f, 1.15f),
            new Color(0.82f, 0.82f, 0.72f));
        CreatePart("Harbour Beacon Cap", PrimitiveType.Cylinder,
            new Vector3(harbourX, 14.2f, harbourZ), new Vector3(1.55f, 0.45f, 1.55f),
            new Color(0.72f, 0.22f, 0.15f));

        float residentialX = startX + blockSpacing * 2.5f;
        float residentialZ = startZ + blockSpacing * 2.5f;
        CreatePart("Residential Green Park", PrimitiveType.Cylinder,
            new Vector3(residentialX, 0.1f, residentialZ), new Vector3(10f, 0.1f, 10f),
            new Color(0.18f, 0.38f, 0.2f));
        CreateStreetTree(new Vector3(residentialX - 3f, 0f, residentialZ));
        CreateStreetTree(new Vector3(residentialX + 3f, 0f, residentialZ));
    }

    void CreateCrosswalk(Vector3 center, bool horizontalRoad)
    {
        Color paint = new Color(0.88f, 0.87f, 0.78f);
        for (int i = -3; i <= 3; i++)
        {
            Vector3 position = horizontalRoad
                ? center + new Vector3(i * 1.25f, 0f, 0f)
                : center + new Vector3(0f, 0f, i * 1.25f);
            Vector3 scale = horizontalRoad
                ? new Vector3(0.72f, 0.035f, roadWidth * 0.68f)
                : new Vector3(roadWidth * 0.68f, 0.035f, 0.72f);
            CreatePart("Zebra Crossing Stripe", PrimitiveType.Cube, position, scale, paint, false);
        }
    }

    void CreateBusStop(Vector3 position, string stopName)
    {
        Color metal = new Color(0.18f, 0.24f, 0.27f);
        Color roof = new Color(0.16f, 0.34f, 0.38f);
        Color glass = new Color(0.36f, 0.57f, 0.61f);
        CreatePart("Bus Shelter Bench", PrimitiveType.Cube, position + new Vector3(0f, 0.55f, 0f),
            new Vector3(2.8f, 0.18f, 0.55f), new Color(0.34f, 0.25f, 0.16f));
        CreatePart("Bus Shelter Roof", PrimitiveType.Cube, position + new Vector3(0f, 2.65f, 0f),
            new Vector3(3.8f, 0.22f, 2.1f), roof);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePart("Bus Shelter Support", PrimitiveType.Cylinder,
                position + new Vector3(side * 1.65f, 1.35f, 0f),
                new Vector3(0.09f, 1.35f, 0.09f), metal, false);
            CreatePart("Bus Shelter Glass Panel", PrimitiveType.Cube,
                position + new Vector3(side * 1.45f, 1.45f, -0.72f),
                new Vector3(0.12f, 1.8f, 0.9f), glass, false);
        }
        CreatePart("Bus Stop Sign Post", PrimitiveType.Cylinder,
            position + new Vector3(2.35f, 1.25f, 0.25f),
            new Vector3(0.08f, 1.25f, 0.08f), metal, false);
        CreatePart("Bus Stop Sign Board", PrimitiveType.Cube,
            position + new Vector3(2.35f, 2.55f, 0.25f),
            new Vector3(0.9f, 0.9f, 0.12f), roof, false);
        CreatePart("Bus Stop Name Plate", PrimitiveType.Cube,
            position + new Vector3(0f, 2.95f, -0.94f),
            new Vector3(2.8f, 0.42f, 0.12f), new Color(0.86f, 0.78f, 0.48f), false);
        GameObject labelObject = new GameObject("Bus Stop Label - " + stopName);
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = position + new Vector3(0f, 2.95f, -1.02f);
        labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.text = stopName;
        label.fontSize = 42;
        label.characterSize = 0.075f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = new Color(0.12f, 0.16f, 0.17f);
    }

    void CreateLaneMarks(bool horizontal, float roadCenter, float length)
    {
        int marks = Mathf.FloorToInt(length / 12f);
        for (int i = 0; i < marks; i++)
        {
            float along = -length * 0.5f + 6f + i * 12f;
            Vector3 position = horizontal ? new Vector3(along, 0.04f, roadCenter) : new Vector3(roadCenter, 0.04f, along);
            Vector3 scale = horizontal ? new Vector3(4f, 0.025f, 0.16f) : new Vector3(0.16f, 0.025f, 4f);
            CreatePart("Lane Mark", PrimitiveType.Cube, position, scale, new Color(0.85f, 0.82f, 0.62f), false);
        }
    }

    void CreateLights(float startX, float startZ, float width, float depth)
    {
        for (int x = 0; x < blocksX; x++)
        for (int z = 0; z < blocksZ; z++)
        {
            float px = startX + x * blockSpacing + roadWidth * 0.7f;
            float pz = startZ + z * blockSpacing + roadWidth * 0.7f;
            CreatePart("Street Light Pole", PrimitiveType.Cylinder, new Vector3(px, 2.4f, pz),
                new Vector3(0.12f, 2.4f, 0.12f), new Color(0.12f, 0.13f, 0.14f), false);
            CreatePart("Street Light Head", PrimitiveType.Cube, new Vector3(px + 0.35f, 4.75f, pz),
                new Vector3(0.8f, 0.12f, 0.28f), new Color(0.86f, 0.79f, 0.55f), false);
        }
    }

    void CreatePart(string objectName, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color, bool keepCollider = true)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = objectName;
        item.transform.SetParent(transform, false);
        item.transform.localPosition = localPosition;
        item.transform.localScale = scale;
        item.isStatic = true;
        if (!keepCollider)
        {
            Collider generatedCollider = item.GetComponent<Collider>();
            if (generatedCollider)
            {
                if (Application.isPlaying) Destroy(generatedCollider);
                else DestroyImmediate(generatedCollider);
            }
        }
        int key = color.GetHashCode();
        if (!materials.TryGetValue(key, out Material material))
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                material = new Material(shader) { color = color };
                materials[key] = material;
                ownedMaterials.Add(material);
            }
        }
        if (material) item.GetComponent<Renderer>().sharedMaterial = material;
    }

    void ClearGenerated()
    {
        for (int i = ownedMaterials.Count - 1; i >= 0; i--)
        {
            Material material = ownedMaterials[i];
            if (!material) continue;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
        ownedMaterials.Clear();
        materials.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
    }
}
