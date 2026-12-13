#if UNITY_EDITOR
using System.Collections.Generic;
using Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only tool that turns the greybox sandbox into a night-time neon city:
/// road grid with lane markings, lit towers, street lamps, trees, parked cars, fog and bloom.
/// Menu: Tools ▸ Prototype ▸ Build Neon City (run "Build Greybox Sandbox" first).
/// </summary>
public static class PrototypeCityBuilder
{
    private const string RootFolder = "Assets/Prototype";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string TextureFolder = RootFolder + "/Textures";
    private const string SceneFolder = RootFolder + "/Scenes";
    private const string ScenePath = SceneFolder + "/NeonCity.unity";
    private const string ProfilePath = RootFolder + "/NeonPostFX.asset";
    private const string CarModelRoot = "Assets/Models/Kenney/Cars/";

    // Layout lives in CityGrid so traffic and pedestrians use exactly the same numbers.
    private const float Pitch = CityGrid.Pitch;          // distance between road centre lines
    private const float BlockSize = CityGrid.BlockSize;  // city block (sidewalk + lots)
    private const float RoadWidth = CityGrid.RoadWidth;
    private const int Half = CityGrid.Half;              // roads at -3..3, blocks between them (6 x 6)
    private const float SlabTop = CityGrid.SidewalkHeight;

    private static readonly Color[] NeonColors =
    {
        new Color(0.10f, 0.90f, 1.00f),
        new Color(1.00f, 0.15f, 0.70f),
        new Color(1.00f, 0.65f, 0.15f),
        new Color(0.60f, 0.30f, 1.00f),
        new Color(0.60f, 0.85f, 1.00f),
    };

    private static readonly string[] CarFiles =
    {
        "sedan", "sedanSports", "hatchbackSports", "suv", "suvLuxury", "taxi", "van",
        "delivery", "police", "ambulance", "raceFuture", "truck", "firetruck", "garbageTruck",
    };

    private static System.Random rng;
    private static Material asphalt, concrete, grass, bark, canopyTeal, canopyPink, pole, lampWarm, lampCyan, beacon, roadMarks;
    private static Material[] facades;
    private static Material[] neons;
    private static Mesh roadMesh;
    private static int objectCount;

