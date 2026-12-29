using UnityEditor;
public class DuelImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Duel/Resources/Duel/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.npotScale = TextureImporterNPOTScale.None;
        if(assetPath.StartsWith("Assets/Duel/Resources/Duel/Operators/")) t.isReadable=true;
        t.maxTextureSize = 4096;
        t.alphaIsTransparency = !assetPath.EndsWith("/Hall.png");
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
