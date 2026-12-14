using UnityEditor;
using UnityEngine;

// Import settings for the barracks art in Assets/Resources/Castle and the monster card art in
// Assets/Resources/Card: crisp (point filter; bilinear for upscaled ones), uncompressed single sprites. Also re-imports the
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
                    var wanted = TextureImporterCompression.Uncompressed;
                    if (importer.textureType != TextureImporterType.Sprite || importer.filterMode != Filter(importer)
                        || importer.textureCompression != wanted)
                        importer.SaveAndReimport();
                }
            }
        };
    }

    // Smooth (painted, not pixel) art is bilinear: pictures upscaled with Tools/upscale (PPU 200), and the dungeon
    // map icons and glow, which pulse and shrink to non-whole sizes.
    static FilterMode Filter(TextureImporter importer)
    {
        string file = System.IO.Path.GetFileName(importer.assetPath);
        bool smooth = importer.spritePixelsPerUnit > 100f || file.StartsWith("dungeon_i_") || file == "dungeon_glow.png";
        return smooth ? FilterMode.Bilinear : FilterMode.Point;
    }

    void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Folders, f => assetPath.StartsWith(f + "/"))) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = Filter(importer);
        // Raw RGBA: block compression (BC7/DXT) leaves faint smears on hard pixel edges; on PC the extra
        // memory (a few MB a picture) is worth pictures exactly as drawn.
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;   // never shrink a picture on import
        // Tight sprite meshes let Image.useSpriteMesh skip the transparent parts of full-screen layers.
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.Tight;
        importer.SetTextureSettings(settings);
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
    }
}
