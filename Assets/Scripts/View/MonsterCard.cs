using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The monster detail card (summoning hall and codex), drawn like the mockup in
// Tools/monster_card/ref.png: a 1200 x 896 slate window, the monster under a glowing stone arch
// with drifting embers, wooden / stone buttons, a stats panel with framed bars and a skills panel
// with coloured rows and icons. Art: Resources/Card/card_*.png, cut from the mockup by
// Tools/monster_card/build_card.py. Coordinates below are the mockup's pixels (top-left origin).
public class MonsterCard : MonoBehaviour
{
    public const float Width = 1200f, Height = 896f;

    public RectTransform Root;          // the window; children are placed from its top-left corner
    RectTransform embers;
    readonly List<(RectTransform rt, Image image, float speed, float phase, float life)> sparks = new List<(RectTransform, Image, float, float, float)>();
    Image idle;
    Sprite[] idleFrames;
    float idleFps = 10f;

    // ---------- Art ----------

    static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

    // A card sprite, 9-sliced with the given borders (left, bottom, right, top) in pixels.
    public static Sprite Art(string name, int left = 0, int bottom = 0, int right = 0, int top = 0)
    {
        string key = $"{name}/{left}/{bottom}/{right}/{top}";
        if (art.TryGetValue(key, out var cached) && cached != null) return cached;
        var source = Resources.Load<Sprite>("Card/card_" + name);
        if (source == null) return null;
        // borders are given in original pixels; upscaled pictures import at a higher PPU (Tools/upscale)
        var sprite = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(left, bottom, right, top) * (source.pixelsPerUnit / 100f));
        art[key] = sprite;
        return sprite;
    }

    static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool sliced)
    {
        var image = UiKit.NewImage(name, parent, Color.white);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        image.sprite = sprite;
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, float x, float y, float w, float h)
    {
        var t = UiKit.NewText("Label", parent, size, align, color);
        UiKit.Place(t.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        t.text = text;
        return t;
    }

    // ---------- Window ----------

    public static readonly Color Teal = new Color32(80, 214, 200, 255);
    public static readonly Color Grey = new Color32(176, 184, 196, 255);
    public static readonly Color NextGreen = new Color32(110, 220, 110, 255);
    static readonly Color Line = new Color32(52, 66, 70, 255);

    // Dims the screen and opens an empty card with its title, a back button and a close button.
    public static MonsterCard Open(Transform panelRoot, string title, string backLabel, Action onBack, Action onClose)
    {
        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.7f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var window = UiKit.NewImage("MonsterCard", dim.transform, Color.white);
        UiKit.Place(window.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(Width, Height));
        window.sprite = Art("window", 44, 44, 44, 44);
        window.type = Image.Type.Sliced;
        var card = window.gameObject.AddComponent<MonsterCard>();
        card.Root = window.rectTransform;
        Picture(card.Root, "LeftFrame", Art("frame", 24, 24, 24, 24), 18f, 452f, 390f, 432f, true);   // under the arch

        Label(card.Root, title, 64, UiKit.Gold, TextAnchor.MiddleLeft, 30f, 22f, 780f, 72f);
        if (onBack != null) Button(card.Root, backLabel, "wood", 831f, 22f, 173f, 64f, onBack);
        Button(card.Root, "ĐÓNG", "stone", 1019f, 24f, 153f, 63f, onClose);

        card.embers = UiKit.NewRect("Embers", card.Root);
        UiKit.Stretch(card.embers, 0f);
        return card;
    }

    // Button styles from the mockup: wood, stone, gold (stone with a gold rim), small, oct.
    public static UiKit.Frame Button(Transform parent, string text, string style, float x, float y, float w, float h, Action onClick)
    {
        int border = style == "gold" ? 16 : 14;
        var image = Picture(parent, "Button", Art("btn_" + style, border, border, border, border), x, y, w, h, true);
        UiKit.MakeButton(image, image, UiKit.Colors(Color.white, new Color(1.15f, 1.12f, 1f), new Color(0.8f, 0.8f, 0.8f), 1.2f), onClick);
        var label = UiKit.NewText("Label", image.transform, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 0f);
        label.text = text;
        return new UiKit.Frame { Root = image.rectTransform, Back = image, Border = image, Fill = image };
    }

    // ---------- Left side: arch with the monster, status lines ----------

    // The monster (its idle animation) standing in the arch; black and white if not owned.
    public void ShowMonster(MonsterData data, bool blackAndWhite)
    {
        Picture(Root, "Arch", Art("arch"), 28f, 100f, 378f, 366f, false);
        var clip = data != null ? data.clips.Find(c => c.name == "idle") : null;
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return;
        idleFrames = clip.frames;
        idleFps = clip.fps > 0f ? clip.fps : 10f;
        var first = idleFrames[0];
        Vector2 size = first.rect.size;
        // Fit the body (painted pixels over every idle frame), not the whole cell, inside the arch's
        // opening (about 237 x 255 px): whole-number scale when it fits, so the pixels stay even.
        Rect body = UnitArt.Body(idleFrames);
        const float MaxW = 215f, MaxH = 225f;
        float fit = Mathf.Min(MaxW / body.width, MaxH / body.height);
        // whole number (round up when the body overflows by at most 20%), so every art pixel is the same size
        float scale = fit < 1f ? fit : Mathf.Round(fit) <= fit * 1.2f ? Mathf.Round(fit) : Mathf.Floor(fit);
        idle = UiKit.NewImage("Monster", Root, Color.white);
        idle.raycastTarget = false;
        idle.sprite = first;
        var rt = idle.rectTransform;
        rt.anchorMin = rt.anchorMax = UiKit.TopLeft;
        rt.pivot = new Vector2(body.center.x / size.x, body.yMin / size.y);   // bottom middle of the body
        rt.sizeDelta = size * scale;
        rt.anchoredPosition = new Vector2(216f, -408f);                      // standing on the arch's floor
        if (blackAndWhite)
        {
            idle.material = UnitArt.Grayscale();
            idle.color = new Color(0.75f, 0.75f, 0.75f, 1f);
        }
        embers.SetAsLastSibling();
    }

    public void Status(string line1, Color color1, string line2, Color color2, string note)
    {
        Label(Root, line1, 32, color1, TextAnchor.MiddleLeft, 55f, 482f, 360f, 40f);
        if (!string.IsNullOrEmpty(line2)) Label(Root, line2, 32, color2, TextAnchor.MiddleLeft, 55f, 527f, 360f, 40f);
        if (!string.IsNullOrEmpty(note))
        {
            var t = Label(Root, note, 16, Grey, TextAnchor.UpperLeft, 55f, 574f, 340f, 72f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
    }

    // A framed progress bar (wood with a green fill, or steel with a blue one).
    public static void Bar(Transform parent, float x, float yCenter, float width, float fraction, bool steel)
    {
        const float H = 34f, Left = 25f, Right = 27f;
        Picture(parent, "Bar", Art(steel ? "bar_steel" : "bar_wood", 25, 0, 27, 0), x, yCenter - H / 2f, width, H, true);
        fraction = Mathf.Clamp01(fraction);
        if (fraction <= 0f) return;
        float inner = width - Left - Right;
        float top = steel ? 8f : 7f, height = steel ? 20f : 21f;
        Picture(parent, "Fill", Art(steel ? "fill_blue" : "fill_green", 4, 0, 15, 0),
            x + Left, yCenter - H / 2f + top, Mathf.Max(19f, inner * fraction), height, true);
    }

    public UiKit.Frame MainButton(string text, Action onClick) => Button(Root, text, "gold", 56f, 702f, 326f, 69f, onClick);

    public void Pager(int index, int count, Action prev, Action next)
    {
        if (count <= 1) return;
        Button(Root, "<", "small", 57f, 788f, 86f, 61f, prev);
        var oct = Picture(Root, "Count", Art("btn_oct", 18, 14, 18, 14), 159f, 790f, 122f, 59f, true);
        var label = UiKit.NewText("Label", oct.transform, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 0f);
        label.text = $"{index + 1}/{count}";
        Button(Root, ">", "small", 296f, 788f, 86f, 61f, next);
    }

    // ---------- Right side: stats and skills ----------

    static Image Panel(Transform parent, string title, float x, float y, float w, float h)
    {
        var panel = Picture(parent, "Panel", Art("panel", 48, 48, 48, 48), x, y, w, h, true);
        Label(panel.transform, title, 32, UiKit.Gold, TextAnchor.MiddleLeft, 23f, 18f, 400f, 40f);
        return panel;
    }

    // Stats at this level and the next (bars: share of the best species at this level) and skills.
    public void StatsAndSkills(MonsterData data, int level)
    {
        var now = data.CreateMonster(level);
        var next = data.CreateMonster(level + 1);
        var species = GameSession.Db.monsters.Where(x => x != null).Select(x => x.CreateMonster(level)).ToList();

        var stats = Panel(Root, "CHỈ SỐ", 427f, 101f, 741f, 362f).transform;
        var line = UiKit.NewImage("Line", stats, Line);
        UiKit.Place(line.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(20f, -57f), new Vector2(701f, 2f));
        line.raycastTarget = false;
        Label(stats, $"Lv{level}", 16, Grey, TextAnchor.MiddleRight, 506f, 24f, 100f, 24f);
        Label(stats, $"Lv{level + 1}", 16, Grey, TextAnchor.MiddleRight, 616f, 24f, 100f, 24f);
        var rows = new (string name, string hint, int now, int next, Func<Monster, int> get)[]
        {
            ("HP",  "Máu tối đa",        now.MaxHp, next.MaxHp, x => x.MaxHp),
            ("ATK", "Sức đánh vật lý",   now.Atk,   next.Atk,   x => x.Atk),
            ("DEF", "Chống đòn vật lý",  now.Def,   next.Def,   x => x.Def),
            ("MAG", "Sức đánh phép",     now.Mag,   next.Mag,   x => x.Mag),
            ("RES", "Kháng phép",        now.Res,   next.Res,   x => x.Res),
            ("SPD", "Tốc độ (đi trước)", now.Spd,   next.Spd,   x => x.Spd),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            float cy = 87f + i * 46.5f;
            int best = Mathf.Max(1, species.Count > 0 ? species.Max(r.get) : r.now);
            Label(stats, r.name, 32, Color.white, TextAnchor.MiddleLeft, 25f, cy - 20f, 90f, 40f);
            Label(stats, r.hint, 16, Grey, TextAnchor.MiddleLeft, 98f, cy - 12f, 160f, 24f);
            Bar(stats, 253f, cy, 283f, (float)r.now / best, i == 0);
            Label(stats, r.now.ToString(), 32, Color.white, TextAnchor.MiddleRight, 505f, cy - 20f, 100f, 40f);
            string gain = r.next > r.now ? $"{r.next} (+{r.next - r.now})" : r.next.ToString();
            Label(stats, gain, 16, r.next > r.now ? NextGreen : Grey, TextAnchor.MiddleRight, 596f, cy - 12f, 120f, 24f);
        }
        Label(stats, "Thanh đầy: cao nhất trong các loài ở cùng cấp.", 16, Grey, TextAnchor.MiddleLeft, 25f, 326f, 600f, 24f);

        var skills = Panel(Root, "KỸ NĂNG", 427f, 476f, 741f, 382f).transform;
        for (int i = 0; i < now.Skills.Count && i < 4; i++)
        {
            var sk = now.Skills[i];
            float y = 62f + i * 82.5f;
            var row = Picture(skills, "Skill", Art(RowStyle(sk.Kind), 7, 8, 12, 8), 21f, y, 701f, 71f, true);
            Picture(row.transform, "Icon", Art(Icon(sk)), 7f, 7f, 56f, 56f, false);
            Label(row.transform, sk.Name, 32, Color.white, TextAnchor.MiddleLeft, 72f, 4f, 420f, 40f);
            Label(row.transform, KindName(sk), 16, KindColor(sk.Kind), TextAnchor.MiddleRight, 340f, 10f, 347f, 24f);
            var desc = Label(row.transform, BattleHud.Describe(sk) + Estimate(sk, now), 16, new Color32(214, 206, 196, 255),
                TextAnchor.MiddleLeft, 72f, 40f, 620f, 24f);
            desc.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }

    static string RowStyle(SkillKind kind)
    {
        switch (kind)
        {
            case SkillKind.Damage: return "row_red";
            case SkillKind.Heal: return "row_green";
            case SkillKind.Guard:
            case SkillKind.Taunt: return "row_blue";
            default: return "row_gold";
        }
    }

    public static string Icon(SkillDef s)
    {
        switch (s.Kind)
        {
            case SkillKind.Damage:
                bool all = s.Target == TargetType.AllEnemies;
                if (s.Magic) return all ? "icon_magic_aoe" : "icon_magic";
                return all ? "icon_aoe" : s.Priority > 0 ? "icon_quick" : "icon_strike";
            case SkillKind.Heal: return "icon_heal";
            case SkillKind.Guard:
            case SkillKind.Taunt: return "icon_guard";
            default: return "icon_stat";
        }
    }

    static string KindName(SkillDef s)
    {
        switch (s.Kind)
        {
            case SkillKind.Damage: return s.Magic ? "Tấn công phép" : "Tấn công vật lý";
            case SkillKind.Heal: return "Hồi máu";
            case SkillKind.Guard: return "Phòng thủ";
            case SkillKind.Taunt: return "Khiêu khích";
            default: return s.Stages > 0 ? "Tăng chỉ số" : "Giảm chỉ số";
        }
    }

    static Color KindColor(SkillKind kind)
    {
        switch (kind)
        {
            case SkillKind.Damage: return new Color32(236, 92, 76, 255);
            case SkillKind.Heal: return new Color32(110, 220, 110, 255);
            case SkillKind.Guard:
            case SkillKind.Taunt: return new Color32(110, 176, 255, 255);
            default: return new Color32(255, 214, 90, 255);
        }
    }

    // For attacks: rough damage on a target of the same species and level (the battle formula).
    static string Estimate(SkillDef s, Monster self)
    {
        if (s.Kind != SkillKind.Damage) return "";
        int atk = s.Magic ? self.Mag : self.Atk, def = s.Magic ? self.Res : self.Def;
        int dmg = Mathf.Max(1, s.Power * atk / Mathf.Max(1, atk + def));
        return $" (~{dmg} sát thương lên quái cùng loại, cùng cấp)";
    }

    // ---------- Animation: idle frames and drifting embers ----------

    void Start()
    {
        var rng = new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue));
        for (int i = 0; i < 22; i++)
        {
            var spark = UiKit.NewImage("Ember", embers, Color.white);
            spark.raycastTarget = false;
            float s = rng.Next(3) == 0 ? 6f : rng.Next(2) == 0 ? 4f : 3f;
            UiKit.Place(spark.rectTransform, UiKit.TopLeft, UiKit.Center, Vector2.zero, new Vector2(s, s));
            spark.color = rng.Next(2) == 0 ? new Color32(255, 170, 60, 255) : new Color32(255, 120, 40, 255);
            sparks.Add((spark.rectTransform, spark, 14f + (float)rng.NextDouble() * 26f, (float)rng.NextDouble() * 6.28f,
                (float)rng.NextDouble()));
        }
    }

    void Update()
    {
        if (idle != null && idleFrames != null && idleFrames.Length > 0)
            idle.sprite = idleFrames[(int)(Time.unscaledTime * idleFps) % idleFrames.Length];

        // Embers rise from the arch and drift across the card, fading as they go.
        const float Cycle = 7f;
        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            float t = (Time.unscaledTime / Cycle + s.life) % 1f;
            int lap = (int)(Time.unscaledTime / Cycle + s.life);
            float seed = Mathf.Repeat(Mathf.Sin((i * 12.9898f + lap * 78.233f)) * 43758.5453f, 1f);
            float x = i % 3 == 0 ? 440f + seed * 740f : 40f + seed * 360f;   // two thirds around the arch
            float y = 460f - t * s.speed * Cycle * 1.6f;
            x += Mathf.Sin(Time.unscaledTime * 1.3f + s.phase) * 10f;
            s.rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(Mathf.Max(30f, y)));
            var c = s.image.color;
            c.a = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.3f) * (y < 30f ? 0f : 0.9f);
            s.image.color = c;
        }
    }
}
