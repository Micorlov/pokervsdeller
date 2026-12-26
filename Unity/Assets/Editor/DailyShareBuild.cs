#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

public sealed class DailyShareBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 130;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        const string provider="com.micorlov.pokervsdealer.DailyShare";
        var main=Path.Combine(path,"src/main");
        var file=Path.Combine(main,"AndroidManifest.xml");
        var manifest=XDocument.Load(file);
        XNamespace a="http://schemas.android.com/apk/res/android";
        var app=manifest.Root.Element("application");
        app.Elements("provider").Where(e=>(string)e.Attribute(a+"name")==provider).Remove();
        app.Add(new XElement("provider",new XAttribute(a+"name",provider),
            new XAttribute(a+"authorities","${applicationId}.dailyshare"),
            new XAttribute(a+"exported","false"),new XAttribute(a+"grantUriPermissions","true"),
            new XElement("meta-data",new XAttribute(a+"name","android.support.FILE_PROVIDER_PATHS"),
                new XAttribute(a+"resource","@xml/daily_share_paths"))));
        manifest.Save(file);
        var xml=Directory.CreateDirectory(Path.Combine(main,"res/xml"));
        File.WriteAllText(Path.Combine(xml.FullName,"daily_share_paths.xml"),
            @"<paths><cache-path name=""cards"" path=""daily-invites/""/></paths>");
        var rules=Path.Combine(path,"proguard-unity.txt");
        if (!File.Exists(rules) || !File.ReadAllText(rules).Contains(provider))
            File.AppendAllText(rules,"\n-keep class "+provider+" { public *; }\n");
    }
}
#endif
