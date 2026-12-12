// Tools > Slice Sprite Sheets From JSON
// Reads every sprite manifest (*.json with "cell" + "animations") under Assets/Sprites/Units
// and applies: Sprite Mode = Multiple, Filter = Point, no compression, no mipmaps,
// grid slice by "cell", pivot from "pivot_px" (pixels from the cell's bottom-left; default bottom-center).
// Safe to re-run: existing sprite IDs are kept, so references to sprites don't break.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SpriteSheetSlicer
{
    const string Root = "Assets/Sprites/Units";

    [MenuItem("Tools/Slice Sprite Sheets From JSON")]
    public static void Run()
    {
        if (!Directory.Exists(Root)) { Debug.LogError($"[SpriteSheetSlicer] Missing folder: {Root}"); return; }

        int sheets = 0, sprites = 0;
        foreach (var jsonPath in Directory.GetFiles(Root, "*.json", SearchOption.AllDirectories))
            sprites += SliceManifest(jsonPath, ref sheets);
        Debug.Log($"[SpriteSheetSlicer] Done: {sheets} sheets, {sprites} sprites.");
    }

    // Slices every sheet listed in one manifest. Returns the number of sprites.
    public static int SliceManifest(string jsonPath, ref int sheets)
    {
        var json = File.ReadAllText(jsonPath);
        var cell = Regex.Match(json, "\"cell\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)");
        if (!cell.Success) return 0;
        int cw = int.Parse(cell.Groups[1].Value), ch = int.Parse(cell.Groups[2].Value);

        var pivot = new Vector2(0.5f, 0f);
        var p = Regex.Match(json, "\"pivot_px\"\\s*:\\s*\\[\\s*([\\d.]+)\\s*,\\s*([\\d.]+)");
        if (p.Success)
            pivot = new Vector2(
                float.Parse(p.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) / cw,
                float.Parse(p.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) / ch);

        int sprites = 0;
        var dir = Path.GetDirectoryName(jsonPath).Replace('\\', '/');
        foreach (Match f in Regex.Matches(json, "\"file\"\\s*:\\s*\"([^\"]+)\""))
        {
            var path = dir + "/" + f.Groups[1].Value;
            try
            {
                sprites += Slice(path, cw, ch, pivot);
                sheets++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SpriteSheetSlicer] {path}: {e.Message}");
            }
        }
        return sprites;
    }

    static int Slice(string path, int cw, int ch, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new System.Exception("texture not found (is the PNG in the same folder as the JSON?)");

        // Sprite rects use the source image size, not the imported size.
        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        if (w % cw != 0 || h % ch != 0) throw new System.Exception($"size {w}x{h} is not a multiple of cell {cw}x{ch}");

        // Default max size is 2048; a wider sheet would be downscaled and blurred.
        int maxSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(w, h)));
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple
            || importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize < maxSize)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, maxSize);
            importer.SaveAndReimport();
        }

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null) throw new System.Exception("importer does not support sprite editing");
        dataProvider.InitSpriteEditorDataProvider();

        var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null) throw new System.Exception("edit capability not supported by importer, aborted");
        var capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !capability.HasCapability(EEditCapability.EditSpriteRect) ||
            !capability.HasCapability(EEditCapability.EditSpriteName) ||
            !capability.HasCapability(EEditCapability.EditPivot))
            throw new System.Exception("importer does not allow slicing / pivot edits, aborted");

        var existing = dataProvider.GetSpriteRects().ToDictionary(r => r.name, r => r);
        var baseName = Path.GetFileNameWithoutExtension(path);
        var rects = new List<SpriteRect>();
        int cols = w / cw, rows = h / ch;
        for (int row = 0; row < rows; row++)
        for (int col = 0; col < cols; col++)
        {
            var name = $"{baseName}_{rects.Count}";
            if (!existing.TryGetValue(name, out var rect))
                rect = new SpriteRect { name = name, spriteID = GUID.Generate() };
            rect.rect = new Rect(col * cw, h - (row + 1) * ch, cw, ch); // frames run left-to-right, top row first
            rect.alignment = SpriteAlignment.Custom;
            rect.pivot = pivot;
            rect.border = Vector4.zero;
            rects.Add(rect);
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        var nameFileIds = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameFileIds != null)
            nameFileIds.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

        dataProvider.Apply();
        importer.SaveAndReimport();
        return rects.Count;
    }
}
