// Tools > Create 3v3 Battle From JSON
// Builds a "Battle" object in the open scene: 3 player units on the left, 3 enemy units on the
// right, on the arena background, wired to a BattleView. Units cycle through every sprite manifest (*.json) found
// under Assets/Sprites/Units.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class UnitBuilder
{
    const string Root = "Assets/Sprites/Units";

    // Battle backdrops: every PNG in this folder; BattleView picks one at random each battle.
    // Each is imported at its native pixel size, scaled so it covers the camera's 16:9 view
    // (17.8 x 10 world units). arena_main.png is 1920x1080, so it shows 1:1 at 1080p.
    public const string BackgroundFolder = "Assets/Sprites/Backgrounds/Arena";
    const float ViewHeight = 10f, ViewAspect = 16f / 9f;

    [MenuItem("Tools/Create 3v3 Battle From JSON")]
    static void CreateBattle()
    {
        // Every manifest under Root, in name order; units on each side cycle through them.
        string[] jsons = Directory.Exists(Root)
            ? Directory.GetFiles(Root, "*.json", SearchOption.AllDirectories).OrderBy(p => p).ToArray()
            : new string[0];
        if (jsons.Length == 0) { Debug.LogError($"[UnitBuilder] No JSON found under {Root}"); return; }

        var root = new GameObject("Battle");
        var view = root.AddComponent<BattleView>();
        BuildBackground(view, root.transform);

        // Back and front rows close to the middle, middle row further out; all three stand on the
        // arena floor and leave the bottom of the screen for the UI.
        float[] xs = { 3.4f, 4.6f, 3.0f };
        float[] ys = { -0.9f, -1.9f, -2.9f };
        for (int i = 0; i < 3; i++)
        {
            view.playerUnits[i] = BuildUnit(jsons[i % jsons.Length], $"Player {i + 1}", root.transform, new Vector3(-xs[i], ys[i], 0f), false);
            view.enemyUnits[i] = BuildUnit(jsons[(i + 3) % jsons.Length], $"Enemy {i + 1}", root.transform, new Vector3(xs[i], ys[i], 0f), true);
            if (view.playerUnits[i] == null || view.enemyUnits[i] == null)
            {
                Object.DestroyImmediate(root);
                Debug.LogError("[UnitBuilder] No sprites found - run Tools > Slice Sprite Sheets From JSON first.");
                return;
            }
        }

        Undo.RegisterCreatedObjectUndo(root, "Create Battle");
        Selection.activeGameObject = root;
        Debug.Log("[UnitBuilder] Created 'Battle' with 6 units. Save the scene and press Play.");
    }

    static void BuildBackground(BattleView view, Transform parent)
    {
        var sprites = new List<Sprite>();
        if (Directory.Exists(BackgroundFolder))
        {
            foreach (var file in Directory.GetFiles(BackgroundFolder, "*.png").OrderBy(f => f))
            {
                var sprite = ImportBackground(file.Replace('\\', '/'));
                if (sprite != null) sprites.Add(sprite);
            }
        }
        if (sprites.Count == 0)
        {
            Debug.LogWarning($"[UnitBuilder] No PNG in {BackgroundFolder}, building without a background.");
            return;
        }

        // Centred on the camera, behind everything.
        var cam = Camera.main;
        var centre = cam != null ? cam.transform.position : Vector3.zero;
        var go = new GameObject("Background");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(centre.x, centre.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[0];
        sr.sortingOrder = -1000;
        view.background = sr;
        view.backgrounds = sprites.ToArray();
    }

    public static Sprite ImportBackground(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        float ppu = Mathf.Min(h / ViewHeight, w / (ViewHeight * ViewAspect));   // "cover" the view
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
            importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed ||
            importer.mipmapEnabled || !Mathf.Approximately(importer.spritePixelsPerUnit, ppu))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static UnitSpriteAnimator BuildUnit(string jsonPath, string name, Transform parent, Vector3 pos, bool enemy)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * 3f; // whole-number scale keeps pixels crisp

        var sr = go.AddComponent<SpriteRenderer>();
        sr.flipX = enemy;                            // art faces right
        if (enemy) sr.color = new Color(1f, 0.75f, 0.75f);
        sr.sortingOrder = -(int)(pos.y * 10f);       // lower on screen draws in front
        var anim = go.AddComponent<UnitSpriteAnimator>();
        anim.clips = LoadClips(jsonPath);

        var idle = anim.clips.Find(c => c.name == "idle");
        if (idle == null) return null;
        sr.sprite = idle.frames[0];
        return anim;
    }

    // Reads a sprite manifest (*.json) and returns one clip per animation, using the sprites
    // sliced by Tools > Slice Sprite Sheets From JSON. Animations with no sprites are skipped.
    public static List<UnitSpriteAnimator.Clip> LoadClips(string jsonPath)
    {
        var clips = new List<UnitSpriteAnimator.Clip>();
        var json = File.ReadAllText(jsonPath);
        var dir = Path.GetDirectoryName(jsonPath).Replace('\\', '/');
        var pattern = "\"(\\w+)\"\\s*:\\s*\\{\\s*\"file\"\\s*:\\s*\"([^\"]+)\"[^}]*?\"fps\"\\s*:\\s*([\\d.]+)[^}]*?\"loop\"\\s*:\\s*(true|false)";
        foreach (Match m in Regex.Matches(json, pattern))
        {
            var frames = AssetDatabase.LoadAllAssetsAtPath(dir + "/" + m.Groups[2].Value)
                .OfType<Sprite>()
                .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
                .ToArray();
            if (frames.Length == 0) continue;
            clips.Add(new UnitSpriteAnimator.Clip
            {
                name = m.Groups[1].Value,
                fps = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                loop = m.Groups[4].Value == "true",
                frames = frames,
            });
        }
        return clips;
    }
}
