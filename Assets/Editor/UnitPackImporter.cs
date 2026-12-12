// Tools > Import Unit Pack...
// Adds every character from a unit pack folder (one sub-folder per unit: <id>.json + <id>_*.png,
// the same format as Assets/Sprites/Units) to the game:
//   1. copies the JSON and the sheets the game plays (idle, breathing, attack, cast, hit, death, run)
//      to Assets/Sprites/Units/<id>, adding "pivot_px" (the feet, found from the idle frames);
//   2. slices the sheets (same as Tools > Slice Sprite Sheets From JSON);
//   3. runs Tools > Build Game Data and Lobby, which creates the monsters with the names, stats and
//      skills from MonsterCatalog.cs.
// Units that already have a monster asset (Assets/Data/Monsters/<id>.asset) are left alone, so it is
// safe to run again. The pack in DefaultSource is imported once automatically when Unity opens.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class UnitPackImporter
{
    const string DefaultSource = @"C:\Users\Administrator\Downloads\Compressed\units";
    const string UnitsRoot = "Assets/Sprites/Units";
    const string MonstersRoot = "Assets/Data/Monsters";
    const string AutoMarker = "Library/UnitPackImported.txt";
    const int FeetRow = 15;   // where the feet stand in this art (pixels above the cell's bottom)
    static readonly string[] Clips = { "idle", "breathing", "attack", "cast", "hit", "death", "run" };

    static UnitPackImporter()
    {
        if (File.Exists(AutoMarker) || !Directory.Exists(DefaultSource)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.WriteAllText(AutoMarker, DefaultSource);
            Import(DefaultSource);
        };
    }

    [MenuItem("Tools/Import Unit Pack...")]
    static void ImportMenu()
    {
        var dir = EditorUtility.OpenFolderPanel("Unit pack folder", Directory.Exists(DefaultSource) ? DefaultSource : "", "");
        if (!string.IsNullOrEmpty(dir)) Import(dir);
    }

    public static void Import(string source)
    {
        var manifests = new List<string>();
        var dirs = Directory.GetDirectories(source).OrderBy(d => d).ToArray();
        try
        {
            for (int i = 0; i < dirs.Length; i++)
            {
                string id = Path.GetFileName(dirs[i]);
                if (EditorUtility.DisplayCancelableProgressBar("Nhập quái", $"Chép {id}", 0.3f * i / dirs.Length)) return;
                if (File.Exists($"{MonstersRoot}/{id}.asset")) continue;
                if (CopyUnit(dirs[i], id) is string manifest) manifests.Add(manifest);
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        if (manifests.Count == 0)
        {
            Debug.Log($"[UnitPackImporter] Nothing new in {source}.");
            return;
        }

        AssetDatabase.Refresh();   // imports the sheets (settings from UnitArtImport below)
        int sheets = 0;
        try
        {
            for (int i = 0; i < manifests.Count; i++)
            {
                EditorUtility.DisplayProgressBar("Nhập quái", $"Cắt sprite {Path.GetFileNameWithoutExtension(manifests[i])}",
                    0.3f + 0.65f * i / manifests.Count);
                SpriteSheetSlicer.SliceManifest(manifests[i], ref sheets);
            }
            EditorUtility.DisplayProgressBar("Nhập quái", "Tạo dữ liệu quái", 0.97f);
            GameDataBuilder.Build(false);
        }
        finally { EditorUtility.ClearProgressBar(); }
        Debug.Log($"[UnitPackImporter] Imported {manifests.Count} units ({sheets} sheets) from {source}.");
    }

    // Copies one unit; returns the path of its manifest in the project, or null if it can't be used.
    static string CopyUnit(string dir, string id)
    {
        string jsonPath = Path.Combine(dir, id + ".json");
        if (!File.Exists(jsonPath)) return null;
        string json = File.ReadAllText(jsonPath);
        var cell = Regex.Match(json, "\"cell\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)");
        if (!cell.Success) return null;
        int cw = int.Parse(cell.Groups[1].Value), ch = int.Parse(cell.Groups[2].Value);

        // Keep the animations the game plays, and only if their sheet is there.
        var blocks = new List<string>();
        var files = new List<string>();
        foreach (Match m in Regex.Matches(json, "\"(\\w+)\"\\s*:\\s*(\\{[^{}]*\\})"))
        {
            string name = m.Groups[1].Value;
            var file = Regex.Match(m.Groups[2].Value, "\"file\"\\s*:\\s*\"([^\"]+)\"");
            if (!Clips.Contains(name) || !file.Success || !File.Exists(Path.Combine(dir, file.Groups[1].Value))) continue;
            blocks.Add($"    \"{name}\": {m.Groups[2].Value}");
            files.Add(file.Groups[1].Value);
        }
        int idle = blocks.FindIndex(b => b.StartsWith("    \"idle\""));
        if (idle < 0)
        {
            Debug.LogWarning($"[UnitPackImporter] {id}: no idle animation, skipped.");
            return null;
        }

        int feet = FeetGap(Path.Combine(dir, files[idle]), cw, ch);
        if (feet < 0)
        {
            Debug.LogWarning($"[UnitPackImporter] {id}: idle sheet is not a grid of {cw}x{ch} cells, skipped.");
            return null;
        }

        string dest = $"{UnitsRoot}/{id}";
        Directory.CreateDirectory(dest);
        foreach (var f in files) File.Copy(Path.Combine(dir, f), Path.Combine(dest, f), true);
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append($"  \"id\": \"{id}\",\n");
        sb.Append($"  \"pivot_px\": [{cw / 2}, {Mathf.Min(FeetRow, feet)}],\n");
        sb.Append($"  \"cell\": [{cw}, {ch}],\n");
        sb.Append("  \"animations\": {\n");
        sb.Append(string.Join(",\n", blocks));
        sb.Append("\n  }\n}\n");
        string manifest = $"{dest}/{id}.json";
        File.WriteAllText(manifest, sb.ToString());
        return manifest;
    }

    // Lowest painted row above the bottom of its cell, over every idle frame (-1: not a cell grid).
    // Flying units float higher, so the pivot never goes above FeetRow.
    static int FeetGap(string png, int cw, int ch)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!tex.LoadImage(File.ReadAllBytes(png)) || tex.width % cw != 0 || tex.height % ch != 0) return -1;
            var px = tex.GetPixels32();   // row 0 is the bottom of the image
            int best = FeetRow;
            for (int y = 0; y < tex.height; y++)
            {
                int inCell = y % ch;
                if (inCell >= best) continue;
                for (int x = 0; x < tex.width; x++)
                    if (px[y * tex.width + x].a > 20) { best = inCell; break; }
            }
            return best;
        }
        finally { Object.DestroyImmediate(tex); }
    }
}

// New sheets under Assets/Sprites/Units arrive ready for slicing: crisp, uncompressed, no mipmaps.
// Sheets that are already sliced (Sprite Mode = Multiple) are not touched.
class UnitArtImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Units/")) return;
        var importer = (TextureImporter)assetImporter;
        if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Multiple) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 8192;
    }
}
