using UnityEditor;

public sealed class ArtImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/")) return;
        var t = (TextureImporter)assetImporter;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.maxTextureSize = 2048;
        if(assetPath=="Assets/Resources/InviteQR.png")
        {
            t.mipmapEnabled=false;
            t.filterMode=UnityEngine.FilterMode.Point;
            t.textureCompression=TextureImporterCompression.Uncompressed;
        }
        if(assetPath=="Assets/Resources/DealerQueen.png" || assetPath=="Assets/Resources/MayaPostcards.png")
            t.textureShape=TextureImporterShape.Texture2D;
        if(assetPath=="Assets/Resources/Guests.png")
        {
            t.textureShape=TextureImporterShape.Texture2D;
            t.maxTextureSize=512;
        }
    }
}
