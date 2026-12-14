using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Names, icons and descriptions of dungeon nodes, shared by the map and the battle screen.
public static class DungeonText
{
    public static string KindName(NodeKind kind)
    {
        switch (kind)
        {
            case NodeKind.Battle: return "Quái hoang";
            case NodeKind.Elite: return "Tinh anh";
            case NodeKind.Rest: return "Nghỉ ngơi";
            case NodeKind.Treasure: return "Kho báu";
            default: return "Trùm";
        }
    }

    public static string Describe(DungeonNode node, int level)
    {
        int exp = DungeonRun.FightExp(node.Kind, level);
        int gold = DungeonRun.FightGold(node.Kind, node.Floor);
        switch (node.Kind)
        {
            case NodeKind.Battle: return $"{node.Enemies.Count} quái hoang dã. Thắng: +{exp} EXP, +{gold} vàng.";
            case NodeKind.Elite: return $"{node.Enemies.Count} quái tinh anh. Thắng: +{exp} EXP, +{gold} vàng, 1 cổ vật.";
            case NodeKind.Rest: return $"Hồi {Mathf.RoundToInt((float)DungeonRun.RestHeal * 100f)}% máu cả đội, quái ngất tỉnh lại.";
            case NodeKind.Treasure: return $"Chọn 1 trong {DungeonRun.TreasureOffers} cổ vật.";
            default: return $"Thắng: +{exp} EXP, +{gold} vàng, thu phục 1 quái cấp cao.";
        }
    }

    // 12x12 pixel icons ('X' = ink), drawn white so an Image colour can tint them.
    static readonly Dictionary<NodeKind, Sprite> icons = new Dictionary<NodeKind, Sprite>();

    static readonly string[] Sword =
    {
        "..........XX",
        ".........XXX",
        "........XXX.",
        ".......XXX..",
        "......XXX...",
        ".X...XXX....",
        ".XX.XXX.....",
        "..XXXX......",
        "...XX.......",
        "..XXXX......",
        ".XX..XX.....",
        "XX..........",
    };

    static readonly string[] Fire =
    {
        ".....X......",
        ".....XX.....",
        "....XXX.....",
        "....XXXX....",
        "...XX.XXX...",
        "...X..XXX...",
        "...XX.XX....",
        "....XXXX....",
        ".X........X.",
        "..XXX..XXX..",
        "....XXXX....",
        "..XXX..XXX..",
    };

    static readonly string[] Chest =
    {
        "............",
        "............",
        "..XXXXXXXX..",
        ".XX......XX.",
        ".X........X.",
        ".XXXXXXXXXX.",
        ".X...XX...X.",
        ".X...XX...X.",
        ".X........X.",
        ".X........X.",
        ".XXXXXXXXXX.",
        "............",
    };

    static readonly string[] Skull =
    {
        "X..........X",
        "XX........XX",
        ".XX.XXXX.XX.",
        "..XXXXXXXX..",
        "..XXXXXXXX..",
        "..X..XX..X..",
        "..X..XX..X..",
        "..XXXXXXXX..",
        "...XXXXXX...",
        "...X.XX.X...",
        "...XXXXXX...",
        "............",
    };

    public static Sprite Icon(NodeKind kind)
    {
        if (icons.TryGetValue(kind, out var cached) && cached != null) return cached;
        bool Ink(string[] art, int x, int y) => art[11 - y][x] == 'X';
        System.Func<int, int, bool> pixel;
        switch (kind)
        {
            case NodeKind.Battle: pixel = (x, y) => Ink(Sword, x, y); break;
            case NodeKind.Elite: pixel = (x, y) => Ink(Sword, x, y) || Ink(Sword, 11 - x, y); break;   // crossed swords
            case NodeKind.Rest: pixel = (x, y) => Ink(Fire, x, y); break;
            case NodeKind.Treasure: pixel = (x, y) => Ink(Chest, x, y); break;
            default: pixel = (x, y) => Ink(Skull, x, y); break;
        }
        var tex = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
                tex.SetPixel(x, y, pixel(x, y) ? Color.white : Color.clear);
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, 12f, 12f), new Vector2(0.5f, 0.5f), 100f);
        icons[kind] = sprite;
        return sprite;
    }
}

