#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

public sealed class AndroidAdsBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 100;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var gradle = Path.Combine(path, "build.gradle");
        if (!File.ReadAllText(gradle).Contains("com.google.android.gms:play-services-ads:"))
            File.AppendAllText(gradle, @"
dependencies {
    implementation 'com.google.android.gms:play-services-ads:25.5.0'
    implementation 'com.google.android.ump:user-messaging-platform:4.0.0'
}
");
        var file = Path.Combine(path, "src/main/AndroidManifest.xml");
        var manifest = XDocument.Load(file);
        XNamespace android = "http://schemas.android.com/apk/res/android";
        var app = manifest.Root.Element("application");
        void SetMetadata(string key, string value)
        {
            var tag = app.Elements("meta-data").FirstOrDefault(e => (string)e.Attribute(android+"name") == key);
            if (tag == null)
            {
                tag = new XElement("meta-data", new XAttribute(android+"name", key));
                app.Add(tag);
            }
            tag.SetAttributeValue(android+"value", value);
        }
        SetMetadata("com.google.android.gms.ads.APPLICATION_ID", "ca-app-pub-2693008307172998~4879710904");
        SetMetadata("com.google.android.gms.ads.DELAY_APP_MEASUREMENT_INIT", "true");
        var activity = app.Elements("activity").FirstOrDefault(e =>
            ((string)e.Attribute(android+"name"))?.StartsWith("com.unity3d.player.") == true);
        if (activity == null) throw new BuildFailedException("Unity activity missing from Android manifest");
        activity.SetAttributeValue(android+"hardwareAccelerated", "true");
        manifest.Save(file);
        File.AppendAllText(Path.Combine(path, "proguard-unity.txt"),
            "\n-keep class com.micorlov.pokervsdealer.PokerAds { public *; }\n");
    }
}
#endif
