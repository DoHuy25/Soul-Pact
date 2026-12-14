// Tools > Battle Maps > Import Map Art: sets up the two art packs for building maps:
//   Tiny Swords (Assets/Sprites/TinySwords, 64 px tiles) at 54 pixels per unit: one art pixel = two screen
//     pixels at 1080p (the camera is 10 units tall). Used by the arena.
//   Ancient Ruins (Assets/Sprites/AncientRuins, 32 px tiles) at 36 pixels per unit: one art pixel = three
//     screen pixels. Used by the dungeon.
//   Animation strips are cut into frames, every tileset cell gets a Tile asset and each tileset a Tile
//   Palette (Palettes/ of each pack) for painting maps by hand (Window > 2D > Tile Palette).
// Tools > Battle Maps > Build Default Maps: imports, then (re)builds the shipped maps as prefabs in
//   Resources/BattleMaps/<Arena|Dungeon>. A rebuild overwrites hand edits to those prefabs; to keep a
//   hand-made map, duplicate the prefab under another name in the same folder (every prefab there is used).
//
// Map coordinates: the map's origin is the centre of the screen. Cell (i, j) of a map with cells of c screen
// px covers screen x 960+c*i .. 960+c*(i+1) and, from the top, y 540-c*(j+1) .. 540-c*j
// (c = 128 for Tiny Swords, 96 for Ancient Ruins).
// Props are placed by their feet in 1920x1080 screen pixels and sorted like the monsters (order = y / 10),
// so a prop higher on screen is drawn behind a monster and one lower in front of it.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class BattleMapBuilder
{
    const string Art = "Assets/Sprites/TinySwords";
    const string TileDir = Art + "/Tiles";
    const string PaletteDir = Art + "/Palettes";
    const string MapDir = "Assets/Resources/BattleMaps";
    const string Ruins = "Assets/Sprites/AncientRuins";

    public const float PixelsPerUnit = 54f;      // Tiny Swords
    const float Cell = 64f / PixelsPerUnit;      // one Tiny Swords tile in world units
    const float RuinsPixelsPerUnit = 36f;
    const float RuinsCell = 32f / RuinsPixelsPerUnit;
    const float ScreenPerUnit = 108f;            // 1080p screen pixels per world unit

    // Animation strips: frames laid out left to right.
    static readonly Dictionary<string, int> FrameCounts = new Dictionary<string, int>
    {
        { "Tree1", 8 }, { "Tree2", 8 }, { "Tree3", 8 }, { "Tree4", 8 },
        { "Bushe1", 8 }, { "Bushe2", 8 }, { "Bushe3", 8 }, { "Bushe4", 8 },
        { "Water_Rocks_01", 16 }, { "Water_Rocks_02", 16 }, { "Water_Rocks_03", 16 }, { "Water_Rocks_04", 16 },
        { "Water_Foam", 16 }, { "Sheep_Idle", 6 },
        { "Altar", 39 }, { "Particles", 16 },
    };

    // Ancient Ruins props atlas: name -> rect in the picture (x, y from the top-left, w, h).
    static readonly (string name, RectInt rect)[] RuinsProps =
    {
        ("tree_gold", new RectInt(10, 2, 101, 182)), ("tree_brown", new RectInt(138, 2, 101, 182)),
        ("bush", new RectInt(265, 65, 50, 30)), ("plant", new RectInt(324, 70, 18, 22)), ("fern", new RectInt(356, 67, 27, 29)),
        ("pedestal_tall", new RectInt(263, 114, 53, 76)), ("pedestal", new RectInt(327, 129, 51, 60)),
        ("pedestal_low", new RectInt(389, 148, 53, 42)), ("tower", new RectInt(359, 194, 144, 189)),
        ("pillar_broken", new RectInt(205, 209, 36, 71)), ("wall_broken", new RectInt(259, 235, 90, 48)),
        ("slab_a", new RectInt(141, 200, 41, 21)), ("slab_b", new RectInt(135, 227, 47, 27)), ("slab_c", new RectInt(138, 264, 38, 20)),
        ("pebble_a", new RectInt(42, 199, 17, 10)), ("pebble_b", new RectInt(71, 232, 18, 12)),
        ("fountain", new RectInt(83, 294, 123, 119)),
    };

    // ---------- Import ----------

    [MenuItem("Tools/Battle Maps/Import Map Art")]
    public static void ImportArt()
    {
        ImportTinySwords();
        ImportRuins();
        Debug.Log("[BattleMapBuilder] Map art imported.");
    }

    static void ImportTinySwords()
    {
        if (!Directory.Exists(Art)) throw new System.Exception($"missing folder {Art}");
        foreach (var path in Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            bool centred = name.StartsWith("Tilemap_color") || name.StartsWith("Water_") || name.StartsWith("Clouds") || name == "Shadow";
            if (name.StartsWith("Tilemap_color")) SliceGrid(path, PixelsPerUnit, 64, 64, true);
            else SliceGrid(path, PixelsPerUnit, 0, 0, centred);
        }
        for (int k = 1; k <= 5; k++) MakeTiles(k);
        AssetDatabase.SaveAssets();
        for (int k = 1; k <= 5; k++)
        {
            var tiles = Tiles(k);
            var cells = new Dictionary<Vector2Int, TileBase> { { new Vector2Int(4, 1), Water } };
            for (int c = 0; c < 9; c++)
            for (int r = 0; r < 6; r++)
                if (tiles[c, r] != null) cells[new Vector2Int(c, r)] = tiles[c, r];
            MakePalette(PaletteDir, $"TinySwords color{k}", Cell, cells);
        }
    }

    static void ImportRuins()
    {
        if (!Directory.Exists(Ruins)) throw new System.Exception($"missing folder {Ruins}");
        foreach (var file in new[] { "Terrain", "Wall" }) SliceGrid($"{Ruins}/{file}.png", RuinsPixelsPerUnit, 32, 32, true);
        SliceGrid($"{Ruins}/Altar.png", RuinsPixelsPerUnit, 0, 0, false);
        SliceGrid($"{Ruins}/Particles.png", RuinsPixelsPerUnit, 0, 0, true);
        var atlas = $"{Ruins}/Props.png";
        Slice(atlas, RuinsPixelsPerUnit, RuinsProps.Select(p => (p.name, p.rect, new Vector2(Mathf.Floor(p.rect.width / 2f) / p.rect.width,
            Feet(atlas, p.rect) / (float)p.rect.height))).ToList());
        foreach (var file in new[] { "Terrain", "Wall" })
        {
            var cells = RuinsTiles(file);
            AssetDatabase.SaveAssets();
            MakePalette($"{Ruins}/Palettes", $"AncientRuins {file}", RuinsCell, cells.ToDictionary(kv => kv.Key, kv => (TileBase)kv.Value));
        }
    }

    // Slices a picture into a grid of cw x ch cells (0 = frames of the whole height, counted by FrameCounts).
    // Props stand on their lowest drawn pixel (the art does not always reach the frame's bottom).
    static void SliceGrid(string path, float ppu, int cw, int ch, bool centred)
    {
        ((TextureImporter)AssetImporter.GetAtPath(path)).GetSourceTextureWidthAndHeight(out int w, out int h);
        if (cw == 0)
        {
            ch = h;
            cw = w / (FrameCounts.TryGetValue(Path.GetFileNameWithoutExtension(path), out var n) ? n : 1);
        }
        var pivot = centred ? new Vector2(0.5f, 0.5f)
            : new Vector2(Mathf.Floor(cw / 2f) / cw, Feet(path, new RectInt(0, 0, w, ch)) / (float)ch);
        var baseName = Path.GetFileNameWithoutExtension(path);
        var cells = new List<(string, RectInt, Vector2)>();
        for (int row = 0; row < h / ch; row++)
        for (int col = 0; col < w / cw; col++)
            cells.Add(($"{baseName}_{cells.Count}", new RectInt(col * cw, row * ch, cw, ch), pivot));
        Slice(path, ppu, cells);
    }

    // Pixel import and the given sprites (rects from the picture's top-left), keeping sprite ids on re-runs.
    static void Slice(string path, float ppu, List<(string name, RectInt rect, Vector2 pivot)> cells)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(w, h)));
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

    // Sprites of a Tiny Swords file (path under TinySwords, no extension), in slice order.
    static Sprite[] Sprites(string file) => SpritesAt($"{Art}/{file}.png");

    static Sprite[] SpritesAt(string path)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out var i) ? i : 0).ToArray();
        if (sprites.Length == 0) throw new System.Exception($"no sprites in {path} (run Import Map Art)");
        return sprites;
    }

    static Sprite RuinsProp(string name) =>
        AssetDatabase.LoadAllAssetsAtPath($"{Ruins}/Props.png").OfType<Sprite>().First(s => s.name == name);

    // One Tile per non-empty 32x32 cell of an Ancient Ruins tileset: Tiles/<file>_<id>.asset, keyed by
    // (column, row) of the picture. The id is the Tiled tile id (row * columns + column).
    static Dictionary<Vector2Int, Tile> RuinsTiles(string file)
    {
        var dir = $"{Ruins}/Tiles";
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        var path = $"{Ruins}/{file}.png";
        var png = new Texture2D(2, 2);
        png.LoadImage(File.ReadAllBytes(path));
        int cols = png.width / 32;
        var sprites = SpritesAt(path);
        var cells = new Dictionary<Vector2Int, Tile>();
        for (int i = 0; i < sprites.Length; i++)
        {
            int col = i % cols, row = i / cols;
            if (Empty(png, col * 32, png.height - (row + 1) * 32, 32)) continue;
            cells[new Vector2Int(col, row)] = MakeTile($"{dir}/{file}_{i}.asset", sprites[i]);
        }
        Object.DestroyImmediate(png);
        return cells;
    }

    static Tile RuinsTile(string file, int id) => AssetDatabase.LoadAssetAtPath<Tile>($"{Ruins}/Tiles/{file}_{id}.asset");

    static Tile MakeTile(string path, Sprite sprite)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // One Tile per non-empty 64x64 cell of Tilemap_colorK: Tiles/colorK/cK_<col>_<row>.asset.
    static void MakeTiles(int k)
    {
        var dir = $"{TileDir}/color{k}";
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        var png = new Texture2D(2, 2);
        png.LoadImage(File.ReadAllBytes($"{Art}/Tileset/Tilemap_color{k}.png"));
        var sprites = Sprites($"Tileset/Tilemap_color{k}");
        for (int i = 0; i < sprites.Length; i++)
        {
            int col = i % 9, row = i / 9;
            if (Empty(png, col * 64, png.height - (row + 1) * 64, 64)) continue;
            MakeTile($"{dir}/c{k}_{col}_{row}.asset", sprites[i]);
        }
        Object.DestroyImmediate(png);
        MakeTile($"{TileDir}/water.asset", Sprites("Tileset/Water_Background_color")[0]);   // the water: one plain tile
    }

    // The lowest drawn row of a rect (x, y from the picture's top-left), counted from the rect's bottom.
    static int Feet(string path, RectInt r)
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

    static bool Empty(Texture2D tex, int x0, int y0, int size)
    {
        for (int y = y0; y < y0 + size; y += 2)
        for (int x = x0; x < x0 + size; x += 2)
            if (tex.GetPixel(x, y).a > 0.1f) return false;
        return true;
    }

    static Tile[,] Tiles(int k)
    {
        var t = new Tile[9, 6];
        for (int c = 0; c < 9; c++)
        for (int r = 0; r < 6; r++)
            t[c, r] = AssetDatabase.LoadAssetAtPath<Tile>($"{TileDir}/color{k}/c{k}_{c}_{r}.asset");
        return t;
    }

    static Tile Water => AssetDatabase.LoadAssetAtPath<Tile>($"{TileDir}/water.asset");

    // A Tile Palette laid out like the tileset picture (cells keyed by column, row from the top), for
    // Window > 2D > Tile Palette.
    static void MakePalette(string dir, string name, float cell, Dictionary<Vector2Int, TileBase> cells)
    {
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        var path = $"{dir}/{name}.prefab";
        if (!File.Exists(path))
        {
            var created = UnityEditor.Tilemaps.GridPaletteUtility.CreateNewPalette(dir, name,
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Manual, new Vector3(cell, cell, 0f),
                GridLayout.CellSwizzle.XYZ);
            if (created == null) { Debug.LogWarning($"[BattleMapBuilder] could not create palette {path}"); return; }
            path = AssetDatabase.GetAssetPath(created);
        }
        var root = PrefabUtility.LoadPrefabContents(path);
        var tm = root.GetComponentInChildren<Tilemap>();
        tm.ClearAllTiles();
        foreach (var kv in cells) tm.SetTile(new Vector3Int(kv.Key.x, -kv.Key.y, 0), kv.Value);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ---------- Maps ----------

    [MenuItem("Tools/Battle Maps/Build Default Maps")]
    public static void BuildDefaultMaps()
    {
        ImportArt();
        BuildArena();
        BuildRuins();
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleMapBuilder] Built Resources/BattleMaps/Arena/Arena_Castle and Dungeon/Dungeon_Ruins.");
    }

    // A castle courtyard: dry grass field, the red castle and its towers behind, wooded cliffs on both
    // sides, the sea along the bottom edge.
    static void BuildArena()
    {
        var m = new MapBuild("Arena_Castle", Cell, 2);
        var ground = Tiles(4);
        var high = Tiles(1);
        m.FillWater(-16, -9, 15, 9);
        m.Ground(ground, new RectInt(-13, -4, 26, 12));
        m.Plateau(high, new RectInt(-13, 1, 9, 7), false);
        m.Plateau(high, new RectInt(4, 1, 9, 7), false);

        // behind the field
        m.Prop("Buildings/Red/Tower", 560, 425);
        m.Prop("Buildings/Red/Tower", 1360, 425);
        m.Prop("Buildings/Red/Castle", 960, 445);
        m.Prop("Buildings/Red/House1", 250, 300);
        m.Prop("Buildings/Red/Barracks", 1700, 310);
        foreach (var (x, y, f) in new[] { (60, 220, "Tree1"), (440, 230, "Tree2"), (110, 390, "Tree2"), (1560, 250, "Tree1"),
                                          (1880, 210, "Tree2"), (1820, 400, "Tree1"), (500, 120, "Tree1"), (1500, 110, "Tree2") })
            m.Prop("Trees/" + f, x, y);
        m.Prop("Decorations/Rock2", 860, 585);
        m.Prop("Decorations/Rock1", 1110, 600);
        m.Prop("Trees/Stump_2", 1000, 560);
        m.Prop("Props/Sheep_Idle", 760, 520);
        m.Prop("Props/Sheep_Idle", 1090, 470, flip: true);

        // in front of the monsters
        m.Prop("Decorations/Bushe1", 110, 1010);
        m.Prop("Decorations/Bushe3", 280, 1030);
        m.Prop("Decorations/Bushe2", 1800, 1020);
        m.Prop("Decorations/Water_Rocks_01", 700, 1072);
        m.Prop("Decorations/Water_Rocks_03", 1420, 1074);

        m.Cloud("Decorations/Clouds_01", 300, 20, 0.12f);
        m.Slots(705f, 895f);
        m.Save("Arena");
    }

    // Ancient ruins: a raised stone terrace along the back, the sunken altar in the middle with its stairs
    // coming down to the grass where the monsters fight, a brick shrine and a fountain at the sides.
    // The dark-grass shading is the pack's own example map (rows 4-18 of its "terrain1" layer, Tiled ids).
    static readonly string[] RuinsShading =
    {
        "128 130 131 91 130 128 95 0 55 19 165 165 128 130 128 271 95 20 19 131",
        "91 58 21 56 95 164 166 0 164 166 0 20 56 58 56 201 58 19 23 59",
        "19 165 128 130 23 22 0 55 22 0 0 91 237 201 93 236 163 58 19 23",
        "166 0 91 95 127 23 21 56 95 55 59 91 201 202 93 275 202 202 95 164",
        "20 21 19 166 0 91 238 272 58 56 58 56 272 201 130 128 271 93 58 59",
        "56 92 95 0 20 56 236 203 93 130 165 128 202 238 58 56 203 130 128 95",
        "238 163 95 0 91 163 199 130 165 166 0 91 201 93 238 130 165 23 56 95",
        "128 203 58 59 164 128 130 131 0 0 0 91 200 201 236 95 0 127 128 95",
        "91 274 238 95 0 91 95 0 0 0 0 91 93 200 93 95 55 59 127 131",
        "56 274 235 95 20 56 58 21 21 22 0 91 237 275 272 95 91 58 21 21",
        "201 199 275 95 91 93 199 272 239 58 21 56 200 239 163 58 56 239 163 275",
        "237 130 165 131 91 163 93 130 165 165 128 130 165 165 128 200 130 165 165 165",
        "92 95 0 0 91 275 130 131 0 20 56 58 22 0 127 128 95 0 0 0",
        "130 166 0 0 91 130 166 0 0 91 235 203 95 0 0 91 58 22 0 0",
        "95 0 55 22 164 166 55 59 55 56 201 93 58 59 0 164 128 95 0 0",
    };

    static void BuildRuins()
    {
        var m = new MapBuild("Dungeon_Ruins", RuinsCell, 3);
        var ground = m.Layer("Ground", -990);
        var shade = m.Layer("Shading", -985);
        var wall = m.Layer("Wall", -980);
        var grass = RuinsTile("Terrain", 17);
        // 20 x 11.25 cells are on screen (96 px each); 26 x 15 covers wider screens too
        for (int i = -13; i < 13; i++)
        for (int j = -8; j < 7; j++)
            ground.SetTile(new Vector3Int(i, j, 0), grass);
        for (int r = 0; r < RuinsShading.Length; r++)
        {
            var ids = RuinsShading[r].Split(' ').Select(int.Parse).ToArray();
            for (int c = 0; c < ids.Length; c++)
                if (ids[c] > 0) shade.SetTile(new Vector3Int(c - 10, 6 - r, 0), RuinsTile("Terrain", ids[c] - 1));
        }
        // the terrace: its top from row 3 up, the two-tile front wall on rows 2 and 1 (screen y 252-444)
        for (int i = -13; i < 13; i++)
        {
            for (int j = 3; j < 7; j++) wall.SetTile(new Vector3Int(i, j, 0), RuinsTile("Wall", 22));
            wall.SetTile(new Vector3Int(i, 2, 0), RuinsTile("Wall", 42));
            wall.SetTile(new Vector3Int(i, 1, 0), RuinsTile("Wall", 52));
        }

        // on the terrace
        m.Place(SpritesAt($"{Ruins}/Altar.png"), 960, 474, fps: 10);
        m.Place(RuinsProp("tree_gold"), 210, 245);
        m.Place(RuinsProp("tree_brown"), 1740, 240);
        m.Place(RuinsProp("pedestal_tall"), 540, 240);
        m.Place(RuinsProp("pedestal"), 1395, 235);
        m.Place(RuinsProp("bush"), 420, 150);
        m.Place(RuinsProp("plant"), 1530, 180);

        // the field's sides and the gaps between the teams
        m.Place(RuinsProp("tower"), 90, 640);
        m.Place(RuinsProp("fountain"), 1800, 650);
        m.Place(RuinsProp("pillar_broken"), 1600, 560);
        m.Place(RuinsProp("slab_b"), 830, 590);
        m.Place(RuinsProp("slab_a"), 1080, 620);
        m.Place(RuinsProp("pebble_a"), 960, 700);
        m.Place(RuinsProp("pebble_b"), 1150, 560);
        m.Place(RuinsProp("fern"), 300, 560);

        // in front of the monsters
        m.Place(RuinsProp("wall_broken"), 180, 1010);
        m.Place(RuinsProp("bush"), 1760, 1000);
        m.Place(RuinsProp("slab_c"), 1500, 1040);

        // drifting leaves and sparkles over everything
        var particles = SpritesAt($"{Ruins}/Particles.png");
        foreach (var (x, y) in new[] { (300, 330), (760, 180), (1250, 420), (1650, 300), (560, 880), (1380, 760) })
            m.Place(particles, x, y, fps: 10).sortingOrder = 400;

        m.Slots(700f, 890f);
        m.Save("Dungeon");
    }

    class MapBuild
    {
        readonly GameObject root;
        readonly Transform props;
        readonly float cell;
        readonly int artPixel;                   // screen pixels per art pixel: positions snap to it
        readonly Dictionary<string, Tilemap> layers = new Dictionary<string, Tilemap>();
        readonly List<Vector2Int> foamAt = new List<Vector2Int>();

        public MapBuild(string name, float cell, int artPixel)
        {
            this.cell = cell;
            this.artPixel = artPixel;
            root = new GameObject(name);
            root.AddComponent<Grid>().cellSize = new Vector3(cell, cell, 0f);
            root.AddComponent<BattleMap>();
            props = new GameObject("Props").transform;
            props.SetParent(root.transform, false);
        }

        // The Tilemap layer of that name, made on first use, drawn at `order` (every layer is under the props).
        public Tilemap Layer(string name, int order)
        {
            if (layers.TryGetValue(name, out var tm)) return tm;
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            tm = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return layers[name] = tm;
        }

        Tilemap water => Layer("Water", -1000);
        Tilemap ground => Layer("Ground", -990);
        Tilemap high => Layer("Plateau", -980);

        public void FillWater(int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                water.SetTile(new Vector3Int(x, y, 0), Water);
        }

        // Flat grass: the tileset's left block (a 3x3 nine-slice, column 3 for one tile wide, row 3 for one
        // tile tall). The rim touching the sea gets animated foam under it.
        public void Ground(Tile[,] t, RectInt r)
        {
            for (int x = r.xMin; x < r.xMax; x++)
            for (int y = r.yMin; y < r.yMax; y++)
            {
                ground.SetTile(new Vector3Int(x, y, 0), t[Col(r, x, 0, 3), Row(r, y)]);
                if (y == r.yMin || x == r.xMin || x == r.xMax - 1) Foam(x, y);
            }
        }

        // A raised plateau: the right block's nine-slice on top, a row of cliff under its bottom edge.
        public void Plateau(Tile[,] t, RectInt r, bool overWater)
        {
            for (int x = r.xMin; x < r.xMax; x++)
            {
                for (int y = r.yMin; y < r.yMax; y++)
                    high.SetTile(new Vector3Int(x, y, 0), t[Col(r, x, 5, 8), Row(r, y)]);
                high.SetTile(new Vector3Int(x, r.yMin - 1, 0), t[Col(r, x, 5, 8), overWater ? 5 : 4]);
                if (overWater) Foam(x, r.yMin - 1);
            }
        }

        static int Col(RectInt r, int x, int first, int single) =>
            r.width == 1 ? single : x == r.xMin ? first : x == r.xMax - 1 ? first + 2 : first + 1;

        static int Row(RectInt r, int y) =>
            r.height == 1 ? 3 : y == r.yMax - 1 ? 0 : y == r.yMin ? 2 : 1;

        void Foam(int x, int y)
        {
            var at = new Vector2Int(x, y);
            if (foamAt.Contains(at)) return;
            foamAt.Add(at);
            var frames = Sprites("Tileset/Water_Foam");
            var go = new GameObject($"Foam {x},{y}");
            go.transform.SetParent(props, false);
            go.transform.localPosition = new Vector3((x + 0.5f) * cell, (y + 0.5f) * cell, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = -995;
            go.AddComponent<SpriteLoop>().frames = frames;
        }

        // Screen pixel (from the top-left of 1920x1080) to map-local units, snapped to whole art pixels.
        Vector3 Local(float px, float py) =>
            new Vector3(Mathf.Round(px / artPixel) * artPixel - 960f, 540f - Mathf.Round(py / artPixel) * artPixel, 0f) / ScreenPerUnit;

        // A Tiny Swords prop (path under TinySwords) with its feet at screen pixel (px, py).
        public SpriteRenderer Prop(string file, float px, float py, bool flip = false) => Place(Sprites(file), px, py, flip);

        public SpriteRenderer Place(Sprite sprite, float px, float py) => Place(new[] { sprite }, px, py);

        // A prop with its feet at screen pixel (px, py), sorted like the monsters; several frames play as a loop.
        public SpriteRenderer Place(Sprite[] frames, float px, float py, bool flip = false, float fps = 8f)
        {
            var name = frames[0].name;
            var go = new GameObject(frames.Length > 1 ? name.Substring(0, name.LastIndexOf('_')) : name);
            go.transform.SetParent(props, false);
            go.transform.localPosition = Local(px, py);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.flipX = flip;
            sr.sortingOrder = Mathf.RoundToInt(py / 10f);
            if (frames.Length > 1)
            {
                var loop = go.AddComponent<SpriteLoop>();
                loop.frames = frames;
                loop.fps = fps;
            }
            return sr;
        }

        // A cloud over everything near the top of the screen, drifting right and wrapping around.
        public void Cloud(string file, float px, float py, float speed)
        {
            var sr = Prop(file, px, py);
            sr.sortingOrder = 400;
            sr.color = new Color(1f, 1f, 1f, 0.6f);
            var drift = sr.gameObject.AddComponent<Drift>();
            drift.speed = speed;
            drift.minX = -15f;
            drift.maxX = 15f;
            drift.pixelsPerUnit = PixelsPerUnit;
        }

        // Where the monsters stand, as BattleView always had it: two in front (x 640) at the top and bottom
        // of the floor band, one behind (x 380) halfway; the enemies mirrored.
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
                t.localPosition = Local(px, py);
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
