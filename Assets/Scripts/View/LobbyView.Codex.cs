using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lobby: the codex tower - every species, owned ones in colour - and a species' details.
public partial class LobbyView
{
    // ---------- Tháp tàng thư (codex) ----------

    const int CodexColumns = 4;   // at most 4 monsters in a row

    // Every species, in database order, filtered by the codex tab.
    List<MonsterData> CodexList()
    {
        var owned = new HashSet<string>(GameSession.Run.Roster.Select(m => m.Id));
        var list = GameSession.Db.monsters
            .Where(m => m != null && !string.IsNullOrEmpty(m.id))
            .Where(m => codexFilter == CodexFilter.All || (codexFilter == CodexFilter.Owned) == owned.Contains(m.id))
            .Where(m => MatchesQuery(m.id));
        return Sorted(list, m => m.id, m => OwnedOf(m.id)?.Level ?? 0).ToList();   // missing species count as level 0
    }

    // The best owned monster of a species (highest level), or null.
    static OwnedMonster OwnedOf(string id) =>
        GameSession.Run.Roster.Where(m => m.Id == id).OrderByDescending(m => m.Level).FirstOrDefault();

    // Every species in a scrolling list of arch cards (drawn like the mockup, Tools/codex/ref.png):
    // owned ones in colour with their level, the others in black and white.
    void BuildCodex()
    {
        const float W = 1376f, H = 768f;
        const float CardW = 143f, CardH = 190f, CardScale = 2f, StepX = 156f * CardScale, StepY = 200f * CardScale;   // 4 cards fill the width   // drawn at CardScale
        var db = GameSession.Db;
        int total = db.monsters.Count(m => m != null && !string.IsNullOrEmpty(m.id));
        int ownedCount = db.monsters.Count(m => m != null && OwnedOf(m.id) != null);

        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.7f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var window = UiKit.NewImage("Codex", dim.transform, Color.white);
        UiKit.Place(window.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(W, H));
        window.sprite = MonsterCard.Art("window", 44, 44, 44, 44);
        window.type = Image.Type.Sliced;
        var w = window.transform;

        EmberField.Create(w, new Rect(420f, 20f, 900f, 140f), 16);
        MonsterCard.Label(w, "THÁP TÀNG THƯ", 64, UiKit.Gold, TextAnchor.MiddleLeft, 50f, 22f, 430f, 72f);
        MonsterCard.Label(w, $"Đã thu phục {ownedCount}/{total} loài", 32, UiKit.Gold, TextAnchor.MiddleLeft, 483f, 38f, 520f, 40f);
        CodexButton(w, "ĐÓNG", "codex_btn_red", 1188f, 28f, 149f, 55f, Close);

        // Tabs: the chosen one has the gold rim.
        var tabs = new (CodexFilter filter, string name)[] { (CodexFilter.All, "TẤT CẢ"), (CodexFilter.Owned, "ĐÃ CÓ"), (CodexFilter.Missing, "CHƯA CÓ") };
        for (int i = 0; i < tabs.Length; i++)
        {
            var t = tabs[i];
            bool on = codexFilter == t.filter;
            CodexButton(w, t.name, on ? "codex_tab_on" : "codex_tab_off", 50f + i * 181f, 94f, i == 0 ? 172f : 170f, 49f,
                () => { codexFilter = t.filter; codexScroll = 1f; Refresh(); });
        }
        SearchBar(w, 590f, 88f, 580f);

        var well = UiKit.NewImage("Well", w, new Color32(13, 21, 23, 220));
        UiKit.Place(well.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(36f, -152f), new Vector2(1260f, 586f));
        well.raycastTarget = false;

        var list = CodexList();
        if (list.Count == 0)
        {
            MonsterCard.Label(w, monsterQuery.Length > 0 ? $"Không có quái nào tên \"{monsterQuery}\"."
                : codexFilter == CodexFilter.Owned ? "Chưa thu phục quái nào." : "Bạn đã thu phục mọi loài quái!", 32,
                UiKit.Muted, TextAnchor.MiddleCenter, 36f, 420f, 1260f, 40f);
            return;
        }

        // Scrolling grid of cards; the chain on the right is its scroll bar.
        var view = UiKit.NewImage("View", w, new Color(0f, 0f, 0f, 0f));
        UiKit.Place(view.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(51f, -160f), new Vector2(1240f, 575f));
        view.gameObject.AddComponent<RectMask2D>();
        var content = UiKit.NewRect("Content", view.transform);
        content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 1f);
        int rows = (list.Count + CodexColumns - 1) / CodexColumns;
        content.sizeDelta = new Vector2(1240f, Mathf.Max(575f, rows * StepY - (StepY - CardH * CardScale)));
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        UiKit.AllowSmoothScroll(view);
        scroll.content = content;
        scroll.viewport = view.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 60f;

