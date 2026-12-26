using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildGame
{
    const string Main = "Assets/Showdown.unity";

    [MenuItem("Poker/Export iOS")]
    public static void IOS()
    {
        Checks.Run();
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.micorlov.pokervsdealer");
        PlayerSettings.iOS.buildNumber = "6";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.iOS, Il2CppCompilerConfiguration.Release);
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { Main }, "Builds/iOS", BuildTarget.iOS, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
    }

    [MenuItem("Poker/Build macOS")]
    public static void Mac()
    {
        Checks.Run();
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultScreenWidth = 434;
        PlayerSettings.defaultScreenHeight = 860;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.micorlov.pokervsdealer");
        var report = BuildPipeline.BuildPlayer(new[] { Main }, "Builds/Poker Offline - 5 Card Draw.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
    }

    [MenuItem("Poker/Build Android APK (test ads)")]
    public static void Android() => BuildAndroid(false);

    [MenuItem("Poker/Build Android AAB (live ads)")]
    public static void AndroidBundle()
    {
        try
        {
            Dealer.EditorTools.ShowdownSigning.Apply(true);
            BuildAndroid(true);
        }
        finally
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
        }
    }

    static void BuildAndroid(bool bundle)
    {
        Checks.Run();
        if (!System.IO.File.Exists(Main))
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(PlayerSettings.productName, typeof(Dealer.PokerApp), typeof(AudioSource), typeof(AudioListener));
            EditorSceneManager.SaveScene(s, Main);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
        PlayerSettings.companyName = "Orlov Games";
        PlayerSettings.bundleVersion = "3.0.0";
        PlayerSettings.Android.bundleVersionCode = 9;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.micorlov.pokervsdealer");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.defaultScreenWidth = 450;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] {AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DealerIcon.png")}, IconKind.Application);
        EditorUserBuildSettings.buildAppBundle = bundle;
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {Main}, target = BuildTarget.Android,
            locationPathName = bundle ? "Builds/PokerOffline5CardDraw.aab" : "Builds/PokerOffline5CardDraw.apk",
            extraScriptingDefines = bundle ? new string[0] : new[] {"POKER_TEST_ADS"}
        });
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
    }
}