    [MenuItem("Tools/Prototype/Build Neon City")]
    public static void BuildCity()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build Neon City", "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }
        GameObject player = GameObject.Find("Player");
        if (!player)
        {
            EditorUtility.DisplayDialog("Build Neon City", "No Player found in the open scene.\nRun Tools > Prototype > Build Greybox Sandbox first, then run this again.", "OK");
            return;
        }

        try
        {
            rng = new System.Random(2087);
            objectCount = 0;
            EditorUtility.DisplayProgressBar("Neon City", "Preparing materials", 0.05f);
            EnsureFolder("Assets", "Prototype");
            EnsureFolder(RootFolder, "Materials");
            EnsureFolder(RootFolder, "Textures");
            EnsureFolder(RootFolder, "Scenes");
            CreateMaterials();

            DestroyByName("City");
            DestroyByName("Ground 200x200");
            DestroyByName("Obstacles");
            DestroyByName("Neon PostFX");

            GameObject root = new GameObject("City");
            Transform roads = NewGroup(root.transform, "Roads");
            Transform blocks = NewGroup(root.transform, "Blocks");
            Transform lots = NewGroup(root.transform, "Buildings");
            Transform lamps = NewGroup(root.transform, "Street Lamps");
            Transform trees = NewGroup(root.transform, "Trees");
            Transform cars = NewGroup(root.transform, "Parked Cars");

            EditorUtility.DisplayProgressBar("Neon City", "Ground and roads", 0.15f);
            BuildGround(root.transform);
            BuildRoads(roads);

            EditorUtility.DisplayProgressBar("Neon City", "Blocks, towers, trees", 0.3f);
            for (int bx = -Half; bx < Half; bx++)
            {
                for (int bz = -Half; bz < Half; bz++)
                {
                    float cx = (bx + 0.5f) * Pitch;
                    float cz = (bz + 0.5f) * Pitch;
                    BuildBlock(blocks, lots, lamps, trees, cx, cz);
                }
                EditorUtility.DisplayProgressBar("Neon City", "Blocks, towers, trees", 0.3f + 0.4f * (bx + Half + 1) / (2f * Half));
            }

            EditorUtility.DisplayProgressBar("Neon City", "Parked cars", 0.75f);
            BuildParkedCars(cars);

            SetStaticRecursive(root.transform);

            EditorUtility.DisplayProgressBar("Neon City", "Night lighting and bloom", 0.9f);
            SetupNightLook();
            PlaceTestCar();

            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            Debug.Log("Prototype: Neon City built (" + objectCount + " objects) and saved to " + ScenePath + ". Press Play.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // ---------- Materials & textures ----------

    private static void CreateMaterials()
    {
        asphalt = MakeLit("City_Asphalt", new Color(0.045f, 0.045f, 0.06f), Color.black, 0.35f, null, null);
        concrete = MakeLit("City_Concrete", new Color(0.17f, 0.18f, 0.22f), Color.black, 0.25f, null, null);
        grass = MakeLit("City_Grass", new Color(0.03f, 0.12f, 0.09f), new Color(0f, 0.05f, 0.035f), 0.1f, null, null);
        bark = MakeLit("City_Bark", new Color(0.12f, 0.07f, 0.1f), Color.black, 0.1f, null, null);
        canopyTeal = MakeLit("City_CanopyTeal", new Color(0.04f, 0.22f, 0.2f), new Color(0f, 0.35f, 0.3f), 0.2f, null, null);
        canopyPink = MakeLit("City_CanopyPink", new Color(0.3f, 0.06f, 0.2f), new Color(0.5f, 0.07f, 0.3f), 0.2f, null, null);
        pole = MakeLit("City_Pole", new Color(0.1f, 0.1f, 0.13f), Color.black, 0.5f, null, null);
        lampWarm = MakeLit("City_LampWarm", new Color(0.05f, 0.05f, 0.05f), new Color(1f, 0.72f, 0.4f) * 4f, 0.2f, null, null);
        lampCyan = MakeLit("City_LampCyan", new Color(0.05f, 0.05f, 0.05f), new Color(0.3f, 0.9f, 1f) * 4f, 0.2f, null, null);
        beacon = MakeLit("City_Beacon", new Color(0.05f, 0.0f, 0.0f), new Color(1f, 0.1f, 0.1f) * 5f, 0.2f, null, null);

        Texture2D roadTex = MakeRoadTexture();
        roadMarks = MakeLit("City_RoadMarks", Color.white, Color.black, 0.3f, roadTex, null);

        facades = new Material[NeonColors.Length];
        neons = new Material[NeonColors.Length];
        for (int i = 0; i < NeonColors.Length; i++)
        {
            Texture2D albedo = MakeFacadeTexture("Facade" + i + "_Albedo", NeonColors[i], 100 + i, false);
            Texture2D emission = MakeFacadeTexture("Facade" + i + "_Emission", NeonColors[i], 100 + i, true);
            facades[i] = MakeLit("City_Facade" + i, Color.white, Color.white * 2.2f, 0.5f, albedo, emission);
            neons[i] = MakeLit("City_Neon" + i, new Color(0.03f, 0.03f, 0.03f), NeonColors[i] * 3.5f, 0.2f, null, null);
        }
    }

    private static Material MakeLit(string name, Color baseColor, Color emission, float smoothness, Texture2D baseMap, Texture2D emissionMap)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
        if (m.HasProperty("_Color")) m.SetColor("_Color", baseColor);
        if (baseMap)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", baseMap);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", baseMap);
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);
        if (emission.maxColorComponent > 0.001f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            if (emissionMap) m.SetTexture("_EmissionMap", emissionMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // 8 x 8 windows per tile; same seed gives the same pattern for albedo and emission maps.
    private static Texture2D MakeFacadeTexture(string name, Color lit, int seed, bool emission)
    {
        const int cells = 8;
        const int cell = 16;
        const int size = cells * cell;
        System.Random r = new System.Random(seed);
        Color[] px = new Color[size * size];
        Color wall = new Color(0.075f, 0.085f, 0.12f, 1f);
        Color glass = new Color(0.02f, 0.035f, 0.07f, 1f);
        Color black = new Color(0f, 0f, 0f, 1f);
        for (int cy = 0; cy < cells; cy++)
        {
            for (int cx = 0; cx < cells; cx++)
            {
                bool on = r.NextDouble() < 0.52;
                Color c = Color.Lerp(lit, new Color(1f, 0.92f, 0.75f), (float)r.NextDouble() * 0.45f);
                c.a = 1f;
                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        bool window = x >= 3 && x < 13 && y >= 4 && y < 13;
                        Color p;
                        if (emission) p = (window && on) ? c : black;
                        else if (window) p = on ? c * 0.35f : glass;
                        else p = wall;
                        p.a = 1f;
                        px[(cy * cell + y) * size + (cx * cell + x)] = p;
                    }
                }
            }
        }
        return SaveTexture(name, px, size, size, TextureWrapMode.Repeat, 4);
    }

    // 16 m wide x 64 m long road segment: 128 x 512 px (8 px per metre).
    private static Texture2D MakeRoadTexture()
    {
        const int w = 128;
        const int h = 512;
        System.Random r = new System.Random(7);
        Color[] px = new Color[w * h];
        Color yellow = new Color(1f, 0.75f, 0.1f, 1f);
        Color white = new Color(0.8f, 0.85f, 0.9f, 1f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float n = 0.055f + ((float)r.NextDouble() - 0.5f) * 0.024f;
                Color c = new Color(n, n, n + 0.015f, 1f);
                bool zebra = y < 24 || y >= h - 24;
                if (zebra)
                {
                    if (x >= 12 && x < 116 && ((x - 12) / 6) % 2 == 0) c = white * 0.85f;
                }
                else if (y >= 28 && y < h - 28)
                {
                    if ((x >= 60 && x < 62) || (x >= 66 && x < 68)) c = yellow;
                    else if ((x == 32 || x == 33 || x == 96 || x == 97) && (y % 64) < 24) c = white;
                    else if (x == 4 || x == 5 || x == 122 || x == 123) c = white * 0.8f;
                }
                c.a = 1f;
                px[y * w + x] = c;
            }
        }
        return SaveTexture("RoadMarks", px, w, h, TextureWrapMode.Clamp, 8);
    }

    private static Texture2D SaveTexture(string name, Color[] pixels, int width, int height, TextureWrapMode wrap, int aniso)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        string path = TextureFolder + "/" + name + ".png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer)
        {
            importer.wrapMode = wrap;
            importer.filterMode = FilterMode.Trilinear;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.anisoLevel = aniso;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------- Geometry ----------

    private static void BuildGround(Transform parent)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "City Ground";
        ground.transform.SetParent(parent, false);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(1400f, 1f, 1400f);
        ground.GetComponent<Renderer>().sharedMaterial = asphalt;
        objectCount++;
    }

    private static void BuildRoads(Transform parent)
    {
        roadMesh = QuadMesh(RoadWidth, BlockSize);
        roadMesh.name = "RoadSegment";
        for (int i = -Half; i <= Half; i++)
        {
            for (int b = -Half; b < Half; b++)
            {
                float along = (b + 0.5f) * Pitch;
                AddRoadSegment(parent, new Vector3(along, 0.04f, i * Pitch), 90f);   // road running along X
                AddRoadSegment(parent, new Vector3(i * Pitch, 0.04f, along), 0f);    // road running along Z
            }
        }
    }

    private static void AddRoadSegment(Transform parent, Vector3 position, float yaw)
    {
        GameObject go = new GameObject("Road", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        go.GetComponent<MeshFilter>().sharedMesh = roadMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = roadMarks;
        objectCount++;
    }

    private static void BuildBlock(Transform blocks, Transform lots, Transform lamps, Transform trees, float cx, float cz)
    {
        float half = BlockSize * 0.5f;
        CreateBox(blocks, "Sidewalk", new Vector3(cx, SlabTop * 0.5f, cz), new Vector3(BlockSize, SlabTop, BlockSize), concrete, Vector2.one * 64f, Vector2.zero, true);

        // Glowing kerb outline.
        Material kerb = neons[rng.Next(2)];
        float inset = half - 0.4f;
        float stripY = SlabTop + 0.03f;
        Vector3 sx = new Vector3(BlockSize - 1f, 0.06f, 0.3f);
        Vector3 sz = new Vector3(0.3f, 0.06f, BlockSize - 1f);
        CreateBox(blocks, "Kerb N", new Vector3(cx, stripY, cz + inset), sx, kerb, Vector2.one, Vector2.zero, false);
        CreateBox(blocks, "Kerb S", new Vector3(cx, stripY, cz - inset), sx, kerb, Vector2.one, Vector2.zero, false);
        CreateBox(blocks, "Kerb E", new Vector3(cx + inset, stripY, cz), sz, kerb, Vector2.one, Vector2.zero, false);
        CreateBox(blocks, "Kerb W", new Vector3(cx - inset, stripY, cz), sz, kerb, Vector2.one, Vector2.zero, false);

        float dist = Mathf.Sqrt(cx * cx + cz * cz);
        for (int sxn = -1; sxn <= 1; sxn += 2)
        {
            for (int szn = -1; szn <= 1; szn += 2)
            {
                Vector3 centre = new Vector3(cx + sxn * 15f, 0f, cz + szn * 15f);
                if (rng.NextDouble() < 0.14) BuildPark(lots, trees, centre);
                else BuildTower(lots, centre, dist);
            }
        }

        // Street lamps and trees along the four sides, inside the kerb.
        float edge = half - 1.5f;
        float[] lampOffsets = { -20f, 0f, 20f };
        float[] treeOffsets = { -10f, 10f };
        for (int i = 0; i < lampOffsets.Length; i++)
        {
            float t = lampOffsets[i];
            BuildLamp(lamps, new Vector3(cx + t, 0f, cz + edge), 0f, 1f, i);
            BuildLamp(lamps, new Vector3(cx + t, 0f, cz - edge), 0f, -1f, i + 1);
            BuildLamp(lamps, new Vector3(cx + edge, 0f, cz + t), 1f, 0f, i);
            BuildLamp(lamps, new Vector3(cx - edge, 0f, cz + t), -1f, 0f, i + 1);
        }
        float treeEdge = half - 2.8f;
        for (int i = 0; i < treeOffsets.Length; i++)
        {
            float t = treeOffsets[i];
            BuildTree(trees, new Vector3(cx + t, 0f, cz + treeEdge));
            BuildTree(trees, new Vector3(cx + t, 0f, cz - treeEdge));
            BuildTree(trees, new Vector3(cx + treeEdge, 0f, cz + t));
            BuildTree(trees, new Vector3(cx - treeEdge, 0f, cz + t));
        }
    }

    private static void BuildTower(Transform parent, Vector3 centre, float distFromCentre)
    {
        float w = Snap(18f + (float)rng.NextDouble() * 6f, 3f);
        float d = Snap(18f + (float)rng.NextDouble() * 6f, 3f);
        float baseHeight = Mathf.Lerp(120f, 22f, Mathf.Clamp01(distFromCentre / 330f));
        float height = Mathf.Max(18f, baseHeight * (0.55f + (float)rng.NextDouble() * 0.7f));
        int pal = rng.Next(facades.Length);
        Material facade = facades[pal];
        Material neon = neons[pal];

        float podiumH = 3.5f * (2 + rng.Next(2));
        float towerH = Mathf.Max(3.5f * 3f, Snap(height - podiumH, 3.5f));
        float tw = Mathf.Max(9f, Snap(w * 0.78f, 3f));
        float td = Mathf.Max(9f, Snap(d * 0.78f, 3f));
        Vector2 tile = new Vector2(24f, 28f);

        GameObject holder = new GameObject("Lot");
        holder.transform.SetParent(parent, false);
        holder.transform.position = Vector3.zero;
        Transform h = holder.transform;

        float y0 = SlabTop;
        CreateBox(h, "Podium", new Vector3(centre.x, y0 + podiumH * 0.5f, centre.z), new Vector3(w, podiumH, d), facade, tile, RandomUvOffset(), true);
        float y1 = y0 + podiumH;
        CreateBox(h, "Tower", new Vector3(centre.x, y1 + towerH * 0.5f, centre.z), new Vector3(tw, towerH, td), facade, tile, RandomUvOffset(), true);
        float topY = y1 + towerH;

        if (towerH > 55f)
        {
            float cw = Mathf.Max(6f, Snap(tw * 0.55f, 3f));
            float cd = Mathf.Max(6f, Snap(td * 0.55f, 3f));
            float chh = 3.5f * (3 + rng.Next(4));
            CreateBox(h, "Crown", new Vector3(centre.x, topY + chh * 0.5f, centre.z), new Vector3(cw, chh, cd), facade, tile, RandomUvOffset(), true);
            CreateBox(h, "Crown Rim", new Vector3(centre.x, topY + chh + 0.22f, centre.z), new Vector3(cw + 0.5f, 0.45f, cd + 0.5f), neon, Vector2.one, Vector2.zero, false);
            topY += chh;
            if (towerH > 80f)
            {
                float ah = 10f + (float)rng.NextDouble() * 12f;
                CreateBox(h, "Antenna", new Vector3(centre.x, topY + 0.45f + ah * 0.5f, centre.z), new Vector3(0.5f, ah, 0.5f), pole, Vector2.one, Vector2.zero, false);
                CreateBox(h, "Beacon", new Vector3(centre.x, topY + 0.45f + ah + 0.4f, centre.z), new Vector3(0.9f, 0.9f, 0.9f), beacon, Vector2.one, Vector2.zero, false);
            }
        }
        CreateBox(h, "Roof Rim", new Vector3(centre.x, y1 + towerH + 0.22f, centre.z), new Vector3(tw + 0.5f, 0.45f, td + 0.5f), neon, Vector2.one, Vector2.zero, false);

        if (towerH > 35f)
        {
            CreateBox(h, "Neon Strip A", new Vector3(centre.x + tw * 0.5f + 0.05f, y1 + towerH * 0.5f, centre.z + td * 0.5f + 0.05f), new Vector3(0.5f, towerH, 0.5f), neon, Vector2.one, Vector2.zero, false);
            CreateBox(h, "Neon Strip B", new Vector3(centre.x - tw * 0.5f - 0.05f, y1 + towerH * 0.5f, centre.z - td * 0.5f - 0.05f), new Vector3(0.5f, towerH, 0.5f), neon, Vector2.one, Vector2.zero, false);
        }

        if (rng.NextDouble() < 0.55)
        {
            Material sign = neons[rng.Next(neons.Length)];
            float signY = y0 + podiumH - 2.2f;
            float pw = Mathf.Min(w, d) * 0.6f;
            switch (rng.Next(4))
            {
                case 0: CreateBox(h, "Sign", new Vector3(centre.x, signY, centre.z + d * 0.5f + 0.2f), new Vector3(pw, 3.2f, 0.3f), sign, Vector2.one, Vector2.zero, false); break;
                case 1: CreateBox(h, "Sign", new Vector3(centre.x, signY, centre.z - d * 0.5f - 0.2f), new Vector3(pw, 3.2f, 0.3f), sign, Vector2.one, Vector2.zero, false); break;
                case 2: CreateBox(h, "Sign", new Vector3(centre.x + w * 0.5f + 0.2f, signY, centre.z), new Vector3(0.3f, 3.2f, pw), sign, Vector2.one, Vector2.zero, false); break;
                default: CreateBox(h, "Sign", new Vector3(centre.x - w * 0.5f - 0.2f, signY, centre.z), new Vector3(0.3f, 3.2f, pw), sign, Vector2.one, Vector2.zero, false); break;
            }
        }
    }

    private static void BuildPark(Transform lots, Transform trees, Vector3 centre)
    {
        CreateBox(lots, "Park", new Vector3(centre.x, SlabTop + 0.06f, centre.z), new Vector3(26f, 0.12f, 26f), grass, Vector2.one * 26f, Vector2.zero, true);
        Material neon = neons[rng.Next(neons.Length)];
        float y = SlabTop + 0.15f;
        CreateBox(lots, "Park Outline N", new Vector3(centre.x, y, centre.z + 12.8f), new Vector3(25f, 0.06f, 0.3f), neon, Vector2.one, Vector2.zero, false);
        CreateBox(lots, "Park Outline S", new Vector3(centre.x, y, centre.z - 12.8f), new Vector3(25f, 0.06f, 0.3f), neon, Vector2.one, Vector2.zero, false);
        CreateBox(lots, "Park Outline E", new Vector3(centre.x + 12.8f, y, centre.z), new Vector3(0.3f, 0.06f, 25f), neon, Vector2.one, Vector2.zero, false);
        CreateBox(lots, "Park Outline W", new Vector3(centre.x - 12.8f, y, centre.z), new Vector3(0.3f, 0.06f, 25f), neon, Vector2.one, Vector2.zero, false);
        CreateBox(lots, "Obelisk", new Vector3(centre.x, SlabTop + 4.5f, centre.z), new Vector3(1.2f, 9f, 1.2f), neon, Vector2.one, Vector2.zero, true);
        for (int gx = -1; gx <= 1; gx++)
        {
            for (int gz = -1; gz <= 1; gz++)
            {
                if (gx == 0 && gz == 0) continue;
                float jx = ((float)rng.NextDouble() - 0.5f) * 3f;
                float jz = ((float)rng.NextDouble() - 0.5f) * 3f;
                BuildTree(trees, new Vector3(centre.x + gx * 8f + jx, 0f, centre.z + gz * 8f + jz));
            }
        }
    }

    private static void BuildLamp(Transform parent, Vector3 position, float dirX, float dirZ, int index)
    {
        CreateBox(parent, "Pole", new Vector3(position.x, SlabTop + 3.75f, position.z), new Vector3(0.28f, 7.5f, 0.28f), pole, Vector2.one, Vector2.zero, false);
        Material head = (index % 2 == 0) ? lampWarm : lampCyan;
        Vector3 size = Mathf.Abs(dirZ) > 0.5f ? new Vector3(0.7f, 0.3f, 1.6f) : new Vector3(1.6f, 0.3f, 0.7f);
        Vector3 headPos = new Vector3(position.x + dirX * 0.8f, SlabTop + 7.55f, position.z + dirZ * 0.8f);
        CreateBox(parent, "Lamp Head", headPos, size, head, Vector2.one, Vector2.zero, false);
    }

    private static void BuildTree(Transform parent, Vector3 position)
    {
        bool pink = rng.Next(3) == 0;
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(parent, false);
        trunk.transform.position = new Vector3(position.x, SlabTop + 1.6f, position.z);
        trunk.transform.localScale = new Vector3(0.45f, 1.6f, 0.45f);
        trunk.GetComponent<Renderer>().sharedMaterial = bark;

        GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopy.name = "Canopy";
        canopy.transform.SetParent(parent, false);
        float s = 3.0f + (float)rng.NextDouble() * 1.2f;
        canopy.transform.position = new Vector3(position.x, SlabTop + 4.2f, position.z);
        canopy.transform.localScale = new Vector3(s, s * 0.85f, s);
        canopy.GetComponent<Renderer>().sharedMaterial = pink ? canopyPink : canopyTeal;
        Object.DestroyImmediate(canopy.GetComponent<Collider>());
        objectCount += 2;
    }

    private static void BuildParkedCars(Transform parent)
    {
        for (int i = -Half; i <= Half; i++)
        {
            for (int b = -Half; b < Half; b++)
            {
                float along = (b + 0.5f) * Pitch;
                TryParkCar(parent, new Vector3(along, 0f, i * Pitch), true);
                TryParkCar(parent, new Vector3(i * Pitch, 0f, along), false);
            }
        }
    }

    private static void TryParkCar(Transform parent, Vector3 segmentCentre, bool alongX)
    {
        if (segmentCentre.magnitude < 45f) return;          // keep the start area clear
        if (rng.NextDouble() > 0.4) return;
        float slide = ((float)rng.NextDouble() - 0.5f) * 40f;
        float side = rng.Next(2) == 0 ? -6.2f : 6.2f;
        string file = CarFiles[rng.Next(CarFiles.Length)];
        Vector3 pos;
        float yaw;
        if (alongX)
        {
            pos = new Vector3(segmentCentre.x + slide, 0.02f, segmentCentre.z + side);
            yaw = side < 0f ? 90f : 270f;
        }
        else
        {
            pos = new Vector3(segmentCentre.x + side, 0.02f, segmentCentre.z + slide);
            yaw = side < 0f ? 0f : 180f;
        }
        PlaceParkedCar(parent, file, pos, yaw);
    }

    private static void PlaceParkedCar(Transform parent, string file, Vector3 position, float yaw)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(CarModelRoot + file + ".fbx");
        if (!asset) return;
        GameObject root = new GameObject("Parked " + file);
        root.transform.SetParent(parent, false);
        GameObject model = (GameObject)Object.Instantiate(asset);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        PrototypeSandboxBuilder.ConvertMaterialsToUrp(model, null);

        Bounds raw = PrototypeSandboxBuilder.GetRendererBounds(model);
        if (raw.size.x > raw.size.z * 1.2f)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            raw = PrototypeSandboxBuilder.GetRendererBounds(model);
        }
        float scale = 4.2f / Mathf.Max(0.01f, raw.size.z);
        model.transform.localScale = Vector3.one * scale;
        raw = PrototypeSandboxBuilder.GetRendererBounds(model);
        model.transform.localPosition += new Vector3(-raw.center.x, -raw.min.y, -raw.center.z);
        Bounds fit = PrototypeSandboxBuilder.GetRendererBounds(model);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = fit.center;
        box.size = fit.size;
        root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        objectCount++;
    }

    // ---------- Lighting, post-processing, scene wiring ----------

    private static void SetupNightLook()
    {
        Color fog = new Color(0.045f, 0.03f, 0.12f);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.10f, 0.12f, 0.30f);
        RenderSettings.ambientEquatorColor = new Color(0.07f, 0.07f, 0.16f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.06f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fog;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 520f;
        RenderSettings.reflectionIntensity = 0.2f;

        GameObject lightGo = GameObject.Find("Directional Light");
        if (lightGo)
        {
            Light moon = lightGo.GetComponent<Light>();
            if (moon)
            {
                moon.color = new Color(0.55f, 0.65f, 1f);
                moon.intensity = 0.55f;
                moon.shadows = LightShadows.Soft;
                RenderSettings.sun = moon;
            }
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        }

        GameObject camGo = GameObject.Find("Main Camera");
        if (camGo)
        {
            Camera cam = camGo.GetComponent<Camera>();
            if (cam)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = fog;
                cam.farClipPlane = 700f;
                UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
                if (data) data.renderPostProcessing = true;
            }
        }

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile) AssetDatabase.DeleteAsset(ProfilePath);
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.7f);
        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.28f);
        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.saturation.Override(14f);
        color.postExposure.Override(0.25f);
        AssetDatabase.AddObjectToAsset(bloom, profile);
        AssetDatabase.AddObjectToAsset(tone, profile);
        AssetDatabase.AddObjectToAsset(vignette, profile);
        AssetDatabase.AddObjectToAsset(color, profile);
        EditorUtility.SetDirty(profile);

        GameObject volumeGo = new GameObject("Neon PostFX");
        Volume volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    private static void PlaceTestCar()
    {
        GameObject car = GameObject.Find("TestCar");
        if (car) car.transform.SetPositionAndRotation(new Vector3(4f, 0.9f, 14f), Quaternion.identity);
        else Debug.LogWarning("Prototype: no TestCar found in the scene; run Tools > Prototype > Add Test Car To Scene.");
    }

    // ---------- Helpers ----------

    private static GameObject CreateBox(Transform parent, string name, Vector3 center, Vector3 size, Material material, Vector2 uvTile, Vector2 uvOffset, bool collider)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        Mesh mesh = BoxMesh(size, uvTile, uvOffset);
        mesh.name = name;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (collider)
        {
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
        }
        objectCount++;
        return go;
    }

    // Box with four sides + top; UVs follow real-world size so window textures tile correctly.
    private static Mesh BoxMesh(Vector3 size, Vector2 tile, Vector2 offset)
    {
        float hx = size.x * 0.5f;
        float hy = size.y * 0.5f;
        float hz = size.z * 0.5f;
        List<Vector3> verts = new List<Vector3>(20);
        List<Vector3> normals = new List<Vector3>(20);
        List<Vector2> uvs = new List<Vector2>(20);
        List<int> tris = new List<int>(30);

        // Vertex order per face (seen from outside): bottom-left, top-left, top-right, bottom-right (clockwise = front in Unity).
        AddFace(verts, normals, uvs, tris, new Vector3(0f, 0f, 1f),
            new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, -hy, hz), size.x, size.y, tile, offset);
        AddFace(verts, normals, uvs, tris, new Vector3(0f, 0f, -1f),
            new Vector3(-hx, -hy, -hz), new Vector3(-hx, hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, -hy, -hz), size.x, size.y, tile, offset);
        AddFace(verts, normals, uvs, tris, new Vector3(1f, 0f, 0f),
            new Vector3(hx, -hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, hy, hz), new Vector3(hx, -hy, hz), size.z, size.y, tile, offset);
        AddFace(verts, normals, uvs, tris, new Vector3(-1f, 0f, 0f),
            new Vector3(-hx, -hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy, -hz), new Vector3(-hx, -hy, -hz), size.z, size.y, tile, offset);
        AddFace(verts, normals, uvs, tris, new Vector3(0f, 1f, 0f),
            new Vector3(-hx, hy, -hz), new Vector3(-hx, hy, hz), new Vector3(hx, hy, hz), new Vector3(hx, hy, -hz), size.x, size.z, tile, offset);

        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddFace(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris, Vector3 normal,
        Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, float width, float height, Vector2 tile, Vector2 offset)
    {
        int start = verts.Count;
        verts.Add(bl); verts.Add(tl); verts.Add(tr); verts.Add(br);
        for (int i = 0; i < 4; i++) normals.Add(normal);
        float u = width / Mathf.Max(0.01f, tile.x);
        float v = height / Mathf.Max(0.01f, tile.y);
        uvs.Add(new Vector2(offset.x, offset.y));
        uvs.Add(new Vector2(offset.x, offset.y + v));
        uvs.Add(new Vector2(offset.x + u, offset.y + v));
        uvs.Add(new Vector2(offset.x + u, offset.y));
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
    }

    // Flat quad on the XZ plane: width along X, length along Z, UV (0..1, 0..1).
    private static Mesh QuadMesh(float width, float length)
    {
        float hx = width * 0.5f;
        float hz = length * 0.5f;
        Mesh mesh = new Mesh();
        mesh.SetVertices(new List<Vector3> { new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz), new Vector3(hx, 0f, -hz) });
        mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
        mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector2 RandomUvOffset()
    {
        return new Vector2(rng.Next(0, 8) / 8f, rng.Next(0, 8) / 8f);
    }

    private static float Snap(float value, float step)
    {
        return Mathf.Round(value / step) * step;
    }

    private static Transform NewGroup(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void DestroyByName(string name)
    {
        GameObject go = GameObject.Find(name);
        while (go)
        {
            Object.DestroyImmediate(go);
            go = GameObject.Find(name);
        }
    }

    private static void SetStaticRecursive(Transform root)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            GameObjectUtility.SetStaticEditorFlags(all[i].gameObject, StaticEditorFlags.BatchingStatic);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