        for (int i = 0; i < list.Count; i++)
        {
            var data = list[i];
            var owned = OwnedOf(data.id);
            float x = (1240f - (CodexColumns - 1) * StepX - CardW * CardScale) / 2f + (i % CodexColumns) * StepX, y = (i / CodexColumns) * StepY;
            var card = UiKit.NewImage("Species", content, Color.white);
            UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(CardW, CardH));
            card.rectTransform.localScale = Vector3.one * CardScale;
            card.sprite = MonsterCard.Art("codex_card");
            UiKit.MakeButton(card, card, UiKit.Tint(1.2f), () => ShowSpecies(data.id));

            CodexMonster(card.transform, data, owned == null);
            var name = MonsterCard.Label(card.transform, data.displayName, 16, Color.white, TextAnchor.MiddleCenter, 5f, 133f, CardW - 10f, 24f);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            var badge = UiKit.NewImage("Badge", card.transform, Color.white);
            UiKit.Place(badge.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(31f, -158f), new Vector2(80f, 24f));
            badge.sprite = MonsterCard.Art(owned != null ? "codex_badge_teal" : "codex_badge_red", 6, 6, 6, 6);
            badge.type = Image.Type.Sliced;
            badge.raycastTarget = false;
            MonsterCard.Label(badge.transform, owned != null ? "Lv" + owned.Level : "CHƯA CÓ", 16,
                owned != null ? new Color32(190, 255, 240, 255) : new Color32(235, 140, 140, 255), TextAnchor.MiddleCenter, 0f, 0f, 80f, 24f);
        }

        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(codexScroll);
        scroll.onValueChanged.AddListener(v => codexScroll = v.y);
        if (content.sizeDelta.y > 575f)
            ChainScrollbar.Create(w, scroll, 1306f, 155f, 573f, StepY);
    }

    // The monster standing in a codex card's arch, its body fitted to the opening.
    static void CodexMonster(Transform card, MonsterData data, bool blackAndWhite) =>
        MonsterInBox(card, data, blackAndWhite, new Vector2(69.5f, 120f), 82f, 90f);

    // A monster's idle frame with its body (painted pixels) fitted into maxW x maxH, feet at
    // 'feet' (top-left coordinates of the parent). Whole-number scale from 2x up.
    static Image MonsterInBox(Transform parent, MonsterData data, bool blackAndWhite, Vector2 feet, float maxW, float maxH)
    {
        var clip = data.clips.Find(c => c.name == "idle");
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return null;
        var first = clip.frames[0];
        Vector2 size = first.rect.size;
        Rect body = UnitArt.Body(clip.frames);
        float fit = Mathf.Min(maxW / body.width, maxH / body.height);
        // whole-number scale on screen (the card may itself be scaled), so every art pixel is the same size;
        // round up when the body overflows its box by at most 20%, else down
        var canvas = parent.GetComponentInParent<Canvas>();
        float k = canvas != null ? parent.lossyScale.y / canvas.rootCanvas.transform.lossyScale.y : 1f;
        float screen = fit * k;
        if (screen >= 1f) screen = Mathf.Round(screen) <= screen * 1.2f ? Mathf.Round(screen) : Mathf.Floor(screen);
        float scale = screen / k;
        var image = UiKit.NewImage("Monster", parent, Color.white);
        image.raycastTarget = false;
        image.sprite = first;
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = UiKit.TopLeft;
        rt.pivot = new Vector2(body.center.x / size.x, body.yMin / size.y);
        rt.sizeDelta = size * scale;
        rt.anchoredPosition = new Vector2(feet.x, -feet.y);
        if (blackAndWhite)
        {
            image.material = UnitArt.Grayscale();
            image.color = new Color(0.8f, 0.8f, 0.8f, 1f);
        }
        return image;
    }

    // A hall picture (Resources/Castle) as a sprite with 9-slice borders (left, bottom, right, top).
    static readonly Dictionary<string, Sprite> hallSprites = new Dictionary<string, Sprite>();
    static Sprite HallSprite(string name, int left = 0, int bottom = 0, int right = 0, int top = 0)
    {
        string key = $"{name}/{left}/{bottom}/{right}/{top}";
        if (hallSprites.TryGetValue(key, out var cached) && cached != null) return cached;
        var source = Art(name);
        if (source == null) return null;
        // borders are given in original pixels; upscaled pictures import at a higher PPU (Tools/upscale)
        var sprite = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(left, bottom, right, top) * (source.pixelsPerUnit / 100f));
        hallSprites[key] = sprite;
        return sprite;
    }

    // A button made of a mockup sprite (its ends are kept, the middle stretches) with a label.
    static UiKit.Frame CodexButton(Transform parent, string text, string art, float x, float y, float w, float h, System.Action onClick)
    {
        var image = UiKit.NewImage("Button", parent, Color.white);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        image.sprite = MonsterCard.Art(art, 16, 12, 16, 12);
        image.type = Image.Type.Sliced;
        UiKit.MakeButton(image, image, Warm(), onClick);
        MonsterCard.Label(image.transform, text, 32, Color.white, TextAnchor.MiddleCenter, 0f, 0f, w, h);
        return new UiKit.Frame { Root = image.rectTransform, Back = image, Border = image, Fill = image };
    }

    void ShowSpecies(string id)
    {
        codexId = id;
        Open(Panel.CodexInfo);
    }

    // One species on the detail card: owned ones in colour at the level you have, the others in
    // black and white at Lv1.
    void BuildCodexInfo()
    {
        var data = GameSession.Db.Find(codexId);
        if (data == null) { Open(Panel.Codex); return; }
        var owned = OwnedOf(data.id);
        int level = owned != null ? owned.Level : 1;

        var card = MonsterCard.Open(panelRoot, data.displayName.ToUpper(), "< SỔ QUÁI", () => Open(Panel.Codex), Close);
        card.ShowMonster(data, owned == null);
        if (owned != null)
        {
            card.Status("ĐÃ THU PHỤC", MonsterCard.Teal, $"Cao nhất: Lv{owned.Level}", UiKit.Gold,
                "Chỉ số bên phải theo cấp của quái bạn có.");
            card.MainButton("XEM Ở ĐIỆN", () => ShowMonster(owned, Panel.Codex));
        }
        else
            card.Status("CHƯA THU PHỤC", MonsterCard.Grey, null, UiKit.Gold,
                "Gặp loài này trong hầm ngục hoặc ở đấu trường, thắng để thu phục - hoặc triệu hồi ở Điện triệu hồi. Chỉ số bên phải ở Lv1.");

        // Browse the species of the current tab.
        var list = CodexList();
        int index = list.FindIndex(m => m.id == data.id);
        if (index >= 0)
            card.Pager(index, list.Count,
                () => ShowSpecies(list[(index - 1 + list.Count) % list.Count].id),
                () => ShowSpecies(list[(index + 1) % list.Count].id));
        card.StatsAndSkills(data, level);
    }
}
