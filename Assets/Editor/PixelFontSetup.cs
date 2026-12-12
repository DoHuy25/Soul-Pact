using UnityEditor;

// Keeps the UI pixel font crisp: renders glyphs with Hinted Raster instead of smoothing them.
// Runs once after scripts reload and only changes the font if the setting is not already right.
[InitializeOnLoad]
static class PixelFontSetup
{
    const string FontPath = "Assets/Resources/Fonts/PixelPurl-VN.ttf";

    static PixelFontSetup()
    {
        EditorApplication.delayCall += Apply;
    }

    static void Apply()
    {
        var importer = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter;
        if (importer == null || importer.fontRenderingMode == FontRenderingMode.HintedRaster) return;
        importer.fontRenderingMode = FontRenderingMode.HintedRaster;
        importer.SaveAndReimport();
    }
}
