#if UNITY_EDITOR
using Prototype;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only tools that build the greybox sandbox and the drivable test car.
/// Menu: Tools ▸ Prototype ▸ Build Greybox Sandbox / Add Test Car To Scene.
/// </summary>
public static class PrototypeSandboxBuilder
{
    private const string RootFolder = "Assets/Prototype";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string PrefabFolder = RootFolder + "/Prefabs";
    private const string SceneFolder = RootFolder + "/Scenes";
    private const string CarPrefabPath = PrefabFolder + "/TestCar.prefab";
    private const string ModelRoot = "Assets/Models/Kenney";
    private const string ControllerPath = RootFolder + "/PlayerAnimator.controller";
    private const string ScenePath = SceneFolder + "/GreyboxSandbox.unity";

    [MenuItem("Tools/Prototype/Build Greybox Sandbox")]
    public static void BuildSandbox()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build Greybox Sandbox", "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolders();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material groundMat = GetMaterial("Greybox_Ground", new Color(0.35f, 0.4f, 0.35f));
        Material obstacleMat = GetMaterial("Greybox_Obstacle", new Color(0.75f, 0.55f, 0.3f));
        Material rampMat = GetMaterial("Greybox_Ramp", new Color(0.3f, 0.55f, 0.8f));
        Material playerMat = GetMaterial("Greybox_Player", new Color(0.9f, 0.9f, 0.2f));

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

