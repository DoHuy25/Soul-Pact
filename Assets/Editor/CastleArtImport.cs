using UnityEditor;
using UnityEngine;

// Import settings for the barracks art in Assets/Resources/Castle and the monster card art in
// Assets/Resources/Card: crisp (point filter), uncompressed single sprites. Also re-imports the
// pictures once if they arrived before this script.
[InitializeOnLoad]
class CastleArtImport : AssetPostprocessor
{
    static readonly string[] Folders = { "Assets/Resources/Castle", "Assets/Resources/Card" };

    static CastleArtImport()
    {
        EditorApplication.delayCall += () =>
        {
            foreach (var folder in Folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                    if (importer == null) continue;
                    importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                    var wanted = w * h >= 256 * 256 && w % 4 == 0 && h % 4 == 0
                        ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                    if (importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point
                        || importer.textureCompression != wanted)
                        importer.SaveAndReimport();
                }
            }
        };
    }

    void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Folders, f => assetPath.StartsWith(f + "/"))) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        // Big pictures (backdrops, windows, frames) are BC7 on PC: about 4x less memory than raw RGBA and
        // no visible change in pixel art. BC needs sides that are multiples of 4; small sprites stay raw.
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        bool compress = width * height >= 256 * 256 && width % 4 == 0 && height % 4 == 0;
        importer.textureCompression = compress ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        // Tight sprite meshes let Image.useSpriteMesh skip the transparent parts of full-screen layers.
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.Tight;
        importer.SetTextureSettings(settings);
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
    }
}
