using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Measures the painted area of every monster's idle animation once, in the editor, and saves it
// to Resources/UnitBodies.txt for UnitArt.Body. Runs by itself after a script reload when the
// table is missing or a monster was added; also Tools > Bake Monster Body Sizes.
[InitializeOnLoad]
static class UnitBodyBaker
{
    const string OutPath = "Assets/Resources/UnitBodies.txt";

    static UnitBodyBaker()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (NeedsBake()) Bake();
        };
    }

    static IEnumerable<MonsterData> Monsters() =>
        AssetDatabase.FindAssets("t:MonsterData", new[] { "Assets/Data" })
            .Select(g => AssetDatabase.LoadAssetAtPath<MonsterData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(m => m != null && m.clips != null);

    static Sprite[] IdleFrames(MonsterData m)
    {
        var clip = m.clips.Find(c => c != null && c.name == "idle");
        return clip != null && clip.frames != null && clip.frames.Length > 0 && clip.frames[0] != null ? clip.frames : null;
    }

    static bool NeedsBake()
    {
        if (!File.Exists(OutPath)) return true;
        var keys = new HashSet<string>(File.ReadAllLines(OutPath).Select(l => l.Split(' ')[0]));
        return Monsters().Select(IdleFrames).Any(f => f != null && !keys.Contains(UnitArt.BakeKey(f[0])));
    }

    [MenuItem("Tools/Bake Monster Body Sizes")]
    public static void Bake()
    {
        var sb = new StringBuilder();
        var sheets = new Dictionary<string, Color32[]>();
        var sizes = new Dictionary<string, Vector2Int>();
        int count = 0;
        foreach (var m in Monsters())
        {
            var frames = IdleFrames(m);
            if (frames == null) continue;
            var tex = frames[0].texture;
            string path = AssetDatabase.GetAssetPath(tex);
            if (!sheets.TryGetValue(path, out var px))
            {
                var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!File.Exists(path) || !copy.LoadImage(File.ReadAllBytes(path))) { Object.DestroyImmediate(copy); continue; }
                px = copy.GetPixels32();
                sheets[path] = px;
                sizes[path] = new Vector2Int(copy.width, copy.height);
                Object.DestroyImmediate(copy);
            }
            var size = sizes[path];
            if (size.x != tex.width || size.y != tex.height) continue;   // imported smaller than the file: let the game measure it
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (var f in frames)
            {
                if (f == null) continue;
                var r = f.rect;
                for (int y = (int)r.y; y < (int)r.yMax; y++)
                for (int x = (int)r.x; x < (int)r.xMax; x++)
                {
                    if (px[y * size.x + x].a < 24) continue;
                    int fx = x - (int)r.x, fy = y - (int)r.y;
                    if (fx < minX) minX = fx;
                    if (fx > maxX) maxX = fx;
                    if (fy < minY) minY = fy;
                    if (fy > maxY) maxY = fy;
                }
            }
            if (maxX < minX) continue;
            sb.Append(UnitArt.BakeKey(frames[0])).Append(' ')
              .Append(minX.ToString(CultureInfo.InvariantCulture)).Append(' ')
              .Append(minY.ToString(CultureInfo.InvariantCulture)).Append(' ')
              .Append((maxX - minX + 1).ToString(CultureInfo.InvariantCulture)).Append(' ')
              .Append((maxY - minY + 1).ToString(CultureInfo.InvariantCulture)).Append('\n');
            count++;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        File.WriteAllText(OutPath, sb.ToString());
        AssetDatabase.ImportAsset(OutPath);
        Debug.Log($"[UnitBodyBaker] Measured {count} monsters -> {OutPath}");
    }
}
