using System.IO;
using UnityEditor.Android;

namespace Showdown.EditorTools
{
    /// <summary>
    /// Lets the BJ21 cross-promo see whether Blackjack 21 is installed (package visibility, Android 11+): adds
    /// &lt;queries&gt;&lt;package android:name="com.micorlov.blackjack21_v2"/&gt;&lt;/queries&gt; to the generated
    /// unityLibrary manifest, which Gradle merges into the app. No permission is added.
    /// </summary>
    public sealed class Bj21PromoManifest : IPostGenerateGradleAndroidProject
    {
        private const string Queries = "<queries><package android:name=\"" + Orlov.CrossPromo.Bj21Promo.Package + "\"/></queries>";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string manifest = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            string xml = File.ReadAllText(manifest);
            if (xml.Contains(Orlov.CrossPromo.Bj21Promo.Package)) return;
            int at = xml.IndexOf("<application", System.StringComparison.Ordinal);
            if (at < 0) at = xml.LastIndexOf("</manifest>", System.StringComparison.Ordinal);
            File.WriteAllText(manifest, xml.Insert(at, Queries + "\n  "));
        }
    }
}
