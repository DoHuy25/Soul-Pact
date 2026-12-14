// Tools > Battle Maps > Build Default Maps: builds the two battle maps as prefabs in
//   Resources/BattleMaps/<Arena|Dungeon> from the Top Down pack (Assets/Sprites/TopDown: stone walls, arches,
//   floor tiles and props) and the flame effect (TopDown/Fx). A rebuild overwrites hand edits to those
//   prefabs; to keep a hand-made map, duplicate the prefab under another name in the same folder (every
//   prefab there is used).
//
// Everything is placed in art pixels of a 640 x 360 screen (x from the left, y from the top); one art pixel
// is three screen pixels at 1080p (36 pixels per unit, the camera is 10 units tall). Props stand on their
// feet and are sorted like the monsters (order = screen y / 10): higher up is behind a monster, lower down
// in front of it. The monsters stand between y 233 and 297.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class BattleMapBuilder
{
    const string Art = "Assets/Sprites/TopDown";
    const string MapDir = "Assets/Resources/BattleMaps";
    const string GlowPath = Art + "/Fx/GlowAdditive.mat";
    const float PixelsPerUnit = 36f;
    const float ArtPixel = 3f;              // screen pixels per art pixel
    const float ScreenPerUnit = 108f;       // 1080p screen pixels per world unit
    const int TileSize = 32;                // floor tile, art pixels

    static readonly Vector2 Feet = new Vector2(0.5f, 0f), TopLeft = new Vector2(0f, 1f), Middle = new Vector2(0.5f, 0.5f);

    // Pieces of the pack's sheets: name -> sheet, rect (x, y from the top-left, w, h), pivot.
    static readonly Dictionary<string, (string sheet, RectInt rect, Vector2 pivot)> Pieces = new Dictionary<string, (string, RectInt, Vector2)>
    {
        // a wall face is a lit top (rows 0-18), brick courses (9 rows each) and a footing (rows 45-63)
        { "wall_bricks", ("Wall", new RectInt(32, 219, 128, 18), TopLeft) },   // two courses: repeats upward
        { "wall_foot",   ("Wall", new RectInt(32, 237, 128, 27), TopLeft) },   // last course and the footing
        { "wall_top",    ("Wall", new RectInt(32, 192, 128, 27), TopLeft) },   // the lit top and first course
        { "arch",        ("Struct", new RectInt(408, 27, 80, 64), Feet) },
        { "floor_slab",  ("StoneGround", new RectInt(96, 96, 32, 32), Middle) },
        { "floor_plain", ("StoneGround", new RectInt(16, 16, 32, 32), Middle) },
        { "door",        ("Props", new RectInt(27, 103, 41, 50), Feet) },
        { "chest",       ("Props", new RectInt(96, 30, 32, 31), Feet) },
        { "crate",       ("Props", new RectInt(160, 18, 32, 46), Feet) },
        { "crate_small", ("Props", new RectInt(163, 86, 26, 39), Feet) },
        { "barrel",      ("Props", new RectInt(162, 153, 28, 36), Feet) },
        { "urn",         ("Props", new RectInt(165, 217, 21, 34), Feet) },
        { "pot",         ("Props", new RectInt(164, 288, 25, 27), Feet) },
        { "urn_tall",    ("Props", new RectInt(165, 348, 21, 32), Feet) },
        { "obelisk",     ("Props", new RectInt(227, 91, 26, 66), Feet) },
        { "gravestone",  ("Props", new RectInt(225, 239, 30, 41), Feet) },
        { "cross",       ("Props", new RectInt(227, 303, 26, 40), Feet) },
        { "bench",       ("Props", new RectInt(292, 19, 56, 41), Feet) },
        { "sarcophagus", ("Props", new RectInt(288, 87, 64, 36), Feet) },
        { "coffin",      ("Props", new RectInt(288, 158, 32, 57), Feet) },
        { "statue",      ("Props", new RectInt(445, 20, 37, 73), Feet) },
        { "lantern",     ("Props", new RectInt(352, 174, 32, 77), Feet) },
        { "pillar_broken", ("Props", new RectInt(416, 194, 32, 57), Feet) },
        { "ring",        ("Props", new RectInt(353, 269, 94, 72), Middle) },
        { "ring_broken", ("Props", new RectInt(420, 359, 55, 49), Feet) },
        { "rock_big",    ("Props", new RectInt(3, 430, 57, 42), Feet) },
        { "rock_a",      ("Props", new RectInt(68, 487, 24, 19), Feet) },
        { "rock_b",      ("Props", new RectInt(130, 484, 27, 22), Feet) },
        { "rock_c",      ("Props", new RectInt(231, 489, 18, 16), Feet) },
        { "pebble",      ("Props", new RectInt(10, 492, 11, 10), Feet) },
    };

    // ---------- Import ----------

    [MenuItem("Tools/Battle Maps/Import Map Art")]
    public static void ImportArt()
    {
        foreach (var sheet in Pieces.Values.Select(p => p.sheet).Distinct())
        {
            var path = $"{Art}/{sheet}.png";
            Slice(path, Pieces.Where(kv => kv.Value.sheet == sheet)
                .Select(kv => (kv.Key, kv.Value.rect, Pivot(path, kv.Value.rect, kv.Value.pivot))).ToList(), FilterMode.Point);
        }
        // flame: 90 frames of 80 x 124 in rows of 12, burning from (40, 94) of the frame
        foreach (var flame in new[] { "FlameSpirit", "FlameInferno" })
        {
            var cells = new List<(string, RectInt, Vector2)>();
            for (int i = 0; i < 90; i++) cells.Add(($"{flame}_{i}", new RectInt(i % 12 * 80, i / 12 * 124, 80, 124), new Vector2(0.5f, 30f / 124f)));
            Slice($"{Art}/Fx/{flame}.png", cells, FilterMode.Point);
        }
        foreach (var fx in new[] { "White", "Glow", "Vignette", "Sky" })
        {
            var path = $"{Art}/Fx/{fx}.png";
            ((TextureImporter)AssetImporter.GetAtPath(path)).GetSourceTextureWidthAndHeight(out int w, out int h);
            Slice(path, new List<(string, RectInt, Vector2)> { (fx, new RectInt(0, 0, w, h), fx == "White" ? TopLeft : Middle) },
                fx == "White" ? FilterMode.Point : FilterMode.Bilinear);   // light and sky are smooth, not pixels
        }
        if (AssetDatabase.LoadAssetAtPath<Material>(GlowPath) == null)
            AssetDatabase.CreateAsset(new Material(Shader.Find("Legacy Shaders/Particles/Additive")), GlowPath);
        Debug.Log("[BattleMapBuilder] Map art imported.");
    }

    // Props stand on their lowest drawn pixel (the art does not always reach the rect's bottom).
    static Vector2 Pivot(string path, RectInt r, Vector2 pivot) =>
        pivot == Feet ? new Vector2(Mathf.Floor(r.width / 2f) / r.width, LowestRow(path, r) / (float)r.height) : pivot;

    // Sprite import and the given sprites (rects from the picture's top-left), keeping sprite ids on re-runs.
    static void Slice(string path, List<(string name, RectInt rect, Vector2 pivot)> cells, FilterMode filter)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = filter;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;   // tiled walls and floors need whole quads
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer);
        data.InitSpriteEditorDataProvider();
        var existing = data.GetSpriteRects().ToDictionary(r => r.name, r => r);
        var rects = new List<SpriteRect>();
        foreach (var (name, r, pivot) in cells)
        {
            if (!existing.TryGetValue(name, out var rect)) rect = new SpriteRect { name = name, spriteID = GUID.Generate() };
            rect.rect = new Rect(r.x, h - r.y - r.height, r.width, r.height);
            rect.alignment = SpriteAlignment.Custom;
            rect.pivot = pivot;
            rect.border = Vector4.zero;
            rects.Add(rect);
        }
        data.SetSpriteRects(rects.ToArray());
        var ids = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (ids != null) ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        data.Apply();
        importer.SaveAndReimport();
    }

    // The lowest drawn row of a rect (x, y from the picture's top-left), counted from the rect's bottom.
    static int LowestRow(string path, RectInt r)
    {
        var png = new Texture2D(2, 2);
        png.LoadImage(File.ReadAllBytes(path));
        int feet = 0;
        for (int y = 0; y < r.height; y++)
        {
            int py = png.height - r.y - r.height + y;   // GetPixel counts rows from the bottom
            bool solid = false;
            for (int x = r.x; x < r.x + r.width && !solid; x++) solid = png.GetPixel(x, py).a > 0.5f;
            if (solid) { feet = y; break; }
        }
        Object.DestroyImmediate(png);
        return feet;
    }

    static Sprite Piece(string name) =>
        AssetDatabase.LoadAllAssetsAtPath($"{Art}/{Pieces[name].sheet}.png").OfType<Sprite>().First(s => s.name == name);

    static Sprite Fx(string name) => AssetDatabase.LoadAllAssetsAtPath($"{Art}/Fx/{name}.png").OfType<Sprite>().First();

    static Sprite[] Frames(string name) => AssetDatabase.LoadAllAssetsAtPath($"{Art}/Fx/{name}.png").OfType<Sprite>()
        .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    static Tile FloorTile(string piece)
    {
        Directory.CreateDirectory($"{Art}/Tiles");
        AssetDatabase.Refresh();
        var path = $"{Art}/Tiles/{piece}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprite = Piece(piece);
        tile.colliderType = Tile.ColliderType.None;
        tile.flags = TileFlags.None;   // each cell keeps its own shade
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // ---------- Maps ----------

    [MenuItem("Tools/Battle Maps/Build Default Maps")]
    public static void BuildDefaultMaps()
    {
        ImportArt();
        BuildCrypt();
        BuildColosseum();
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleMapBuilder] Built Resources/BattleMaps/Dungeon/Dungeon_Crypt and Arena/Arena_Colosseum.");
    }

    // A crypt under the ground: a high brick wall with burial niches, the sarcophagus between two statues,
    // lanterns burning with a cold spirit flame, a ritual circle on the flagstones between the two teams.
    // Everything but the flames is dimmed, and the corners fall into darkness.
    static void BuildCrypt()
    {
        var m = new MapBuild("Dungeon_Crypt");
        var stone = new Color(0.42f, 0.45f, 0.56f);
        var prop = new Color(0.58f, 0.6f, 0.7f);
        var spirit = new Color(0.25f, 0.85f, 0.8f);

        m.Box(-16, 140, 672, 230, -1040, new Color(0.08f, 0.08f, 0.11f));   // mortar between the rounded slabs
        m.Floor(FloorTile("floor_slab"), new Color(0.46f, 0.49f, 0.6f), 0.08f, 1);
        m.Strip(Piece("wall_bricks"), -16, -2, 672, 136, -1008, stone);
        m.Strip(Piece("wall_foot"), -16, 134, 672, 27, -1008, stone);

        // burial niches with urns
        foreach (int x in new[] { 52, 172, 468, 588 })
        {
            Arch(m, x, 161, -1006, stone, new Color(0.03f, 0.03f, 0.06f));
            m.Put(x % 3 == 0 ? "urn" : "urn_tall", x, 160, -1005, prop * 0.7f);
        }
        m.Put("sarcophagus", 320, 186, null, prop);
        m.Put("statue", 262, 178, null, prop);
        m.Put("statue", 378, 178, null, prop, flip: true);
        foreach (int x in new[] { 112, 528 }) m.Lantern(x, 176, "FlameSpirit", spirit, prop);

        // the floor: the ritual circle between the teams, rubble, the crypt's leftovers along the walls
        m.Put("ring", 320, 268, -985, new Color(0.5f, 0.6f, 0.68f));
        m.Glow(320, 268, 150, new Color(0.1f, 0.35f, 0.35f));
        m.Put("coffin", 22, 214, null, prop * 0.9f);
        m.Put("barrel", 54, 200, null, prop);
        m.Put("pot", 78, 206, null, prop);
        m.Put("cross", 236, 196, null, prop * 0.9f);
        m.Put("gravestone", 404, 197, null, prop * 0.9f);
        m.Put("chest", 588, 206, null, prop);
        m.Put("crate_small", 618, 214, null, prop * 0.9f);
        m.Put("obelisk", 604, 262, null, prop * 0.85f);
        m.Put("rock_a", 300, 214, null, prop);
        m.Put("pebble", 342, 222, null, prop);
        m.Put("rock_c", 214, 312, null, prop);
        m.Put("pebble", 430, 318, null, prop);

        // in front of the monsters
        m.Put("pillar_broken", 24, 356, null, prop * 0.75f);
        m.Put("rock_b", 104, 352, null, prop * 0.75f);
        m.Put("ring_broken", 604, 358, null, prop * 0.75f);
        m.Put("rock_a", 520, 354, null, prop * 0.75f);

        m.Vignette(0.95f);
        m.Slots(700f, 890f);
        m.Save("Dungeon");
    }

    // A colosseum: two storeys of arcades for the crowd under an open sky, the podium wall with the
    // gladiators' gate between two statues and two braziers, a sand floor with the stone seal in the middle.
    static void BuildColosseum()
    {
        var m = new MapBuild("Arena_Colosseum");
        var far = new Color(0.8f, 0.74f, 0.66f);
        var near = new Color(0.95f, 0.88f, 0.78f);
        var wall = new Color(1f, 0.93f, 0.84f);
        var prop = new Color(1f, 0.96f, 0.9f);
        var fire = new Color(1f, 0.55f, 0.2f);

        m.Stretch(Fx("Sky"), -16, -2, 672, 40, -1025);
        // upper arcade (brick between the arches, dark inside them), a cornice over its foot
        m.Strip(Piece("wall_bricks"), -16, 20, 672, 66, -1022, far);
        for (int x = -20; x < 680; x += 80) Arch(m, x, 86, -1018, far, new Color(0.2f, 0.15f, 0.13f));
        m.Strip(Piece("wall_foot"), -16, 76, 672, 27, -1016, far);
        // lower arcade
        m.Strip(Piece("wall_bricks"), -16, 84, 672, 64, -1017, near);
        for (int x = 20; x < 680; x += 80) Arch(m, x, 148, -1014, near, new Color(0.24f, 0.18f, 0.15f));
        // podium wall around the sand, the gate in the middle
        m.Strip(Piece("wall_top"), -16, 134, 672, 27, -1011, wall);
        m.Strip(Piece("wall_foot"), -16, 158, 672, 27, -1011, wall);
        m.Box(300, 140, 40, 46, -1010, new Color(0.12f, 0.08f, 0.06f));
        m.Put("door", 320, 186, -1009, wall);
        m.Put("arch", 320, 187, -1008, wall);
        m.Put("statue", 252, 196, null, prop);
        m.Put("statue", 388, 196, null, prop, flip: true);
        foreach (int x in new[] { 168, 472 }) m.Lantern(x, 194, "FlameInferno", fire, prop);

        m.Floor(FloorTile("floor_plain"), new Color(0.98f, 0.82f, 0.6f), 0.015f, 2);
        m.Put("ring", 320, 268, -985, new Color(1f, 0.9f, 0.76f));

        // the arena's gear along the podium, stones on the sand
        m.Put("crate", 30, 220, null, prop);
        m.Put("barrel", 62, 214, null, prop);
        m.Put("crate_small", 92, 210, null, prop);
        m.Put("bench", 586, 212, null, prop);
        m.Put("barrel", 628, 226, null, prop);
        foreach (var (name, x, y) in new[] { ("pebble", 286, 222), ("rock_c", 362, 214), ("pebble", 120, 318),
                                             ("rock_c", 470, 322), ("pebble", 560, 276), ("pebble", 244, 300) })
            m.Put(name, x, y, null, new Color(1f, 0.92f, 0.8f));

        // in front of the monsters
        m.Put("crate", 16, 358, null, prop * 0.85f);
        m.Put("crate_small", 46, 358, null, prop * 0.85f);
        m.Put("rock_big", 616, 360, null, prop * 0.85f);

        m.Vignette(0.45f);
        m.Slots(705f, 895f);
        m.Save("Arena");
    }

    // An arch standing at (x, y) with the dark inside its opening drawn just behind it.
    static void Arch(MapBuild m, float x, float y, int order, Color tint, Color inside)
    {
        m.Box(x - 20, y - 46, 40, 46, order - 1, inside);
        m.Put("arch", x, y, order, tint);
    }

    class MapBuild
    {
        readonly GameObject root;
        readonly Transform props;

        public MapBuild(string name)
        {
            root = new GameObject(name);
            var cell = TileSize / PixelsPerUnit;
            root.AddComponent<Grid>().cellSize = new Vector3(cell, cell, 0f);
            root.AddComponent<BattleMap>();
            props = new GameObject("Props").transform;
            props.SetParent(root.transform, false);
        }

        // Art pixel (from the top-left of the 640 x 360 screen) to map-local units.
        static Vector3 Local(float ax, float ay) => new Vector3(ax * ArtPixel - 960f, 540f - ay * ArtPixel, 0f) / ScreenPerUnit;

        static int OrderAt(float ay) => Mathf.RoundToInt(ay * ArtPixel / 10f);

        SpriteRenderer Renderer(string name, Sprite sprite, float ax, float ay, int order, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(props, false);
            go.transform.localPosition = Local(ax, ay);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = tint;
            return sr;
        }

        // A prop with its feet at (ax, ay); sorted by its feet unless an order is given.
        public SpriteRenderer Put(string piece, float ax, float ay, int? order, Color tint, bool flip = false)
        {
            var sr = Renderer(piece, Piece(piece), ax, ay, order ?? OrderAt(ay), tint);
            sr.flipX = flip;
            return sr;
        }

        // A sprite repeated over a w x h area whose top-left is (ax, ay).
        public void Strip(Sprite sprite, float ax, float ay, float w, float h, int order, Color tint)
        {
            var sr = Renderer(sprite.name, sprite, ax, ay, order, tint);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(w, h) * ArtPixel / ScreenPerUnit;
        }

        public void Box(float ax, float ay, float w, float h, int order, Color color) => Strip(Fx("White"), ax, ay, w, h, order, color);

        // A smooth picture (the sky) stretched over a w x h area whose top-left is (ax, ay).
        public void Stretch(Sprite sprite, float ax, float ay, float w, float h, int order)
        {
            var sr = Renderer(sprite.name, sprite, ax + w / 2f, ay + h / 2f, order, Color.white);
            sr.transform.localScale = new Vector3(w * ArtPixel / ScreenPerUnit / sprite.bounds.size.x, h * ArtPixel / ScreenPerUnit / sprite.bounds.size.y, 1f);
        }

        // Soft light added over the scenery (under the monsters and props), `size` art pixels across.
        public void Glow(float ax, float ay, float size, Color color)
        {
            var sprite = Fx("Glow");
            var sr = Renderer("Glow", sprite, ax, ay, -960, color);
            sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);
            sr.transform.localScale = Vector3.one * (size * ArtPixel / ScreenPerUnit / sprite.bounds.size.x);
        }

        // A stone lantern with a flame burning on top and its light on the wall and floor around it.
        public void Lantern(float ax, float ay, string flame, Color light, Color tint)
        {
            var post = Put("lantern", ax, ay, null, tint);
            var frames = Frames(flame);
            var sr = Renderer(flame, frames[0], ax, ay - 66f, post.sortingOrder + 1, Color.white);
            sr.transform.localScale = Vector3.one * 0.5f;   // the effect is drawn at twice the scenery's pixel size
            var loop = sr.gameObject.AddComponent<SpriteLoop>();
            loop.frames = frames;
            loop.fps = 30f;
            Glow(ax, ay - 60f, 150f, light * 0.55f);
            Glow(ax, ay - 60f, 60f, light * 0.5f);
        }

        // The floor tilemap under everything, from behind the wall's foot to below the screen; every cell
        // is shaded a little differently (`seed` keeps the pattern between rebuilds).
        public void Floor(Tile tile, Color tint, float spread, int seed)
        {
            var go = new GameObject("Floor");
            go.transform.SetParent(root.transform, false);
            var tm = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = -1030;
            var random = new System.Random(seed);
            // cell (i, j) covers art x 320+32i .. +32 and y 180-32(j+1) .. 180-32j
            for (int i = -11; i < 11; i++)
            for (int j = -7; j < 1; j++)
            {
                var at = new Vector3Int(i, j, 0);
                tm.SetTile(at, tile);
                float k = 1f + ((float)random.NextDouble() * 2f - 1f) * spread;
                tm.SetColor(at, new Color(tint.r * k, tint.g * k, tint.b * k));
            }
        }

        // Darkens the screen's edges over the scenery and the monsters (the HUD stays on top).
        public void Vignette(float strength)
        {
            var sprite = Fx("Vignette");
            var sr = Renderer("Vignette", sprite, 320f, 180f, 300, new Color(0f, 0f, 0f, strength));
            sr.transform.localScale = new Vector3(1920f / ScreenPerUnit / sprite.bounds.size.x * 1.15f, 1080f / ScreenPerUnit / sprite.bounds.size.y * 1.15f, 1f);
        }

        // Where the monsters stand, as BattleView always had it: two in front (x 640) at the top and bottom
        // of the floor band, one behind (x 380) halfway; the enemies mirrored. Screen pixels at 1080p.
        public void Slots(float top, float bottom)
        {
            var map = root.GetComponent<BattleMap>();
            var slots = new GameObject("Slots").transform;
            slots.SetParent(root.transform, false);
            var feet = new[] { new Vector2(640f, top), new Vector2(640f, bottom), new Vector2(380f, (top + bottom) / 2f) };
            for (int i = 0; i < 3; i++)
            {
                map.playerSlots[i] = Marker($"P{i + 1}", feet[i].x, feet[i].y);
                map.enemySlots[i] = Marker($"E{i + 1}", 1920f - feet[i].x, feet[i].y);
            }

            Transform Marker(string name, float px, float py)
            {
                var t = new GameObject(name).transform;
                t.SetParent(slots, false);
                t.localPosition = Local(px / ArtPixel, py / ArtPixel);
                return t;
            }
        }

        public void Save(string mode)
        {
            var dir = $"{MapDir}/{mode}";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/{root.name}.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
