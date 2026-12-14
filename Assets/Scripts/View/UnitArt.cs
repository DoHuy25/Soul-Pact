using System.Collections.Generic;
using UnityEngine;

public static class UnitArt
{
    static readonly Dictionary<Sprite, Sprite> portraits = new Dictionary<Sprite, Sprite>();
    static Material grayscale;
    static readonly Dictionary<Sprite, Rect> bodies = new Dictionary<Sprite, Rect>();
    static Dictionary<string, Rect> baked;

    // Body rects measured in the editor (Editor/UnitBodyBaker -> Resources/UnitBodies.txt), one
    // line per idle animation: "<texture>/<first sprite> x y w h". Reading the sprite sheets back
    // from the GPU at runtime froze the codex for a moment, since it shows every monster at once.
    public static string BakeKey(Sprite first) => first.texture.name + "/" + first.name;

    static Dictionary<string, Rect> Baked()
    {
        if (baked != null) return baked;
        baked = new Dictionary<string, Rect>();
        var text = Resources.Load<TextAsset>("UnitBodies");
        if (text == null) return baked;
        foreach (var line in text.text.Split('\n'))
        {
            var parts = line.Trim().Split(' ');
            if (parts.Length != 5) continue;
            if (float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) &&
                float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) &&
                w > 0f && h > 0f)
                baked[parts[0]] = new Rect(x, y, w, h);
        }
        Resources.UnloadAsset(text);
        return baked;
    }

    // Black-and-white UI material (Resources/Shaders/UIGrayscale.shader), made once. Used for
    // monsters the player doesn't own yet.
    public static Material Grayscale()
    {
        if (grayscale == null)
        {
            var shader = Resources.Load<Shader>("Shaders/UIGrayscale");
            if (shader != null) grayscale = new Material(shader) { name = "UI Grayscale" };
        }
        return grayscale;
    }

    // Icon for cards and the turn bar: an animation frame cropped to the area around the body.
    // Cached, so asking again for the same frame returns the same sprite.
    public static Sprite Portrait(Sprite frame)
    {
        if (frame == null) return null;
        if (portraits.TryGetValue(frame, out var cached) && cached != null) return cached;
        // A square around the painted body (callers pass an idle clip's first frame, so Body gives the
        // whole clip's body), kept inside the frame - a crop outside it makes Sprite.Create throw.
        Rect r = frame.rect;
        Rect body = Body(new[] { frame });
        float size = Mathf.Min(Mathf.Max(body.width, body.height) + 4f, Mathf.Min(r.width, r.height));
        float x = Mathf.Clamp(body.center.x - size / 2f, 0f, r.width - size);
        float y = Mathf.Clamp(body.center.y - size / 2f, 0f, r.height - size);
        var crop = new Rect(r.x + Mathf.Round(x), r.y + Mathf.Round(y), Mathf.Round(size), Mathf.Round(size));
        var sprite = Sprite.Create(frame.texture, crop, new Vector2(0.5f, 0.5f), frame.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        portraits[frame] = sprite;
        return sprite;
    }

    // The painted part of an animation (alpha > 0) over all its frames, in pixels inside the frame
    // (origin bottom-left). The sheet isn't CPU-readable, so it is copied once through a render
    // texture. Falls back to the whole frame if that fails. Cached per first frame.
    public static Rect Body(Sprite[] frames)
    {
        var first = frames[0];
        if (bodies.TryGetValue(first, out var cached)) return cached;
        if (Baked().TryGetValue(BakeKey(first), out var pre)) { bodies[first] = pre; return pre; }
        Rect whole = new Rect(0f, 0f, first.rect.width, first.rect.height);
        Rect result = whole;
        var tex = first.texture;
        RenderTexture rt = null;
        Texture2D copy = null;
        var previous = RenderTexture.active;
        try
        {
            rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            copy.Apply();
            var px = copy.GetPixels32();
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (var f in frames)
            {
                var r = f.rect;
                for (int y = (int)r.y; y < (int)r.yMax; y++)
                for (int x = (int)r.x; x < (int)r.xMax; x++)
                {
                    if (px[y * tex.width + x].a < 24) continue;
                    int fx = x - (int)r.x, fy = y - (int)r.y;
                    if (fx < minX) minX = fx;
                    if (fx > maxX) maxX = fx;
                    if (fy < minY) minY = fy;
                    if (fy > maxY) maxY = fy;
                }
            }
            if (maxX >= minX && maxY >= minY) result = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[UnitArt] Could not measure {first.name}: {e.Message}");
        }
        finally
        {
            RenderTexture.active = previous;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (copy != null) Object.Destroy(copy);
        }
        bodies[first] = result;
        return result;
    }
}
