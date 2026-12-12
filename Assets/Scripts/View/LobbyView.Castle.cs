using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lobby: the painted castle - buildings and their hover light, waving flags, fireflies, the caption.
public partial class LobbyView
{
    // ---------- Castle ----------

    static Sprite Art(string name) => UiKit.CastleArt(name);

    // Warm golden light on hover (signs and codex buttons).
    static ColorBlock Warm() => UiKit.Colors(Color.white, new Color(1.15f, 1.12f, 1f), new Color(0.85f, 0.85f, 0.85f), 1.2f);

    Image Layer(string name)
    {
        var sprite = Art(name);
        if (sprite == null) return null;
        var image = UiKit.NewImage(name, castle, Color.white);
        UiKit.Stretch(image.rectTransform, 0f);
        image.sprite = sprite;
        image.useSpriteMesh = true;   // draw only the opaque part (hover/glow/shade layers are mostly empty)
        image.raycastTarget = false;
        return image;
    }

    bool BuildCastle()
    {
        if (Art("hall_backdrop") == null)
        {
            Debug.LogWarning("[LobbyView] Resources/Castle/hall_*.png not found - showing plain buttons.");
            return false;
        }
        castle = UiKit.NewRect("Castle", canvasRoot);
        UiKit.Place(castle, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(ArtWidth, ArtHeight));

        Layer("hall_backdrop");
        BuildFlags();
        glowImage = Layer("hall_glow");
        // the glow pulses every frame: its own canvas, so the rest of the castle is not rebuilt each frame
        if (glowImage != null) glowImage.gameObject.AddComponent<Canvas>();
        foreach (var b in buildings)
        {
            b.Hover = Layer($"hall_{b.Id}_hover");
            if (b.Hover != null) b.Hover.enabled = false;
        }
        BuildFireflies();
        Layer("hall_shade");

        // Clickable areas follow each building's outline.
        foreach (var b in buildings)
        {
            float minX = b.Outline.Min(p => p.x), minY = b.Outline.Min(p => p.y);
            float maxX = b.Outline.Max(p => p.x), maxY = b.Outline.Max(p => p.y);
            var hit = UiKit.NewImage("Hotspot " + b.Name, castle, new Color(0f, 0f, 0f, 0f));
            var rt = hit.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(minX, -minY);
            rt.sizeDelta = new Vector2(maxX - minX, maxY - minY);
            var spot = hit.gameObject.AddComponent<CastleHotspot>();
            spot.Polygon = b.Outline.Select(p => new Vector2(p.x - minX, -(p.y - minY))).ToArray();
            var captured = b;
            spot.Enter = () => Hover(captured);
            spot.Exit = () => { if (hovered == captured) Hover(null); };
            spot.Click = () => { GameAudio.Play("click"); OpenBuilding(captured.Opens); };
        }
        return true;
    }

    // Waving flags: hall_flags.png holds one row of frames per flag, hall_flags.txt says where each
    // goes ("frames" on the first line, then "x y w h atlasX atlasY" per flag, pixels, y down).
    void BuildFlags()
    {
        var atlas = Art("hall_flags");
        var info = Resources.Load<TextAsset>("Castle/hall_flags");
        if (atlas == null || info == null) return;
        var tex = atlas.texture;
        // flags change frame all the time: one canvas of their own (see glow)
        var flagLayer = UiKit.NewRect("Flags", castle);
        UiKit.Stretch(flagLayer, 0f);
        flagLayer.gameObject.AddComponent<Canvas>();
        var lines = info.text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
        int frameCount = int.Parse(lines[0]);
        for (int i = 1; i < lines.Length; i++)
        {
            var v = lines[i].Split(' ').Select(int.Parse).ToArray();
            int x = v[0], y = v[1], w = v[2], h = v[3], ax = v[4], ay = v[5];
            var frames = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
                frames[f] = Sprite.Create(tex, new Rect(ax + f * w, tex.height - ay - h, w, h), new Vector2(0.5f, 0.5f));
            var image = UiKit.NewImage("Flag " + i, flagLayer, Color.white);
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            image.sprite = frames[0];
            image.raycastTarget = false;
            flags.Add((image, frames, i * 2.7f));
        }
    }

    // Points inside each building's doors and windows (hall_lights.txt: "id x y", canvas pixels,
    // y down) and a soft round sprite for the fireflies that come out of them.
    void BuildFireflies()
    {
        fireflies.Clear();
        lightPoints.Clear();
        var info = Resources.Load<TextAsset>("Castle/hall_lights");
        if (info != null)
            foreach (var line in info.text.Split('\n'))
            {
                var v = line.Trim().Split(' ');
                if (v.Length != 3 || !int.TryParse(v[1], out int x) || !int.TryParse(v[2], out int y)) continue;
                if (!lightPoints.TryGetValue(v[0], out var list)) lightPoints[v[0]] = list = new List<Vector2>();
                list.Add(new Vector2(x, y));
            }
        fireflyLayer = UiKit.NewRect("Fireflies", castle);
        UiKit.Stretch(fireflyLayer, 0f);
        fireflyLayer.gameObject.AddComponent<Canvas>();
        if (fireflySprite == null)
        {
            const int N = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.8f + (d < 0.3f ? 0.2f : 0f);              // bright core, soft halo
                px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
            tex.SetPixels32(px);
            tex.Apply();
            fireflySprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }
    }

