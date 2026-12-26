#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

public sealed class AnalyticsBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 120;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var root = Directory.GetParent(path).FullName;
        var launcher = Path.Combine(root, "launcher");
        File.Copy("Firebase/google-services.json", Path.Combine(launcher, "google-services.json"), true);
        var gradle = Path.Combine(root, "build.gradle");
        var build = File.ReadAllText(gradle);
        if (!build.Contains("com.google.gms.google-services"))
            File.WriteAllText(gradle, build.Replace("plugins {",
                "plugins {\n    id 'com.google.gms.google-services' version '4.5.0' apply false"));
        AppendOnce(launcher, "build.gradle", "apply plugin: 'com.google.gms.google-services'");
        AppendOnce(path, "build.gradle", "dependencies { implementation 'com.google.firebase:firebase-analytics:24.0.0' }");
        AppendOnce(path, "proguard-unity.txt", "-keep class com.micorlov.pokervsdealer.PokerAnalytics { public *; }");

        // Firebase persists setAnalyticsCollectionEnabled across launches. Defer SDK startup
        // until the game has checked the current region and any saved override.
        var file = Path.Combine(launcher, "src/main/AndroidManifest.xml");
        var manifest = XDocument.Load(file);
        XNamespace a = "http://schemas.android.com/apk/res/android";
        XNamespace tools = "http://schemas.android.com/tools";
        manifest.Root.SetAttributeValue(XNamespace.Xmlns+"tools", tools.NamespaceName);
        var app = manifest.Root.Element("application");
        const string provider = "com.google.firebase.provider.FirebaseInitProvider";
        app.Elements("provider").Where(e => (string)e.Attribute(a+"name")==provider).Remove();
        app.Add(new XElement("provider", new XAttribute(a+"name",provider),
            new XAttribute(a+"authorities","${applicationId}.firebaseinitprovider"),new XAttribute(tools+"node","remove")));
        foreach (string key in new[] { "firebase_analytics_collection_enabled",
            "google_analytics_adid_collection_enabled", "google_analytics_automatic_screen_reporting_enabled",
            "google_analytics_default_allow_ad_personalization_signals", "google_analytics_default_allow_ad_storage",
            "google_analytics_default_allow_ad_user_data", "google_analytics_default_allow_analytics_storage" })
        {
            app.Elements("meta-data").Where(e => (string)e.Attribute(a+"name")==key).Remove();
            app.Add(new XElement("meta-data", new XAttribute(a+"name",key),new XAttribute(a+"value","false")));
        }
        manifest.Save(file);
    }

    static void AppendOnce(string folder, string name, string line)
    {
        string file = Path.Combine(folder,name);
        if (!File.Exists(file) || !File.ReadAllText(file).Contains(line))
            File.AppendAllText(file,"\n"+line+"\n");
    }
}
#elif UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class AnalyticsBuild
{
    [PostProcessBuild(120)]
    public static void Configure(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        string file = PBXProject.GetPBXProjectPath(path);
        var project = new PBXProject();
        project.ReadFromFile(file);
        string framework = project.GetUnityFrameworkTargetGuid();
        string package = project.AddRemotePackageReferenceAtVersion("https://github.com/firebase/firebase-ios-sdk.git", "12.11.0");
        project.AddRemotePackageFrameworkToProject(framework, "FirebaseAnalyticsCore", package, false);
        project.AddRemotePackageFrameworkToProject(framework, "FirebaseCore", package, false);
        project.AddBuildProperty(framework, "OTHER_LDFLAGS", "-ObjC");
        project.AddFrameworkToProject(framework,"StoreKit.framework",false);
        const string config = "GoogleService-Info.plist";
        File.Copy("Firebase/"+config, Path.Combine(path,config), true);
        project.AddFileToBuild(project.GetUnityMainTargetGuid(),project.AddFile(config,config));
        project.WriteToFile(file);

        file = Path.Combine(path,"Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(file);
        foreach (string key in new[] { "FIREBASE_ANALYTICS_COLLECTION_ENABLED", "FirebaseAutomaticScreenReportingEnabled",
            "GOOGLE_ANALYTICS_IDFV_COLLECTION_ENABLED", "GOOGLE_ANALYTICS_DEFAULT_ALLOW_ANALYTICS_STORAGE",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_STORAGE", "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_USER_DATA",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_PERSONALIZATION_SIGNALS" })
            plist.root.SetBoolean(key,false);
        plist.WriteToFile(file);
    }
}
#endif