        CreateLight();
        CreateGround(groundMat);
        CreateObstacles(obstacleMat, rampMat);
        GameObject player = CreatePlayer(playerMat);
        CreateCamera(player.transform);
        AddTestCar(new Vector3(8f, 0.9f, 6f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = player;
        Debug.Log("Prototype: greybox sandbox built and saved to " + ScenePath + ". Press Play: WASD move, Shift sprint, Space jump, mouse drag orbit, F enter/exit car.");
    }

    [MenuItem("Tools/Prototype/Add Test Car To Scene")]
    public static void AddTestCarMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Add Test Car", "Stop Play mode first, then run this menu item.", "OK");
            return;
        }
        Vector3 position = new Vector3(8f, 0.9f, 6f);
        SceneView view = SceneView.lastActiveSceneView;
        if (view) position = new Vector3(view.pivot.x, view.pivot.y + 1f, view.pivot.z);
        GameObject car = AddTestCar(position);
        if (car) Selection.activeGameObject = car;
    }

    // ---------- Scene pieces ----------

    private static void CreateLight()
    {
        GameObject go = new GameObject("Directional Light");
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void CreateGround(Material material)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground 200x200";
        ground.transform.localScale = new Vector3(20f, 1f, 20f);   // Plane is 10x10 m
        ground.GetComponent<Renderer>().sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic);
    }

    private static void CreateObstacles(Material obstacleMat, Material rampMat)
    {
        GameObject parent = new GameObject("Obstacles");
        MakeCube(parent.transform, "Wall A", new Vector3(-6f, 1.5f, 12f), new Vector3(10f, 3f, 1f), Quaternion.identity, obstacleMat);
        MakeCube(parent.transform, "Wall B", new Vector3(14f, 1.5f, 18f), new Vector3(1f, 3f, 12f), Quaternion.identity, obstacleMat);
        MakeCube(parent.transform, "Crate 1", new Vector3(-4f, 0.5f, 4f), new Vector3(1f, 1f, 1f), Quaternion.identity, obstacleMat);
        MakeCube(parent.transform, "Crate 2", new Vector3(-5.2f, 1f, 4f), new Vector3(1.2f, 2f, 1.2f), Quaternion.Euler(0f, 20f, 0f), obstacleMat);
        MakeCube(parent.transform, "Block", new Vector3(-15f, 2f, -10f), new Vector3(6f, 4f, 6f), Quaternion.identity, obstacleMat);
        MakeCube(parent.transform, "Step 1", new Vector3(5f, 0.2f, -8f), new Vector3(4f, 0.4f, 2f), Quaternion.identity, obstacleMat);
        MakeCube(parent.transform, "Step 2", new Vector3(5f, 0.4f, -6f), new Vector3(4f, 0.8f, 2f), Quaternion.identity, obstacleMat);
        // Test ramp: rises along +Z at 15 degrees.
        MakeCube(parent.transform, "Test Ramp", new Vector3(-14f, 1.0f, 8f), new Vector3(6f, 0.4f, 10f), Quaternion.Euler(-15f, 0f, 0f), rampMat);
    }

    private static GameObject MakeCube(Transform parent, string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.SetPositionAndRotation(position, rotation);
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static GameObject CreatePlayer(Material material)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.1f, 0f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 50f;
        controller.skinWidth = 0.05f;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Visual";
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        visual.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.GetComponent<Renderer>().sharedMaterial = material;

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Facing Marker";
        marker.transform.SetParent(player.transform, false);
        marker.transform.localPosition = new Vector3(0f, 1.4f, 0.3f);
        marker.transform.localScale = new Vector3(0.2f, 0.2f, 0.3f);
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.GetComponent<Renderer>().sharedMaterial = material;

        player.AddComponent<ThirdPersonController>();
        player.AddComponent<VehicleInteraction>();
        TrySetupCharacterModel(player);
        return player;
    }

    private static void CreateCamera(Transform player)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.45f, 0.65f, 0.9f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 500f;
        go.AddComponent<AudioListener>();
        go.transform.SetPositionAndRotation(player.position + new Vector3(0f, 3f, -5f), Quaternion.Euler(15f, 0f, 0f));
        ThirdPersonCamera follow = go.AddComponent<ThirdPersonCamera>();

        SerializedObject cameraSo = new SerializedObject(follow);
        cameraSo.FindProperty("target").objectReferenceValue = player;
        cameraSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject controllerSo = new SerializedObject(player.GetComponent<ThirdPersonController>());
        controllerSo.FindProperty("cameraTransform").objectReferenceValue = go.transform;
        controllerSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject interactionSo = new SerializedObject(player.GetComponent<VehicleInteraction>());
        interactionSo.FindProperty("followCamera").objectReferenceValue = follow;
        interactionSo.FindProperty("playerController").objectReferenceValue = player.GetComponent<ThirdPersonController>();
        interactionSo.FindProperty("characterController").objectReferenceValue = player.GetComponent<CharacterController>();
        interactionSo.FindProperty("playerCameraTarget").objectReferenceValue = player;
        interactionSo.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Drivable box-car ----------

    private static GameObject AddTestCar(Vector3 position)
    {
        EnsureFolders();
        GameObject prefab = BuildCarPrefab();
        if (!prefab)
        {
            Debug.LogError("Prototype: failed to build the test car prefab.");
            return null;
        }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 90f, 0f));
        Undo.RegisterCreatedObjectUndo(instance, "Add Test Car");
        return instance;
    }

    private static GameObject BuildCarPrefab()
    {
        Material bodyMat = GetMaterial("Car_Body", new Color(0.85f, 0.15f, 0.2f));
        Material cabinMat = GetMaterial("Car_Cabin", new Color(0.15f, 0.2f, 0.3f));
        Material wheelMat = GetMaterial("Car_Wheel", new Color(0.08f, 0.08f, 0.08f));

        GameObject car = new GameObject("TestCar");
        Rigidbody body = car.AddComponent<Rigidbody>();
        body.mass = 1200f;
        body.linearDamping = 0.05f;
        body.angularDamping = 0.5f;

        BoxCollider box = car.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.8f, 0f);
        box.size = new Vector3(1.8f, 0.8f, 4.0f);

        Bounds modelBounds;
        bool hasModel = TryAttachCarModel(car.transform, ModelRoot + "/Cars/raceFuture.fbx", out modelBounds);
        if (hasModel)
        {
            box.center = new Vector3(0f, modelBounds.center.y + 0.1f, 0f);
            box.size = new Vector3(modelBounds.size.x * 0.95f, Mathf.Max(0.6f, modelBounds.size.y * 0.6f), modelBounds.size.z * 0.95f);
        }
        else
        {
            MakeVisual(car.transform, "Body", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 0.6f, 4.0f), bodyMat);
            MakeVisual(car.transform, "Cabin", PrimitiveType.Cube, new Vector3(0f, 1.25f, -0.3f), new Vector3(1.5f, 0.55f, 2.0f), cabinMat);
        }

        float wheelX = hasModel ? modelBounds.extents.x * 0.82f : 0.85f;
        const float wheelY = 0.45f;
        float wheelZ = hasModel ? modelBounds.extents.z * 0.62f : 1.3f;
        WheelCollider fl = MakeWheel(car.transform, "WheelCollider_FL", new Vector3(-wheelX, wheelY, wheelZ));
        WheelCollider fr = MakeWheel(car.transform, "WheelCollider_FR", new Vector3(wheelX, wheelY, wheelZ));
        WheelCollider rl = MakeWheel(car.transform, "WheelCollider_RL", new Vector3(-wheelX, wheelY, -wheelZ));
        WheelCollider rr = MakeWheel(car.transform, "WheelCollider_RR", new Vector3(wheelX, wheelY, -wheelZ));
        // With a real car model the wheels are part of the mesh, so only the greybox car gets separate wheel visuals.
        Transform flMesh = hasModel ? null : MakeWheelVisual(car.transform, "WheelMesh_FL", wheelMat, new Vector3(-wheelX, wheelY, wheelZ));
        Transform frMesh = hasModel ? null : MakeWheelVisual(car.transform, "WheelMesh_FR", wheelMat, new Vector3(wheelX, wheelY, wheelZ));
        Transform rlMesh = hasModel ? null : MakeWheelVisual(car.transform, "WheelMesh_RL", wheelMat, new Vector3(-wheelX, wheelY, -wheelZ));
        Transform rrMesh = hasModel ? null : MakeWheelVisual(car.transform, "WheelMesh_RR", wheelMat, new Vector3(wheelX, wheelY, -wheelZ));

        float doorX = (hasModel ? modelBounds.extents.x : 0.9f) + 1.0f;
        float roofY = (hasModel ? modelBounds.max.y : 1.5f) + 0.7f;
        Transform seat = MakeAnchor(car.transform, "Seat", new Vector3(-0.4f, 0.55f, 0.1f));
        Transform leftExit = MakeAnchor(car.transform, "Exit_Left", new Vector3(-doorX, 0.5f, 0.1f));
        Transform rightExit = MakeAnchor(car.transform, "Exit_Right", new Vector3(doorX, 0.5f, 0.1f));
        Transform roofExit = MakeAnchor(car.transform, "Exit_Roof", new Vector3(0f, roofY, -0.3f));
        Transform cameraTarget = MakeAnchor(car.transform, "CameraTarget", new Vector3(0f, 0.8f, 0f));

        ArcadeVehicleController controller = car.AddComponent<ArcadeVehicleController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("frontLeft").objectReferenceValue = fl;
        so.FindProperty("frontRight").objectReferenceValue = fr;
        so.FindProperty("rearLeft").objectReferenceValue = rl;
        so.FindProperty("rearRight").objectReferenceValue = rr;
        so.FindProperty("frontLeftMesh").objectReferenceValue = flMesh;
        so.FindProperty("frontRightMesh").objectReferenceValue = frMesh;
        so.FindProperty("rearLeftMesh").objectReferenceValue = rlMesh;
        so.FindProperty("rearRightMesh").objectReferenceValue = rrMesh;
        so.FindProperty("seat").objectReferenceValue = seat;
        so.FindProperty("leftDoorExit").objectReferenceValue = leftExit;
        so.FindProperty("rightDoorExit").objectReferenceValue = rightExit;
        so.FindProperty("roofExit").objectReferenceValue = roofExit;
        so.FindProperty("cameraTarget").objectReferenceValue = cameraTarget;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(car, CarPrefabPath);
        Object.DestroyImmediate(car);
        return prefab;
    }

    private static WheelCollider MakeWheel(Transform parent, string name, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        WheelCollider wheel = go.AddComponent<WheelCollider>();
        wheel.radius = 0.35f;
        wheel.mass = 20f;
        wheel.suspensionDistance = 0.25f;
        wheel.forceAppPointDistance = 0.1f;
        JointSpring spring = wheel.suspensionSpring;
        spring.spring = 35000f;
        spring.damper = 4500f;
        spring.targetPosition = 0.5f;
        wheel.suspensionSpring = spring;
        WheelFrictionCurve forward = wheel.forwardFriction;
        forward.stiffness = 1.5f;
        wheel.forwardFriction = forward;
        WheelFrictionCurve sideways = wheel.sidewaysFriction;
        sideways.stiffness = 1.6f;
        wheel.sidewaysFriction = sideways;
        return wheel;
    }

    private static Transform MakeWheelVisual(Transform parent, string name, Material material, Vector3 localPosition)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = localPosition;
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Disc";
        disc.transform.SetParent(pivot.transform, false);
        disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // cylinder axis Y -> wheel axle X
        disc.transform.localScale = new Vector3(0.7f, 0.12f, 0.7f);
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        disc.GetComponent<Renderer>().sharedMaterial = material;
        return pivot.transform;
    }

    private static Transform MakeAnchor(Transform parent, string name, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static void MakeVisual(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    // ---------- Real models (Kenney CC0 packs under Assets/Models/Kenney) ----------

    private static bool TryAttachCarModel(Transform car, string path, out Bounds bounds)
    {
        bounds = new Bounds(new Vector3(0f, 0.6f, 0f), new Vector3(1.9f, 1.2f, 4.2f));
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset)
        {
            Debug.LogWarning("Prototype: car model not found at " + path + "; using the greybox car.");
            return false;
        }
        GameObject model = Object.Instantiate(asset);
        model.name = "Model";
        model.transform.SetParent(car, false);
        ConvertMaterialsToUrp(model, null);

        Bounds raw = GetRendererBounds(model);
        if (raw.size.x > raw.size.z * 1.2f)                      // model is lying sideways: turn it so the long axis is Z
        {
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            raw = GetRendererBounds(model);
        }
        float scale = 4.2f / Mathf.Max(0.01f, raw.size.z);
        model.transform.localScale = Vector3.one * scale;
        raw = GetRendererBounds(model);
        model.transform.localPosition += new Vector3(-raw.center.x, 0.05f - raw.min.y, -raw.center.z);
        bounds = GetRendererBounds(model);
        return true;
    }

    private static void TrySetupCharacterModel(GameObject player)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + "/Character/characterMedium.fbx");
        if (!asset)
        {
            Debug.LogWarning("Prototype: character model not found; keeping the capsule player.");
            return;
        }
        ConfigureImporter(ModelRoot + "/Character/characterMedium.fbx", false, false);
        Avatar characterAvatar = LoadAvatar(ModelRoot + "/Character/characterMedium.fbx");
        ConfigureImporter(ModelRoot + "/Character/Animations/idle.fbx", true, true, characterAvatar);
        ConfigureImporter(ModelRoot + "/Character/Animations/run.fbx", true, true, characterAvatar);
        ConfigureImporter(ModelRoot + "/Character/Animations/jump.fbx", true, false, characterAvatar);
        asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + "/Character/characterMedium.fbx");   // reload after reimport

        Transform oldVisual = player.transform.Find("Visual");
        Transform oldMarker = player.transform.Find("Facing Marker");
        if (oldVisual) Object.DestroyImmediate(oldVisual.gameObject);
        if (oldMarker) Object.DestroyImmediate(oldMarker.gameObject);

        GameObject model = Object.Instantiate(asset);
        model.name = "CharacterModel";
        model.transform.SetParent(player.transform, false);

        Texture2D skin = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelRoot + "/Character/Skins/cyborgFemaleA.png");
        ConvertMaterialsToUrp(model, skin);

        Bounds raw = GetRendererBounds(model);
        float scale = 1.8f / Mathf.Max(0.01f, raw.size.y);
        model.transform.localScale = Vector3.one * scale;
        raw = GetRendererBounds(model);
        model.transform.position += new Vector3(player.transform.position.x - raw.center.x, player.transform.position.y - raw.min.y, player.transform.position.z - raw.center.z);

        Animator animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;
        if (characterAvatar) animator.avatar = characterAvatar;
        AnimatorController controller = BuildPlayerAnimator();
        if (controller) animator.runtimeAnimatorController = controller;
        else Debug.LogWarning("Prototype: could not build the player Animator Controller; the character will stay in T-pose.");

        CharacterAnimatorDriver driver = player.AddComponent<CharacterAnimatorDriver>();
        SerializedObject so = new SerializedObject(driver);
        so.FindProperty("animator").objectReferenceValue = animator;
        so.FindProperty("controller").objectReferenceValue = player.GetComponent<ThirdPersonController>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Avatar LoadAvatar(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < assets.Length; i++)
        {
            Avatar avatar = assets[i] as Avatar;
            if (avatar) return avatar;
        }
        return null;
    }

    private static void ConfigureImporter(string path, bool animations, bool loop, Avatar sourceAvatar = null)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!importer) return;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = animations;
        if (animations && sourceAvatar)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
        }
        if (animations)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            for (int i = 0; i < clips.Length; i++) clips[i].loopTime = loop;
            importer.clipAnimations = clips;
        }
        importer.SaveAndReimport();
    }

    private static AnimationClip LoadClip(string path)
    {
        // Pick the clip whose name matches the file (idle/run/jump); otherwise the longest non-preview clip.
        string wanted = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        AnimationClip best = null;
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip clip = assets[i] as AnimationClip;
            if (!clip || clip.name.StartsWith("__preview__")) continue;
            Debug.Log("Prototype: clip '" + clip.name + "' in " + path + " length " + clip.length.ToString("0.00") + "s");
            if (clip.name.ToLowerInvariant().Contains(wanted)) { best = clip; break; }
            if (!best || clip.length > best.length) best = clip;
        }
        if (!best || best.length < 0.05f)
        {
            Debug.LogWarning("Prototype: no usable animation clip found in " + path);
            return null;
        }
        return CloneWithoutScale(best, wanted);
    }

    // The Kenney clips key bone scale; that fights the model's own scale and can blow the character up.
    // Copy every curve except local scale into a clip we own.
    private static AnimationClip CloneWithoutScale(AnimationClip source, string name)
    {
        EnsureFolder("Assets/Prototype", "Animations");
        string assetPath = RootFolder + "/Animations/" + name + ".anim";
        AssetDatabase.DeleteAsset(assetPath);
        AnimationClip copy = new AnimationClip { name = name, frameRate = source.frameRate };
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(source);
        int kept = 0;
        for (int i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].propertyName.StartsWith("m_LocalScale")) continue;
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, bindings[i]);
            if (curve == null) continue;
            AnimationUtility.SetEditorCurve(copy, bindings[i], curve);
            kept++;
        }
        AnimationUtility.SetAnimationClipSettings(copy, AnimationUtility.GetAnimationClipSettings(source));
        AssetDatabase.CreateAsset(copy, assetPath);
        Debug.Log("Prototype: built clip '" + name + "' with " + kept + " curves (of " + bindings.Length + "), length " + source.length.ToString("0.00") + "s");
        return copy;
    }

    private static AnimatorController BuildPlayerAnimator()
    {
        AnimationClip idle = LoadClip(ModelRoot + "/Character/Animations/idle.fbx");
        AnimationClip run = LoadClip(ModelRoot + "/Character/Animations/run.fbx");
        AnimationClip jump = LoadClip(ModelRoot + "/Character/Animations/jump.fbx");
        if (!idle || !run) return null;

        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        AnimatorState runState = machine.AddState("Run");
        runState.motion = run;
        machine.defaultState = idleState;

        AnimatorStateTransition toRun = idleState.AddTransition(runState);
        toRun.hasExitTime = false;
        toRun.duration = 0.12f;
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        AnimatorStateTransition toIdle = runState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.12f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");

        if (jump)
        {
            AnimatorState jumpState = machine.AddState("Jump");
            jumpState.motion = jump;
            AnimatorStateTransition anyToJump = machine.AddAnyStateTransition(jumpState);
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.05f;
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            AnimatorStateTransition jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.hasExitTime = true;
            jumpToIdle.exitTime = 0.9f;
            jumpToIdle.duration = 0.1f;
        }
        AssetDatabase.SaveAssets();
        return controller;
    }

    internal static Bounds GetRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    /// <summary>Replaces imported (Built-in shader) materials with URP Lit copies so nothing renders pink.</summary>
    internal static void ConvertMaterialsToUrp(GameObject root, Texture2D baseMap)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        for (int r = 0; r < renderers.Length; r++)
        {
            Material[] source = renderers[r].sharedMaterials;
            Material[] result = new Material[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Color color = Color.white;
                if (source[i])
                {
                    if (source[i].HasProperty("_BaseColor")) color = source[i].GetColor("_BaseColor");
                    else if (source[i].HasProperty("_Color")) color = source[i].GetColor("_Color");
                }
                color.a = 1f;
                string name = baseMap ? "K_" + baseMap.name : "K_" + ColorUtility.ToHtmlStringRGB(color);
                Material converted = GetMaterial(name, baseMap ? Color.white : color);
                if (baseMap && converted.mainTexture != baseMap)
                {
                    converted.SetTexture("_BaseMap", baseMap);
                    converted.mainTexture = baseMap;
                    EditorUtility.SetDirty(converted);
                }
                result[i] = converted;
            }
            renderers[r].sharedMaterials = result;
        }
    }

    // ---------- Asset helpers ----------

    private static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "Prototype");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Prefabs");
        EnsureFolder(RootFolder, "Scenes");
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
