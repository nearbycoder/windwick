using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WindwickBuild
{
    const string ScenePath = "Assets/Windwick.unity";

    [MenuItem("Windwick/Prepare project")]
    public static void Prepare()
    {
        PlayerSettings.companyName = "Windwick";
        var appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Icons/bee.png");
        if (appIcon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { appIcon }, IconKind.Any);
        PlayerSettings.productName = "Windwick";
        PlayerSettings.bundleVersion = "0.5.0";
        PlayerSettings.Android.bundleVersionCode = 6;
        PlayerSettings.iOS.buildNumber = "6";
        PlayerSettings.WebGL.template = "PROJECT:Windwick";
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "org.windwick.game");
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "org.windwick.game");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    public static void Mac() => Build(BuildTarget.StandaloneOSX, "Mac/Windwick.app");
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows/Windwick.exe");
    public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Linux/Windwick.x86_64");
    public static void Web() => Build(BuildTarget.WebGL, "Web");
    public static void Android() => Build(BuildTarget.Android, "Android/Windwick.apk");
    public static void IOS() => Build(BuildTarget.iOS, "iOS");

    static void Build(BuildTarget target, string relativePath)
    {
        Prepare();
        var path = Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds",relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var clean = Array.IndexOf(Environment.GetCommandLineArgs(), "-windwickRebuild") >= 0;
        var report = BuildPipeline.BuildPlayer(new[]{ScenePath}, path, target,
            clean ? BuildOptions.CleanBuildCache : BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"Build failed for {target}. See the Unity log.");
        if(target==BuildTarget.WebGL)
        {
            File.Copy("Assets/Resources/Icons/bee.png",Path.Combine(path,"bee.png"),true);
            File.Copy("Assets/Resources/Type/Wordmark.png",Path.Combine(path,"logo.png"),true);
            File.WriteAllText(Path.Combine(path,".nojekyll"),"");
        }
        Debug.Log($"Built {target}: {report.summary.totalSize} bytes at {path}");
    }
}
