using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class GtaKeralaAndroidBuild
{
    private const string OutputPath = "Build/Android/GTA-KERALA.apk";
    private const string PackageId = "com.ashikmangalan.gtakerala";

    private static readonly string[] RequiredScenes =
    {
        "Assets/Scenes/GTAKerala_Prototype.unity",
        "Assets/Scenes/Regions/Region_ThirumalaCoast.unity",
        "Assets/Scenes/Regions/Region_Nalloor.unity",
        "Assets/Scenes/Regions/Region_KarthanIndustrial.unity",
        "Assets/Scenes/Regions/Region_MeghavanHills.unity",
        "Assets/Scenes/Regions/Region_Aranyam.unity"
    };

    [MenuItem("Tools/GTA KERALA/Android/Validate Android Build")]
    public static void ValidateAndroidBuild()
    {
        string[] errors = ValidateProject();
        if (errors.Length == 0)
        {
            EditorUtility.DisplayDialog("GTA KERALA Android Check",
                "Android Build Support is available and all six required scenes exist. Confirm Active Input Handling is set to Input Manager (Old), then build. This check does not compile or test gameplay.",
                "OK");
            return;
        }

        Debug.LogError("GTA KERALA Android preflight failed:\n- " + string.Join("\n- ", errors));
        EditorUtility.DisplayDialog("GTA KERALA Android Check",
            "Preflight found " + errors.Length + " issue(s). See the Unity Console for the full list.",
            "OK");
    }

    [MenuItem("Tools/GTA KERALA/Android/Build Development APK")]
    public static void BuildDevelopmentApk()
    {
        string[] errors = ValidateProject();
        if (errors.Length > 0)
        {
            Debug.LogError("GTA KERALA APK build stopped:\n- " + string.Join("\n- ", errors));
            EditorUtility.DisplayDialog("GTA KERALA Build Stopped",
                "Fix the preflight issues shown in the Unity Console, then run Build Development APK again.",
                "OK");
            return;
        }

        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogError("Could not switch the active Unity build target to Android.");
            return;
        }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        EditorBuildSettings.scenes = CreateBuildScenes();
        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = GetScenePaths(),
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.Development
        };

        Debug.Log("Starting GTA KERALA Android development build: " + OutputPath);
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log("GTA KERALA build result: " + summary.result +
                  " | Errors: " + summary.totalErrors +
                  " | Warnings: " + summary.totalWarnings +
                  " | Size: " + summary.totalSize + " bytes");

        if (summary.result == BuildResult.Succeeded)
            EditorUtility.RevealInFinder(OutputPath);
        else
            Debug.LogError("GTA KERALA APK build did not succeed. Review the Unity Console and Editor.log.");
    }

    private static string[] ValidateProject()
    {
        System.Collections.Generic.List<string> errors = new System.Collections.Generic.List<string>();

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            errors.Add("Android Build Support is not installed for this Unity Editor. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK in Unity Hub.");

        foreach (string scenePath in RequiredScenes)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                errors.Add("Missing scene: " + scenePath + ". Generate the prototype and five region blockouts from the GTA KERALA Tools menu first.");
        }

        return errors.ToArray();
    }

    private static EditorBuildSettingsScene[] CreateBuildScenes()
    {
        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[RequiredScenes.Length];
        for (int i = 0; i < RequiredScenes.Length; i++)
            scenes[i] = new EditorBuildSettingsScene(RequiredScenes[i], true);
        return scenes;
    }

    private static string[] GetScenePaths()
    {
        return (string[])RequiredScenes.Clone();
    }
}
