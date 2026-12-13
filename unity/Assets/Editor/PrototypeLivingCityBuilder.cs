#if UNITY_EDITOR
using Prototype;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only tool: builds traffic-car and pedestrian prefabs from the Kenney models and adds the
/// TrafficManager / PedestrianManager to the open city scene.
/// Menu: Tools ▸ Prototype ▸ Add Traffic And Pedestrians (run after "Build Neon City").
/// </summary>
public static class PrototypeLivingCityBuilder
{
    private const string RootFolder = "Assets/Prototype";
    private const string PrefabRoot = RootFolder + "/Prefabs";
    private const string TrafficFolder = PrefabRoot + "/Traffic";
    private const string PedestrianFolder = PrefabRoot + "/Pedestrians";
    private const string ModelRoot = "Assets/Models/Kenney";
    private const string ControllerPath = RootFolder + "/PlayerAnimator.controller";

    private static readonly string[] CarFiles =
    {
        "sedan", "sedanSports", "hatchbackSports", "suv", "suvLuxury", "taxi", "van", "delivery", "police", "truck",
    };

    [MenuItem("Tools/Prototype/Add Traffic And Pedestrians")]
    public static void AddTrafficAndPedestrians()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Add Traffic And Pedestrians", "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }
        GameObject player = GameObject.Find("Player");
        if (!player || !GameObject.Find("City"))
        {
            EditorUtility.DisplayDialog("Add Traffic And Pedestrians", "No Player or City found in the open scene.\nRun Build Greybox Sandbox, then Build Neon City first.", "OK");
            return;
        }
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        try
        {
            EnsureFolder("Assets", "Prototype");
            EnsureFolder(RootFolder, "Prefabs");
            EnsureFolder(PrefabRoot, "Traffic");
            EnsureFolder(PrefabRoot, "Pedestrians");

            EditorUtility.DisplayProgressBar("Traffic and pedestrians", "Building car prefabs", 0.2f);
            System.Collections.Generic.List<TrafficVehicle> cars = new System.Collections.Generic.List<TrafficVehicle>();
            for (int i = 0; i < CarFiles.Length; i++)
            {
                TrafficVehicle car = BuildCarPrefab(CarFiles[i]);
                if (car) cars.Add(car);
            }

            EditorUtility.DisplayProgressBar("Traffic and pedestrians", "Building pedestrian prefabs", 0.5f);
            System.Collections.Generic.List<PedestrianAgent> people = new System.Collections.Generic.List<PedestrianAgent>();
            string[] skinGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ModelRoot + "/Character/Skins" });
            for (int i = 0; i < skinGuids.Length; i++)
            {
                Texture2D skin = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(skinGuids[i]));
                PedestrianAgent agent = skin ? BuildPedestrianPrefab(skin, controller) : null;
                if (agent) people.Add(agent);
            }

            if (cars.Count == 0) Debug.LogWarning("Prototype: no traffic car prefabs could be built (are the Kenney cars imported?).");
            if (people.Count == 0) Debug.LogWarning("Prototype: no pedestrian prefabs could be built (is the Kenney character imported?).");

            DestroyByName("Traffic");
            DestroyByName("Pedestrians");

            EditorUtility.DisplayProgressBar("Traffic and pedestrians", "Adding managers", 0.85f);
            if (cars.Count > 0)
            {
                GameObject go = new GameObject("Traffic");
                TrafficManager manager = go.AddComponent<TrafficManager>();
                SerializedObject so = new SerializedObject(manager);
                SetArray(so.FindProperty("prefabs"), cars.ToArray());
                so.FindProperty("player").objectReferenceValue = player.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (people.Count > 0)
            {
                GameObject go = new GameObject("Pedestrians");
                PedestrianManager manager = go.AddComponent<PedestrianManager>();
                SerializedObject so = new SerializedObject(manager);
                SetArray(so.FindProperty("prefabs"), people.ToArray());
                so.FindProperty("player").objectReferenceValue = player.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Prototype: traffic (" + cars.Count + " car types) and pedestrians (" + people.Count + " skins) added. Press Play.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static TrafficVehicle BuildCarPrefab(string file)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + "/Cars/" + file + ".fbx");
        if (!asset) return null;
        GameObject root = new GameObject("Traffic_" + file);
        root.AddComponent<TrafficVehicle>();   // brings the kinematic Rigidbody with it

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
        Rigidbody body = root.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        string path = TrafficFolder + "/Traffic_" + file + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab ? prefab.GetComponent<TrafficVehicle>() : null;
    }

    private static PedestrianAgent BuildPedestrianPrefab(Texture2D skin, RuntimeAnimatorController controller)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + "/Character/characterMedium.fbx");
        if (!asset) return null;
        GameObject root = new GameObject("Pedestrian_" + skin.name);
        PedestrianAgent agent = root.AddComponent<PedestrianAgent>();

        GameObject model = (GameObject)Object.Instantiate(asset);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        PrototypeSandboxBuilder.ConvertMaterialsToUrp(model, skin);
        Bounds raw = PrototypeSandboxBuilder.GetRendererBounds(model);
        float scale = 1.8f / Mathf.Max(0.01f, raw.size.y);
        model.transform.localScale = Vector3.one * scale;
        raw = PrototypeSandboxBuilder.GetRendererBounds(model);
        model.transform.localPosition += new Vector3(-raw.center.x, -raw.min.y, -raw.center.z);

        Animator animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ModelRoot + "/Character/characterMedium.fbx");
        for (int i = 0; i < assets.Length; i++)
        {
            Avatar avatar = assets[i] as Avatar;
            if (avatar) { animator.avatar = avatar; break; }
        }
        if (controller) animator.runtimeAnimatorController = controller;
        else Debug.LogWarning("Prototype: PlayerAnimator.controller not found; run Build Greybox Sandbox first. Pedestrians will be in T-pose.");

        CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
        capsule.radius = 0.3f;
        capsule.height = 1.8f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        SerializedObject so = new SerializedObject(agent);
        so.FindProperty("animator").objectReferenceValue = animator;
        so.ApplyModifiedPropertiesWithoutUndo();

        string path = PedestrianFolder + "/Pedestrian_" + skin.name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab ? prefab.GetComponent<PedestrianAgent>() : null;
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