// Dungeon screen, built from code at runtime over a painted screen (Resources/Castle/dungeon_*, cut
// from a mockup by Tools/dungeon: build_bg.py and build_sprites.py). The picture is 1920 x 1072 and
// every position below is a pixel of it, from its top-left corner:
//  - the parchment in the middle holds the map, which scrolls (wheel or drag) from the entrance at the
//    bottom to the boss at the top; nodes are stone medallions joined by chains, the way walked is lit
//  - left: the party cards (portrait, HP, EXP); right: legend (painted) and relics
//  - bottom left: the floor medallion, which opens the run menu (back to lobby, give up)
//  - overlays: treasure pick, fight result, end of run (EXP payout and the boss recruit)
public class DungeonView : MonoBehaviour
{
    // Parchment palette (bubble, menu and overlays)
    static readonly Color ParchLight = new Color32(240, 229, 205, 255);
    static readonly Color ParchDark = new Color32(198, 175, 136, 255);
    static readonly Color Brown = new Color32(132, 96, 60, 255);
    static readonly Color InkBrown = new Color32(70, 48, 30, 255);
    static readonly Color Red = new Color32(168, 52, 40, 255);
    static readonly Color Green = new Color32(58, 118, 58, 255);
    static readonly Color PaleText = new Color32(214, 226, 226, 255);
    static readonly Color Teal = new Color32(70, 235, 225, 255);
    static readonly Color Fire = new Color32(255, 120, 40, 255);

    // The painted screen and the map window on its parchment.
    static readonly Vector2 ScreenSize = new Vector2(1920f, 1072f);
    const float ViewX = 470f, ViewY = 34f, ViewW = 950f, ViewH = 976f;
    const float ColumnX = 20f;                     // middle column, from the window's middle
    // Map layout inside the window, from its bottom.
    const float EntranceY = 26f, FloorBottom = 156f, FloorStep = 230f, NodeSpacing = 230f;
    static float MapHeight => FloorBottom + (DungeonRun.Floors - 1) * FloorStep + 140f;

    RectTransform canvasRoot, content, stage, mapContent;
    bool dirty;
    string notice;                  // short message at the top (e.g. after a rest), fades after a while
    float noticeUntil;
    bool confirmAbandon, menuOpen;
    List<ExpGain> endGains;         // set once the run has been paid out
    int endGold;                    // gold paid out with them
    float? scrollOffset;            // kept across rebuilds; null = centre on the party
    bool recenter;                  // centre on the party at the next rebuild
    readonly List<RectTransform> pulses = new List<RectTransform>();
    static Sprite ring;

    void Start()
    {
        var ui = new GameObject("DungeonUI", typeof(RectTransform));
        ui.transform.SetParent(transform, false);
        UiKit.SetupCanvas(ui, 0, true);
        canvasRoot = (RectTransform)ui.transform;
        UiKit.EnsureEventSystem();
        if (ring == null) ring = MakeCircle(25);

        var under = UiKit.NewImage("Cave", canvasRoot, new Color32(8, 20, 28, 255));   // wide screens beyond the picture
        UiKit.Stretch(under.rectTransform, 0f);
        under.raycastTarget = false;

        GameAudio.PlayMusic("music_menu");
        GameSession.EnsureStarted();
        if (!GameSession.Ready || GameSession.Run.Dungeon == null)
        {
            GameSession.GoToLobby();
            return;
        }
        Rebuild();
    }