    void UpdateFireflies()
    {
        if (fireflyLayer == null) return;
        float now = Time.time;
        // New ones only while a building is hovered; the rest live out their short life.
        if (hovered != null && lightPoints.TryGetValue(hovered.Id, out var points) && points.Count > 0
            && now >= nextFirefly && fireflies.Count < 40)
        {
            nextFirefly = now + UnityEngine.Random.Range(0.05f, 0.14f);
            var image = UiKit.NewImage("Firefly", fireflyLayer, new Color(0.55f, 1f, 0.92f, 0f));
            image.sprite = fireflySprite;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var f = new Firefly
            {
                Image = image, Start = points[UnityEngine.Random.Range(0, points.Count)], Born = now,
                Life = UnityEngine.Random.Range(1.6f, 3.2f), Rise = UnityEngine.Random.Range(22f, 55f),
                Sway = UnityEngine.Random.Range(8f, 26f), Phase = UnityEngine.Random.Range(0f, 6.3f),
                Size = UnityEngine.Random.Range(7f, 13f),
                // mostly cyan motes, some warm embers
                Tint = UnityEngine.Random.value < 0.35f ? new Color(1f, 0.72f, 0.32f) : new Color(0.55f, 1f, 0.92f),
            };
            rt.sizeDelta = new Vector2(f.Size, f.Size);
            fireflies.Add(f);
        }
        for (int i = fireflies.Count - 1; i >= 0; i--)
        {
            var f = fireflies[i];
            float t = (now - f.Born) / f.Life;
            if (f.Image == null || t >= 1f)
            {
                if (f.Image != null) Destroy(f.Image.gameObject);
                fireflies.RemoveAt(i);
                continue;
            }
            float age = now - f.Born;
            var pos = f.Start + new Vector2(Mathf.Sin(age * 2.2f + f.Phase) * f.Sway * Mathf.Min(1f, t * 3f), -f.Rise * age);
            f.Image.rectTransform.anchoredPosition = new Vector2(pos.x, -pos.y);
            float fade = Mathf.Min(1f, t / 0.15f) * Mathf.Min(1f, (1f - t) / 0.4f);
            float twinkle = 0.75f + 0.25f * Mathf.Sin(age * 9f + f.Phase * 3f);
            f.Image.color = new Color(f.Tint.r, f.Tint.g, f.Tint.b, fade * twinkle);
        }
    }

    // Without the pictures: one button per building.
    void BuildFallbackButtons()
    {
        for (int i = 0; i < buildings.Count; i++)
        {
            var b = buildings[i];
            var button = TextButton(canvasRoot, b.Name, 32, () => OpenBuilding(b.Opens));
            UiKit.Place(button.Root, UiKit.Center, UiKit.Center, new Vector2(0f, 180f - i * 110f), new Vector2(520f, 90f));
        }
    }

    // Name and description of the hovered building, low in the frame (like a caption under a painting).
    void BuildCaption()
    {
        titleText = UiKit.NewText("Title", canvasRoot, 32, TextAnchor.MiddleCenter, UiKit.Gold);
        UiKit.Place(titleText.rectTransform, UiKit.BottomCenter, UiKit.BottomCenter, new Vector2(0f, 104f), new Vector2(1400f, 40f));
        infoText = UiKit.NewText("Info", canvasRoot, 16, TextAnchor.MiddleCenter, Color.white);
        UiKit.Place(infoText.rectTransform, UiKit.BottomCenter, UiKit.BottomCenter, new Vector2(0f, 76f), new Vector2(1400f, 24f));


        UiKit.Coin(canvasRoot, new Vector2(70f, -44f));
        goldText = UiKit.NewText("Gold", canvasRoot, 32, TextAnchor.MiddleLeft, UiKit.Gold);
        UiKit.Place(goldText.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(122f, -44f), new Vector2(600f, 40f));
        goldText.text = GameSession.Run.Gold.ToString();   // later changes: BuildPanel
        Hover(null);
    }

    void Hover(Building b)
    {
        if (hovered != null && hovered.Hover != null) hovered.Hover.enabled = false;
        hovered = b;
        if (b != null && b.Hover != null) { b.Hover.enabled = true; b.Hover.color = new Color(1f, 1f, 1f, 0f); }
        hoverSince = Time.time;
        if (titleText == null) return;
        if (b == null)
        {
            var run = GameSession.Run;
            titleText.text = "DOANH TRẠI";
            infoText.text = $"Đấu trường: {Ranks.Name(run.RankPoints)}"
                          + (run.Dungeon != null ? "     Đang có lượt hầm ngục dở" : "")
                          + $"     {run.Roster.Count} quái";
        }
        else
        {
            titleText.text = b.Name.ToUpper();
            infoText.text = b.Description;
        }
    }
}
