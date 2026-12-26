#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

public sealed class EveningBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 110;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string main = Path.Combine(path, "src/main");
        string file = Path.Combine(main, "AndroidManifest.xml");
        var manifest = XDocument.Load(file);
        XNamespace a = "http://schemas.android.com/apk/res/android";
        var app = manifest.Root.Element("application");
        foreach (var permission in new[]{"android.permission.POST_NOTIFICATIONS","android.permission.RECEIVE_BOOT_COMPLETED"})
            if (!manifest.Root.Elements("uses-permission").Any(e => (string)e.Attribute(a+"name")==permission))
                app.AddBeforeSelf(new XElement("uses-permission",new XAttribute(a+"name",permission)));
        const string receiver = "com.micorlov.pokervsdealer.EveningDealer";
        app.Elements("receiver").Where(e => (string)e.Attribute(a+"name")==receiver).Remove();
        var filter = new XElement("intent-filter");
        foreach (var key in new[]{"BOOT_COMPLETED","TIMEZONE_CHANGED","TIME_SET","MY_PACKAGE_REPLACED"})
            filter.Add(new XElement("action",new XAttribute(a+"name","android.intent.action."+key)));
        app.Add(new XElement("receiver",new XAttribute(a+"name",receiver),new XAttribute(a+"exported","false"),filter));
        manifest.Save(file);
        var rules=Path.Combine(path,"proguard-unity.txt");
        if (!File.Exists(rules) || !File.ReadAllText(rules).Contains(receiver))
            File.AppendAllText(rules,"\n-keep class "+receiver+" { public *; }\n");
        string drawable = Directory.CreateDirectory(Path.Combine(main,"res/drawable")).FullName;
        File.WriteAllText(Path.Combine(drawable,"ic_dealer_spade.xml"),
            @"<vector xmlns:android=""http://schemas.android.com/apk/res/android"" android:width=""24dp"" android:height=""24dp"" android:viewportWidth=""24"" android:viewportHeight=""24"">
<path android:fillColor=""#FFFFFFFF"" android:pathData=""M12,1 C10,5 2,9 2,14 C2,19 8,21 11,17 L9,23 L15,23 L13,17 C16,21 22,19 22,14 C22,9 14,5 12,1 Z""/></vector>");
    }
}
#elif UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class EveningBuild
{
    [PostProcessBuild(110)]
    public static void LinkNotifications(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        string file=PBXProject.GetPBXProjectPath(path);
        var project=new PBXProject();
        project.ReadFromFile(file);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(),"UserNotifications.framework",false);
        project.WriteToFile(file);
    }
}
#endif