    void Update()
    {
        float s = 1f + 0.06f * Mathf.Sin(Time.time * 4f);
        foreach (var p in pulses) if (p != null) p.localScale = new Vector3(s, s, 1f);
        if (notice != null && Time.time > noticeUntil) { notice = null; Refresh(); }

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !OverlayOpen && !SettingsOverlay.OwnsEscape)
        {
            if (menuOpen) { menuOpen = false; Refresh(); }
            else GameSession.GoToLobby();
            return;
        }
        if (!dirty) return;
        dirty = false;
        Rebuild();
    }

    DungeonRun D => GameSession.Run.Dungeon;

    bool OverlayOpen => endGains != null || confirmAbandon || D == null || D.Over || GameSession.LastDungeonFight != null
                        || (D.Current != null && D.Current.Kind == NodeKind.Treasure && !D.Resolved);

    void Refresh() => dirty = true;

    void Notify(string text)
    {
        notice = text;
        noticeUntil = Time.time + 3f;
    }

    static Sprite Art(string name) => UiKit.CastleArt(name);

    void Rebuild()
    {
        if (recenter) { scrollOffset = null; recenter = false; }
        else if (mapContent != null) scrollOffset = -mapContent.anchoredPosition.y;
        if (content != null)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        pulses.Clear();
        mapContent = null;
        content = UiKit.NewRect("Content", canvasRoot);
        UiKit.Stretch(content, 0f);

        if (endGains != null) { BuildGains(); return; }
        if (D == null) { GameSession.GoToLobby(); return; }

        var bg = UiKit.NewImage("Screen", content, Color.white);
        bg.sprite = Art("dungeon_bg");
        bg.raycastTarget = false;
        UiKit.Place(bg.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, ScreenSize);
        stage = bg.rectTransform;

        BuildMap();
        BuildParty();
        BuildLegend();
        BuildRelics();
        BuildMedallion();
        if (notice != null)
        {
            var strip = Panel(content, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, -16f), new Vector2(640f, 56f));
            Txt(strip, notice, 32, Green, UiKit.Center, Vector2.zero, new Vector2(620f, 40f));
        }

        if (D.Over) BuildEnd();
        else if (GameSession.LastDungeonFight != null) BuildFightResult(GameSession.LastDungeonFight);
        else if (D.Current != null && D.Current.Kind == NodeKind.Treasure && !D.Resolved) BuildTreasure();
        else if (confirmAbandon) BuildConfirmAbandon();
    }

    // An image on the painted screen, at picture pixels from its top-left corner.
    Image OnStage(string name, Sprite sprite, Color color, float x, float y, float w, float h)
    {
        var image = UiKit.NewImage(name, stage, color);
        image.sprite = sprite;
        image.raycastTarget = false;
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        return image;
    }

    Text StageText(Transform parent, string text, int size, Color color, float x, float y, float w, float h,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = UiKit.NewText("Label", parent, size, align, color);
        UiKit.Place(t.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = text;
        return t;
    }

    // ---------- Map positions ----------

    static Vector2 NodePos(int floor, int index, int count) =>
        new Vector2(ColumnX + (index - (count - 1) / 2f) * NodeSpacing, FloorBottom + floor * FloorStep);

    Vector2 PosOf(DungeonNode n) => NodePos(n.Floor, n.Index, D.Map[n.Floor].Count);

    static readonly Vector2 Entrance = new Vector2(ColumnX, EntranceY);

    // Every link on the map as (from, to) positions, the entrance links first.
    IEnumerable<(Vector2 a, Vector2 b, DungeonNode from, DungeonNode to)> Links(DungeonRun d)
    {
        foreach (var n in d.Map[0]) yield return (Entrance, NodePos(0, n.Index, d.Map[0].Count), null, n);
        for (int f = 0; f + 1 < d.Map.Count; f++)
            foreach (var node in d.Map[f])
                foreach (int j in node.Next)
                    if (j >= 0 && j < d.Map[f + 1].Count)
                        yield return (NodePos(f, node.Index, d.Map[f].Count), NodePos(f + 1, j, d.Map[f + 1].Count), node, d.Map[f + 1][j]);
    }

    // ---------- Scrolling map on the parchment ----------

    void BuildMap()
    {
        var view = UiKit.NewImage("MapView", stage, new Color(0f, 0f, 0f, 0f));   // catches drags
        UiKit.Place(view.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(ViewX, -ViewY), new Vector2(ViewW, ViewH));
        var mask = view.gameObject.AddComponent<RectMask2D>();
        mask.softness = new Vector2Int(0, 28);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        UiKit.AllowSmoothScroll(view);
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 20f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.1f;
        scroll.viewport = view.rectTransform;

        mapContent = UiKit.NewRect("MapContent", view.transform);
        UiKit.Place(mapContent, UiKit.BottomCenter, UiKit.BottomCenter, Vector2.zero, new Vector2(ViewW, MapHeight));
        scroll.content = mapContent;

        // the way walked and the ways open now are lit sand paths, every other link a chain
        var choices = D.Choices();
        foreach (var link in Links(D))
        {
            bool open = choices.Contains(link.to) && link.from == D.Current;
            bool walked = D.Path.Contains(link.to) && (link.from == null || D.Path.Contains(link.from));
            if (walked || open)
            {
                Strip(mapContent, "Path", Art("dungeon_path"), link.a, link.b, 44f, 30f, new Color(1f, 1f, 1f, walked ? 1f : 0.75f));
                continue;
            }
            bool past = D.Current != null && link.to.Floor <= D.Current.Floor;
            Strip(mapContent, "Chain", Art("dungeon_chain"), link.a, link.b, 38f, 40f, new Color(1f, 1f, 1f, past ? 0.45f : 1f));
        }

        var orb = Img(mapContent, "Entrance", Color.white, Art("dungeon_orb"), UiKit.BottomCenter, UiKit.Center, Entrance, new Vector2(67f, 67f));
        orb.raycastTarget = false;

        foreach (var floor in D.Map)
            foreach (var node in floor)
                BuildNode(mapContent, node, choices.Contains(node));


        // Scroll: keep where the player was, or bring the party's floor to the lower part of the window.
        float focus = D.Current != null ? PosOf(D.Current).y : EntranceY;
        float offset = scrollOffset ?? focus - ViewH * 0.3f;
        offset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, MapHeight - ViewH));
        mapContent.anchoredPosition = new Vector2(0f, -offset);
    }

    // A repeating picture (chain, path) laid from one point to another; 'gap' is left free at both ends.
    static void Strip(RectTransform parent, string name, Sprite sprite, Vector2 from, Vector2 to, float width, float gap, Color color)
    {
        Vector2 d = to - from;
        float length = d.magnitude - 2f * gap;
        if (length < 4f || sprite == null) return;
        var image = UiKit.NewImage(name, parent, color);
        image.sprite = sprite;
        image.type = Image.Type.Tiled;
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, length);
        rt.anchoredPosition = (from + to) / 2f;
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
    }

    static string IconName(NodeKind kind)
    {
        switch (kind)
        {
            case NodeKind.Battle: return "dungeon_i_battle";
            case NodeKind.Elite: return "dungeon_i_elite";
            case NodeKind.Rest: return "dungeon_i_rest";
            case NodeKind.Treasure: return "dungeon_i_treasure";
            default: return "dungeon_i_boss";
        }
    }

    void BuildNode(RectTransform parent, DungeonNode node, bool choice)
    {
        choice |= node == D.Current && node.IsFight && !D.Resolved && !OverlayOpen;
        bool boss = node.Kind == NodeKind.Boss;
        float k = boss ? 1.25f : 1f;
        bool visited = D.Path.Contains(node);
        bool current = node == D.Current;
        bool past = !visited && D.Current != null && node.Floor <= D.Current.Floor;
        Vector2 pos = PosOf(node);

        var root = UiKit.NewRect("Node", parent);
        UiKit.Place(root, UiKit.BottomCenter, UiKit.Center, pos, new Vector2(106f * k, 112f * k));
        if (past) root.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;

        // light under the stone: strong on the ways open now, softer on the way walked, faint ahead
        if (!past)
        {
            Color tint = boss ? Fire : Teal;
            float glowAlpha = choice || current ? 1f : visited ? 0.7f : boss ? 0.6f : 0.3f;
            var glow = Img(root, "Glow", new Color(tint.r, tint.g, tint.b, glowAlpha), Art("dungeon_glow"), UiKit.Center, UiKit.Center,
                new Vector2(0f, -6f * k), new Vector2(285f * k * 0.8f, 290f * k * 0.8f));
            glow.raycastTarget = false;
        }

        var stone = Img(root, "Disk", Color.white, Art("dungeon_disk"), UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(106f * k, 112f * k));
        stone.raycastTarget = choice;
        if (choice)
        {
            pulses.Add(root);
            var captured = node;
            UiKit.MakeButton(stone, stone, UiKit.Tint(), () =>
            {
                menuOpen = false;
                Go(captured);
            });
        }

        var iconSprite = Art(IconName(node.Kind));
        if (iconSprite != null)
        {
            var size = iconSprite.rect.size * (100f / iconSprite.pixelsPerUnit) * k;   // upscaled art has PPU 200
            var icon = Img(root, "Icon", Color.white, iconSprite, UiKit.Center, UiKit.Center, new Vector2(0f, 4f * k), size);
            icon.raycastTarget = false;
        }

        // The party's leader marks where the party stands.
        if (current)
        {
            var leader = D.Party.FirstOrDefault(p => !p.Fainted) ?? D.Party[0];
            var token = Img(root, "You", (Color)new Color32(40, 62, 66, 255), ring, UiKit.Center, UiKit.Center, new Vector2(50f * k, 40f * k), new Vector2(64f, 64f));
            token.raycastTarget = false;
            var edge = Img(token.transform, "Edge", Teal, ring, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(64f, 64f));
            edge.raycastTarget = false;
            var inner = Img(token.transform, "Back", (Color)new Color32(24, 44, 48, 255), ring, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(58f, 58f));
            inner.raycastTarget = false;
            var face = Img(token.transform, "Face", Color.white, UnitArt.Portrait(GameSession.Db.Find(leader.Monster.Id)?.IdleFrame),
                UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(52f, 52f));
            UiKit.FitWhole(face);
            face.raycastTarget = false;
            if (face.sprite == null) face.color = Color.clear;
        }
    }

    void Go(DungeonNode node)
    {
        // An unfinished fight is already entered; anything else is entered now.
        if (!(node == D.Current && node.IsFight && !D.Resolved) && !D.Enter(node)) return;
        recenter = true;       // centre on the party again
        GameSession.Save();
        if (node.IsFight)
        {
            GameSession.LastDungeonFight = null;
            GameSession.GoToDungeonFight();
            return;
        }
        if (node.Kind == NodeKind.Rest)
        {
            GameAudio.Play("heal");
            Notify("Cả đội đã nghỉ ngơi và hồi máu.");
        }
        Refresh();
    }

    // ---------- Around the map ----------

    // The three painted cards on the left: portrait, level, HP and EXP in the painted bars.
    void BuildParty()
    {
        var bonus = D.TeamBonus();
        for (int i = 0; i < D.Party.Count && i < 3; i++)
        {
            var member = D.Party[i];
            var owned = member.Monster;
            var data = GameSession.Db.Find(owned.Id);
            float top = 47f + i * 216.3f;

            // the portrait at 2x at least, so small monsters read; the box clips what overflows
            var faceBox = OnStage("FaceBox", null, Color.clear, 106f, top + 22f, 123f, 110f);
            faceBox.gameObject.AddComponent<RectMask2D>();
            var face = UiKit.NewImage("Face", faceBox.transform, member.Fainted ? new Color(0.4f, 0.4f, 0.4f) : Color.white);
            face.sprite = data != null ? UnitArt.Portrait(data.IdleFrame) : null;
            face.raycastTarget = false;
            UiKit.Place(face.rectTransform, UiKit.TopLeft, UiKit.TopLeft, Vector2.zero, new Vector2(123f, 110f));
            UiKit.FitWhole(face, 2f);
            if (face.sprite == null) face.color = Color.clear;
            StageText(stage, "Lv" + owned.Level, 16, new Color32(240, 226, 170, 255), 104f, top + 18f, 80f, 22f, TextAnchor.MiddleLeft);
            if (member.Fainted) StageText(stage, "NGẤT", 32, new Color32(230, 80, 70, 255), 98f, top + 60f, 140f, 40f);

            int maxHp = data != null ? StatBonus.Apply(Leveling.Scale(data.hp, owned.Level), bonus.Hp) : 0;
            int hp = member.Fainted ? 0 : Mathf.Clamp(Mathf.CeilToInt((float)member.Hp * maxHp), 1, Mathf.Max(1, maxHp));
            Bar(102f, top + 151f, 120f, 11f, (float)member.Hp, new Color32(196, 62, 52, 255), $"{hp}/{maxHp}");
            float exp = (float)owned.Exp / Leveling.ExpToNext(owned.Level);
            Bar(102f, top + 175f, 120f, 12f, exp, new Color32(64, 120, 210, 255), owned.Exp.ToString());
        }
    }

    // A fill over one of the painted bar slots, its number at the right end.
    void Bar(float x, float y, float w, float h, float fraction, Color color, string number)
    {
        var fill = OnStage("Fill", null, color, x, y, w * Mathf.Clamp01(fraction), h);
        var shine = UiKit.NewImage("Shine", fill.transform, new Color(1f, 1f, 1f, 0.18f));
        shine.raycastTarget = false;
        shine.rectTransform.anchorMin = new Vector2(0f, 0.6f);
        shine.rectTransform.anchorMax = Vector2.one;
        shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
        StageText(stage, number, 16, Color.white, x, y - 5f, w - 4f, h + 10f, TextAnchor.MiddleRight);
    }

    // The painted legend has its names only; its icons are the ones the map uses.
    void BuildLegend()
    {
        var kinds = new[] { NodeKind.Battle, NodeKind.Elite, NodeKind.Rest, NodeKind.Treasure, NodeKind.Boss };
        float[] rows = { 177f, 241f, 304f, 365f, 427f };
        for (int i = 0; i < kinds.Length; i++)
        {
            var icon = OnStage("LegendIcon", Art(IconName(kinds[i])), Color.white, 1570f - 24f, rows[i] - 24f, 48f, 48f);
            icon.preserveAspect = true;
        }
    }

    // Relics in the painted "CỔ VẬT" panel.
    void BuildRelics()
    {
        const float X = 1522f, Y = 584f, W = 306f, H = 178f;
        if (D.RelicIds.Count == 0)
        {
            StageText(stage, "Tìm ở kho báu và tinh anh.", 16, new Color32(200, 210, 214, 255), X, Y + 70f, W, 24f);
            return;
        }
        float row = Mathf.Min(44f, H / D.RelicIds.Count);      // 8 relics still fit
        for (int i = 0; i < D.RelicIds.Count; i++)
        {
            var r = Relics.Find(D.RelicIds[i]);
            if (r == null) continue;
            float icon = row - 2f;
            var pic = OnStage("RelicIcon", Art("dlg_rs_" + r.Id) ?? Art(RelicArt(r)), Color.white, X, Y + i * row + 1f, icon, icon);
            pic.preserveAspect = true;
            var t = StageText(stage, $"<color=#FFC64A>{r.Name}</color>  {r.Description}", 16, PaleText, X + icon + 8f, Y + i * row,
                W - icon - 8f, row, TextAnchor.MiddleLeft);
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.FitSharp(t, 16);
        }
    }

    // The painted chest medallion at the bottom left: floor reached; opens the run menu.
    void BuildMedallion()
    {
        var hit = OnStage("Medallion", null, new Color(1f, 1f, 1f, 0f), 86f, 882f, 140f, 140f);
        UiKit.MakeButton(hit, hit, UiKit.Glow(), () =>
        {
            menuOpen = !menuOpen;
            Refresh();
        });
        StageText(stage, $"{Mathf.Max(1, D.FloorReached)}/{DungeonRun.Floors}", 32, Color.white, 96f, 930f, 116f, 40f);

        if (!menuOpen) return;
        // the run menu: a square stone window (dlg_menu, 1024 px, shown at 640), click outside to close
        var dim = UiKit.NewImage("MenuDim", content, new Color(0f, 0f, 0f, 0.55f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var close = dim.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(() => { menuOpen = false; Refresh(); });
        var menu = UiKit.NewImage("Menu", dim.transform, Color.white);
        menu.sprite = Art("dlg_menu");
        UiKit.Place(menu.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(640f, 640f));
        const float k = 0.625f;
        DlgTitle(menu.transform, $"TẦNG {Mathf.Max(1, D.FloorReached)}/{DungeonRun.Floors}", 512f * k, 150f * k, 560f, Gold);
        StageText(menu.transform, $"EXP tích lũy: {D.BankedExp} mỗi quái", 32, Cream, 0f, 312f * k, 640f, 40f);
        var banked = StageText(menu.transform, $"Vàng tích lũy: {D.BankedGold}", 32, Gold, 0f, 370f * k, 640f, 40f);
        UiKit.Coin(menu.transform, new Vector2(320f + banked.preferredWidth / 2f + 10f, -(370f * k)));
        HitText(menu.transform, "VỀ SẢNH", 265f * k, 510f * k, 500f * k, 180f * k, Cream, GameSession.GoToLobby);
        HitText(menu.transform, "BỎ CUỘC", 265f * k, 725f * k, 500f * k, 185f * k, new Color32(255, 190, 160, 255),
            () => { confirmAbandon = true; menuOpen = false; Refresh(); });
    }

    // ---------- Overlays: stone windows painted like the mockups (Tools/dlg/build.py) ----------
    // Positions are pixels of the 1920 x 1072 picture, from its top-left corner.

    static readonly Color Gold = new Color32(255, 206, 84, 255);
    static readonly Color Cream = new Color32(236, 226, 206, 255);
    static readonly Color Soft = new Color32(190, 196, 196, 255);
    static readonly Color Ember = new Color32(242, 140, 64, 255);
    static readonly Color Danger = new Color32(240, 96, 70, 255);

    // Full-screen window: a dim layer (blocks the map) and the picture.
    RectTransform DlgWindow(string art)
    {
        var dim = UiKit.NewImage("Overlay", content, new Color(0f, 0f, 0f, 0.7f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var w = UiKit.NewImage("Window", dim.transform, Color.white);
        w.sprite = Art(art);
        UiKit.Place(w.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, ScreenSize);
        return w.rectTransform;
    }

    // Big title letters with a dark rim and a drop shadow, centred on (cx, cy).
    Text DlgTitle(Transform parent, string text, float cx, float cy, float width, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        float x = align == TextAnchor.MiddleLeft ? cx : cx - width / 2f;
        var t = StageText(parent, text, 64, color, x, cy - 40f, width, 80f, align);
        var o = t.GetComponent<Outline>();
        if (o == null) o = t.gameObject.AddComponent<Outline>();
        o.enabled = true;
        o.effectColor = new Color32(70, 26, 8, 255);
        o.effectDistance = new Vector2(3f, -3f);
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
        sh.effectDistance = new Vector2(0f, -6f);
        return t;
    }

    // A painted button (dlg_btn / dlg_btn_red) with its text, centred on (cx, cy).
    void DlgButton(Transform parent, string art, string text, float cx, float cy, float w, Color textColor, System.Action onClick)
    {
        float h = w * 186f / 505f;
        var image = UiKit.NewImage(text, parent, Color.white);
        image.sprite = Art(art);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.Center, new Vector2(cx, -cy), new Vector2(w, h));
        Clickable(image, onClick);
        var t = StageText(image.transform, text, 48, textColor, 0f, 0f, w, h - 6f);
        var o = t.GetComponent<Outline>();
        if (o != null) { o.effectColor = new Color32(40, 22, 10, 255); o.effectDistance = new Vector2(2f, -2f); }
    }

    // Text over a button painted into a picture, with an invisible click area.
    void HitText(Transform parent, string text, float x, float y, float w, float h, Color color, System.Action onClick)
    {
        var hit = UiKit.HitArea(parent, x, y, w, h, onClick);
        StageText(hit.transform, text, 32, color, 0f, 0f, w, h - 6f);
    }

    static Button Clickable(Image image, System.Action onClick) => UiKit.MakeButton(image, image, UiKit.Tint(1.12f), onClick);

    // Relic pictures: Resources/Castle/dlg_r_<id> (Tools/relics/ref.png); the chest if one is missing.
    static string RelicArt(RelicDef r) => Art("dlg_r_" + r.Id) != null ? "dlg_r_" + r.Id : "dungeon_i_treasure";

    // "+15%" in green.
    static string Highlight(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, @"\+\d+%", m => $"<color=#6FE09A>{m.Value}</color>");

    void BuildTreasure()
    {
        var w = DlgWindow("dlg_treasure");
        DlgTitle(w, "KHO BÁU", 118f, 84f, 440f, Gold, TextAnchor.MiddleLeft);
        StageText(w, "Chọn 1 cổ vật. Cổ vật tăng chỉ số cả đội đến hết lượt hầm ngục này.", 32, (Color)new Color32(236, 214, 170, 255),
            0f, 196f, 1920f, 44f);

        var offers = D.Offers.ToList();
        for (int i = 0; i < offers.Count; i++)
        {
            var relic = Relics.Find(offers[i]);
            if (relic == null) continue;
            float x = 960f + (i - (offers.Count - 1) / 2f) * 509f - 218f;
            var card = UiKit.NewImage("Relic", w, Color.white);
            card.sprite = Art("dlg_card");
            UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -272f), new Vector2(437f, 504f));
            Clickable(card, () =>
            {
                if (!D.TakeRelic(relic.Id)) return;
                GameAudio.Play("buff");
                Notify("Nhận cổ vật: " + relic.Name);
                GameSession.Save();
                Refresh();
            });
            var art = Art(RelicArt(relic));
            if (art != null)
            {
                var size = art.rect.size * (100f / art.pixelsPerUnit);   // upscaled art has PPU 200
                float fit = Mathf.Min(1f, 200f / size.x, 170f / size.y);
                if (size.x < 100f) fit = 2f;              // the small chest icon
                var icon = UiKit.NewImage("Icon", card.transform, Color.white);
                icon.sprite = art;
                icon.raycastTarget = false;
                UiKit.Place(icon.rectTransform, UiKit.TopLeft, UiKit.Center, new Vector2(218f, -128f), size * fit);
            }
            var name = StageText(card.transform, relic.Name, 48, Ember, 20f, 262f, 397f, 56f);
            UiKit.FitSharp(name, 48);
            var desc = StageText(card.transform, Highlight(relic.Description), 32, Soft, 20f, 346f, 397f, 44f);
            desc.supportRichText = true;
            UiKit.FitSharp(desc, 32);
        }
        DlgButton(w, "dlg_btn", "Bỏ qua", 960f, 914f, 470f, Cream, () =>
        {
            D.SkipTreasure();
            GameSession.Save();
            Refresh();
        });
    }

    void BuildFightResult(DungeonFightResult r)
    {
        var w = DlgWindow("dlg_bg");
        DlgTitle(w, "CHIẾN THẮNG!", 956f, 137f, 900f, Gold);
        StageText(w, $"+{r.Exp} EXP cho mỗi quái, +{r.Gold} vàng (nhận khi rời hầm ngục).", 32, Soft, 0f, 370f, 1920f, 44f);
        float y = 440f;
        if (r.Relic != null)
        {
            var t = StageText(w, $"Nhặt được cổ vật: <color=#F28C40>{r.Relic.Name}</color> ({Highlight(r.Relic.Description)})", 32, Cream, 0f, y, 1920f, 44f);
            t.supportRichText = true;
            y += 60f;
        }
        int fainted = D.Party.Count(p => p.Fainted);
        if (fainted > 0)
            StageText(w, D.Permadeath ? $"{fainted} quái đã ngã - chỉ hồi sinh khi triệu hồi trúng lại."
                                     : $"{fainted} quái đã ngất - chỉ tỉnh lại khi nghỉ ngơi.", 32, Danger, 0f, y, 1920f, 44f);
        DlgButton(w, "dlg_btn", "Tiếp tục", 960f, 914f, 470f, Cream, () =>
        {
            GameSession.LastDungeonFight = null;
            Refresh();
        });
    }

    void BuildConfirmAbandon()
    {
        var w = DlgWindow("dlg_bg");
        DlgTitle(w, "BỎ CUỘC?", 956f, 137f, 900f, new Color32(248, 120, 70, 255));
        StageText(w, $"Rời hầm ngục: nhận {D.BankedExp} EXP và {D.BankedGold} vàng đã tích lũy, mất hết cổ vật.", 32, Soft, 0f, 370f, 1920f, 44f);
        DlgButton(w, "dlg_btn_red", "Bỏ cuộc", 674f, 659f, 495f, new Color32(255, 196, 170, 255), () =>
        {
            confirmAbandon = false;
            D.Abandon();
            GameSession.Save();
            Refresh();
        });
        DlgButton(w, "dlg_btn", "Ở lại", 1246f, 659f, 495f, Cream, () => { confirmAbandon = false; Refresh(); });
    }

    // The run is over: what it earned, the boss recruit to pick, then the payout.
    void BuildEnd()
    {
        GameSession.LastDungeonFight = null;
        bool cleared = D.Cleared;
        var w = DlgWindow("dlg_bg");
        DlgTitle(w, cleared ? "PHÁ ĐẢO HẦM NGỤC!" : "KẾT THÚC HẦM NGỤC", 956f, 137f, 900f, Gold);
        StageText(w, $"Đã đến tầng {D.FloorReached}/{DungeonRun.Floors}. Nhận {D.BankedGold} vàng, mỗi quái {D.BankedExp} EXP. Cổ vật biến mất.", 32,
            Soft, 0f, 370f, 1920f, 44f);

        if (cleared && D.Recruits.Count > 0)
        {
            StageText(w, "Chọn 1 quái của trùm để thu phục:", 32, (Color)new Color32(120, 230, 160, 255), 0f, 430f, 1920f, 44f);
            const float CardW = 262f, CardH = 302f, Step = 300f;
            for (int i = 0; i < D.Recruits.Count; i++)
            {
                var recruit = D.Recruits[i];
                var data = GameSession.Db.Find(recruit.Id);
                float x = 960f + (i - (D.Recruits.Count - 1) / 2f) * Step - CardW / 2f;
                var card = UiKit.NewImage("Recruit", w, Color.white);
                card.sprite = Art("dlg_card");
                UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -490f), new Vector2(CardW, CardH));
                Clickable(card, () => EndRun(recruit));
                var face = UiKit.NewImage("Face", card.transform, Color.white);
                face.sprite = data != null ? UnitArt.Portrait(data.IdleFrame) : null;
                face.preserveAspect = true;
                face.raycastTarget = false;
                if (face.sprite == null) face.color = Color.clear;
                UiKit.Place(face.rectTransform, UiKit.TopLeft, UiKit.Center, new Vector2(CardW / 2f, -110f), new Vector2(150f, 150f)); UiKit.FitWhole(face);
                var name = StageText(card.transform, GameSession.NameOf(recruit.Id), 32, Ember, 14f, 196f, CardW - 28f, 40f);
                UiKit.FitSharp(name, 32);
                StageText(card.transform, "Lv" + recruit.Level, 32, Gold, 14f, 238f, CardW - 28f, 40f);
            }
            DlgButton(w, "dlg_btn", "Bỏ qua", 960f, 914f, 470f, Cream, () => EndRun(null));
        }
        else
        {
            DlgButton(w, "dlg_btn", "Nhận thưởng", 960f, 914f, 470f, Cream, () => EndRun(null));
        }
    }

    void EndRun(Recruit pick)
    {
        endGold = D.BankedGold;
        endGains = GameSession.Run.EndDungeon(pick);
        GameSession.Save();
        if (endGains.Any(g => g.LevelsGained > 0)) GameAudio.Play("levelup");
        Refresh();
    }

    void BuildGains()
    {
        var w = DlgWindow("dlg_bg");
        DlgTitle(w, "PHẦN THƯỞNG", 956f, 137f, 900f, Gold);
        var coin = UiKit.NewImage("Coin", w, Color.white);
        coin.sprite = Art("gold");
        coin.raycastTarget = false;
        UiKit.Place(coin.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(572f, -433f), new Vector2(126f, 117f));
        var gold = StageText(w, $"+{endGold} vàng   <color=#BEC4C4>(đang có {GameSession.Run.Gold} vàng)</color>", 32, Cream, 712f, 470f, 900f, 44f,
            TextAnchor.MiddleLeft);
        gold.supportRichText = true;
        float y = 576f;
        if (endGains.Count == 0)
            StageText(w, "Không có EXP lần này.", 32, Soft, 0f, y, 1920f, 44f);
        foreach (var gain in endGains)
        {
            string text = $"{GameSession.NameOf(gain.Monster.Id)}: +{gain.Amount} EXP"
                        + (gain.LevelsGained > 0 ? $"   LÊN CẤP {gain.Monster.Level}!" : $"   (Lv{gain.Monster.Level})");
            StageText(w, text, 32, gain.LevelsGained > 0 ? Gold : Soft, 0f, y, 1920f, 44f);
            y += 50f;
        }
        DlgButton(w, "dlg_btn", "Về sảnh", 960f, 914f, 470f, Cream, GameSession.GoToLobby);
    }

    // ---------- Parchment widgets ----------

    // Light parchment card with a brown double border.
    static RectTransform Panel(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var frame = UiKit.NewFrame("Panel", parent, Brown, ParchLight);
        frame.Back.color = InkBrown;
        UiKit.Place(frame.Root, anchor, pivot, position, size);
        var inner = UiKit.NewImage("Line", frame.Fill.transform, ParchDark);
        UiKit.Stretch(inner.rectTransform, 6f);
        inner.raycastTarget = false;
        var fill = UiKit.NewImage("Paper", inner.transform, ParchLight);
        UiKit.Stretch(fill.rectTransform, 2f);
        fill.raycastTarget = false;
        frame.Border.raycastTarget = false;
        frame.Fill.raycastTarget = false;
        return frame.Root;
    }

    // Dark text on parchment: no outline (the light-on-dark outline from UiKit would smear it).
    static Text Txt(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = UiKit.NewText("Label", parent, size, align, color);
        var outline = t.GetComponent<Outline>();
        if (outline != null) outline.enabled = false;
        UiKit.Place(t.rectTransform, anchor, anchor, position, box);
        t.text = text;
        return t;
    }

    static Image Img(Transform parent, string name, Color color, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var image = UiKit.NewImage(name, parent, color);
        image.sprite = sprite;
        UiKit.Place(image.rectTransform, anchor, pivot, position, size);
        return image;
    }

    static Sprite MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) / 2f, r2 = (size / 2f) * (size / 2f) - 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, (x - c) * (x - c) + (y - c) * (y - c) <= r2 ? Color.white : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
