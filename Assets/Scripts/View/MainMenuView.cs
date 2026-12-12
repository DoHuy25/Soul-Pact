using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Title screen, built from code at runtime over a painted scene with the SOUL PACT logo
// (Resources/Castle/menu_bg_0..2, Tools/menu/build.py): three painted frames, calm / big lightning /
// far lightning, blended over time; the UI/MenuSky shader makes the clouds drift and the river
// shimmer; embers rise. The logo and its flames stay still.
// Menu on the left: Continue / Play: 3 save files / Settings / Quit. The other pages
// (save files, difficulty, delete) sit on a dark stone panel over the left side.
public class MainMenuView : MonoBehaviour
{
    public Sprite background;   // set by Tools > Build Game Data and Lobby

    enum Page { Main, Slots, NewGame, ConfirmDelete }

    const float PanelX = 120f, PanelWidth = 480f;
    static readonly Color PanelFill = new Color32(28, 30, 40, 245);
    static readonly Color PanelEdge = new Color32(74, 80, 100, 255);
    static readonly Color ItemColor = new Color32(222, 226, 236, 255);

    RectTransform canvasRoot, content;
    Page page = Page.Main;
    int pickedSlot = 1;             // the file being created or deleted
    bool dirty;
    RectTransform stage;            // the 1920 x 1072 picture, covering the screen
    Material sky;
    Image far, strike;              // frames 2 and 1 over frame 0
    float nextStrike, strikeAt = -10f;
    readonly List<Ember> embers = new List<Ember>();

    class Ember
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Start;
        public float Born, Life, Speed, Sway, Phase;
    }

    void Start()
    {
        var ui = new GameObject("MenuUI", typeof(RectTransform));
        ui.transform.SetParent(transform, false);
        UiKit.SetupCanvas(ui, 0, true);
        canvasRoot = (RectTransform)ui.transform;
        UiKit.EnsureEventSystem();
        GameAudio.PlayMusic("music_menu");

        if (GameSession.EnsureDatabase() && GameSession.Run == null) GameSession.TryLoad();

        BuildBackdrop();
        Rebuild();
    }

    void Update()
    {
        Animate();

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && page != Page.Main) Show(Page.Main);

        if (!dirty) return;
        dirty = false;
        Rebuild();
    }

    void Show(Page next)
    {
        page = next;
        dirty = true;
    }

    // ---------- Moving background (built once) ----------

    void BuildBackdrop()
    {
        var under = UiKit.NewImage("Under", canvasRoot, new Color32(14, 16, 28, 255));
        UiKit.Stretch(under.rectTransform, 0f);
        under.raycastTarget = false;

        var bg = UiKit.NewImage("Background", canvasRoot, Color.white);
        bg.sprite = UiKit.CastleArt("menu_bg_0");
        bg.raycastTarget = false;
        stage = bg.rectTransform;
        UiKit.Place(stage, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(1920f, 1072f));
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1072f;

        var shader = Resources.Load<Shader>("Shaders/MenuSky");
        if (shader != null)
        {
            sky = new Material(shader);
            sky.SetTexture("_FxMask", Resources.Load<Texture2D>("Castle/menu_fx"));
            bg.material = sky;
        }
        far = Layer("menu_bg_2");
        strike = Layer("menu_bg_1");
        nextStrike = Time.time + Random.Range(2f, 5f);

        var dot = Square();
        for (int i = 0; i < 40; i++)
        {
            var e = UiKit.NewImage("Ember", stage, new Color32(255, 150, 60, 0));
            e.sprite = dot;
            e.raycastTarget = false;
            float size = Random.value < 0.3f ? 6f : 4f;
            UiKit.Place(e.rectTransform, Vector2.zero, UiKit.Center, Vector2.zero, new Vector2(size, size));
            var ember = new Ember { Rect = e.rectTransform, Image = e };
            Respawn(ember, Time.time - Random.value * 6f);
            embers.Add(ember);
        }
    }

    // Another frame of the scene over the first, same size and shader, hidden at first.
    Image Layer(string art)
    {
        var image = UiKit.NewImage(art, stage, new Color(1f, 1f, 1f, 0f));
        image.sprite = UiKit.CastleArt(art);
        image.raycastTarget = false;
        image.material = sky;
        UiKit.Stretch(image.rectTransform, 0f);
        return image;
    }

    // Embers rise from the lower part of the scene, swaying, fading in and out.
    void Respawn(Ember e, float now)
    {
        e.Start = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 500f));
        e.Born = now;
        e.Life = Random.Range(4f, 8f);
        e.Speed = Random.Range(25f, 60f);
        e.Sway = Random.Range(10f, 30f);
        e.Phase = Random.value * 6.28f;
    }

    void Animate()
    {
        float now = Time.time;
        foreach (var e in embers)
        {
            float age = now - e.Born;
            if (age > e.Life) { Respawn(e, now); age = 0f; }
            float k = age / e.Life;
            e.Rect.anchoredPosition = e.Start + new Vector2(Mathf.Sin(now * 1.3f + e.Phase) * e.Sway, age * e.Speed);
            float flick = 0.75f + 0.25f * Mathf.Sin(now * 9f + e.Phase * 3f);
            var c = e.Image.color;
            c.a = Mathf.Clamp01(Mathf.Min(k * 5f, (1f - k) * 3f)) * flick;
            e.Image.color = c;
        }

        // far lightning: frame 2 fades in and out over an 8 s loop
        float loop = now % 8f;
        float farAlpha = loop < 3f ? 0f : loop < 3.5f ? (loop - 3f) / 0.5f : loop < 5.5f ? 1f : loop < 6f ? 1f - (loop - 5.5f) / 0.5f : 0f;
        SetAlpha(far, farAlpha);

        // big lightning (frame 1): two quick flashes, then it fades; again after 4 - 9 s
        if (now >= nextStrike)
        {
            strikeAt = now;
            nextStrike = now + Random.Range(4f, 9f);
        }
        float s = now - strikeAt;
        float bolt = s < 0.1f ? 1f : s < 0.18f ? 0.15f : s < 0.45f ? 1f : s < 0.9f ? 1f - (s - 0.45f) / 0.45f : 0f;
        SetAlpha(strike, bolt);
        if (sky != null)
        {
            float flash = s < 0.1f ? 1f : s < 0.18f ? 0.2f : s < 0.3f ? 0.8f : Mathf.Exp(-(s - 0.3f) * 5f) * 0.8f;
            sky.SetFloat("_Flash", s < 3f ? flash * 0.6f : 0f);
        }
    }

    static void SetAlpha(Image image, float a)
    {
        if (image == null) return;
        var c = image.color;
        c.a = a;
        image.color = c;
        image.enabled = a > 0.001f;
    }

    static Sprite Square() => MakeSprite(2, 2, (x, y) => Color.white);

    // ---------- Panel ----------

    void Rebuild()
    {
        if (content != null)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        content = UiKit.NewRect("Content", stage);
        UiKit.Stretch(content, 0f);

        // the logo is in the picture; the other pages cover it with the stone panel
        if (page == Page.Slots && GameSession.EnsureDatabase())
        {
            BuildSlots();
            return;
        }
        var panel = page == Page.Main ? Column() : BuildPanel();

        if (!GameSession.EnsureDatabase())
        {
            Label(panel, "Chưa có dữ liệu game.", 32, UiKit.Enemy, UiKit.TopCenter, new Vector2(0f, -340f), new Vector2(PanelWidth - 40f, 40f));
            Label(panel, "Chọn Tools > Build Game Data and Lobby", 16, UiKit.Muted, UiKit.TopCenter, new Vector2(0f, -390f), new Vector2(PanelWidth - 40f, 20f));
            return;
        }

        switch (page)
        {
            case Page.Main: BuildMain(panel); break;
            case Page.NewGame: BuildNewGame(panel); break;
            case Page.ConfirmDelete: BuildConfirmDelete(panel); break;
        }
    }

    // The main page's column: no panel, just the area under the logo (x 120 - 600 of the picture).
    RectTransform Column()
    {
        var rt = UiKit.NewRect("Column", content);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.offsetMin = new Vector2(PanelX, 0f);
        rt.offsetMax = new Vector2(PanelX + PanelWidth, 0f);
        return rt;
    }

    // Dark stone column, taller than the screen so its top and bottom edges are never seen; a dark
    // veil behind it hides the logo.
    RectTransform BuildPanel()
    {
        var veil = UiKit.NewImage("Veil", content, new Color(0f, 0f, 0f, 0.7f));
        veil.raycastTarget = false;
        veil.rectTransform.anchorMin = Vector2.zero;
        veil.rectTransform.anchorMax = new Vector2(0f, 1f);
        veil.rectTransform.pivot = new Vector2(0f, 0.5f);
        veil.rectTransform.offsetMin = Vector2.zero;
        veil.rectTransform.offsetMax = new Vector2(PanelX * 2f + PanelWidth, 0f);
        var outer = UiKit.NewImage("Panel", content, UiKit.Ink);
        var rt = outer.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.offsetMin = new Vector2(PanelX, -20f);
        rt.offsetMax = new Vector2(PanelX + PanelWidth, 20f);
        outer.raycastTarget = false;
        var edge = UiKit.NewImage("Edge", rt, PanelEdge);
        UiKit.Stretch(edge.rectTransform, 4f);
        edge.raycastTarget = false;
        var fill = UiKit.NewImage("Fill", rt, PanelFill);
        UiKit.Stretch(fill.rectTransform, 10f);
        fill.raycastTarget = false;

        // Inner area without the 20 px overhang, so children are placed relative to the screen edges.
        var inner = UiKit.NewRect("Inner", rt);
        UiKit.Stretch(inner, 0f);
        inner.offsetMin = new Vector2(0f, 20f);
        inner.offsetMax = new Vector2(0f, -20f);
        return inner;
    }

    // ---------- Pages ----------

    // Like the mockup: CONTINUE with the save's summary, then the other items; hovering an item
    // puts the teal plate behind it.
    void BuildMain(RectTransform panel)
    {
        var run = GameSession.Run;
        if (run != null && GameSession.HasSave)
        {
            // like the others: the plate only on hover; the save's summary under the title
            var plate = Plate(panel, -427f);
            plate.raycastTarget = false;
            plate.gameObject.SetActive(false);
            var hit = UiKit.NewImage("TIẾP TỤC", panel, new Color(0f, 0f, 0f, 0f));
            UiKit.Place(hit.rectTransform, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, -427f), new Vector2(371f, 109f));
            // title lower than the plate's middle: its accents need room under the top edge
            var title = Label(hit.transform, "TIẾP TỤC", 48, Color.white, UiKit.TopCenter, new Vector2(0f, -26f), new Vector2(340f, 48f));
            Label(hit.transform, $"File {GameSession.Slot} · {Summary(run)}", 16, new Color32(214, 220, 222, 255), UiKit.TopCenter,
                new Vector2(0f, -76f), new Vector2(330f, 20f));
            UiKit.MakeButton(hit, title, TitleColors(), GameSession.GoToLobby);
            hit.gameObject.AddComponent<HoverMarkers>().Markers = new List<GameObject> { plate.gameObject };
        }
        TitleItem(panel, "CHƠI", -573f, () => Show(Page.Slots));
        TitleItem(panel, "CÀI ĐẶT", -673f, () => SettingsOverlay.Show());   // the same window as in game
        TitleItem(panel, "THOÁT", -774f, Quit);
    }

    // The teal plate (menu_box, 371 x 109), its top at y.
    Image Plate(RectTransform panel, float y)
    {
        var plate = UiKit.NewImage("Plate", panel, Color.white);
        plate.sprite = UiKit.CastleArt("menu_box");
        UiKit.Place(plate.rectTransform, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, y), new Vector2(371f, 109f));
        return plate;
    }

    // Cream text that turns gold on hover.
    static ColorBlock TitleColors() => UiKit.Colors(new Color32(236, 226, 206, 255), new Color32(255, 214, 110, 255), UiKit.Accent);

    // Cream text that turns gold with the plate behind it on hover.
    void TitleItem(RectTransform panel, string text, float y, System.Action onClick)
    {
        var plate = Plate(panel, y + 26f);
        plate.raycastTarget = false;
        plate.gameObject.SetActive(false);
        var hit = UiKit.NewImage(text, panel, new Color(0f, 0f, 0f, 0f));
        UiKit.Place(hit.rectTransform, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, y), new Vector2(371f, 56f));
        var label = UiKit.NewText("Label", hit.transform, 48, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 0f);
        label.text = text;
        UiKit.MakeButton(hit, label, TitleColors(), onClick);
        hit.gameObject.AddComponent<HoverMarkers>().Markers = new List<GameObject> { plate.gameObject };
    }

    // The 3 save files, drawn on the slots_bg picture (465 x 1072, the mockup scaled by SlotsScale):
    // title, the three frames with "FILE n", QUAY LẠI and the credits are in the picture.
    const float SlotsScale = 1072f / 1550f;

    static Vector2 Mock(float x, float y) => new Vector2(x * SlotsScale, -y * SlotsScale);

    void BuildSlots()
    {
        var veil = UiKit.NewImage("Veil", content, new Color(0f, 0f, 0f, 0.7f));
        veil.raycastTarget = false;
        veil.rectTransform.anchorMin = Vector2.zero;
        veil.rectTransform.anchorMax = new Vector2(0f, 1f);
        veil.rectTransform.pivot = new Vector2(0f, 0.5f);
        veil.rectTransform.offsetMin = Vector2.zero;
        veil.rectTransform.offsetMax = new Vector2(PanelX * 2f + PanelWidth, 0f);

        var bg = UiKit.NewImage("Slots", content, Color.white);
        bg.sprite = UiKit.CastleArt("slots_bg");
        bg.raycastTarget = false;
        UiKit.Place(bg.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(PanelX + PanelWidth / 2f - 232.5f, 0f), new Vector2(465f, 1072f));
        var root = bg.rectTransform;

        for (int slot = 1; slot <= GameSession.Slots; slot++)
        {
            int n = slot;
            float oy = 213.5f * (slot - 1);
            var saved = GameSession.Peek(n, out var status);
            if (saved == null)
            {
                // a broken file can only be replaced (the old one is kept as save_N.corrupt.json)
                bool broken = status == SlotStatus.Corrupted;
                Label(root, broken ? "File hỏng" : "Trống", 32, broken ? UiKit.Enemy : UiKit.Muted, UiKit.TopLeft, Mock(380f, 520f + oy),
                    new Vector2(240f * SlotsScale, 32f), TextAnchor.MiddleRight);
                if (broken)
                    Label(root, "Không đọc được dữ liệu. Tạo mới sẽ giữ lại bản hỏng.", 16, new Color32(214, 220, 222, 255), UiKit.TopLeft,
                        Mock(64f, 572f + oy), new Vector2(556f * SlotsScale, 22f), TextAnchor.MiddleLeft);
                ArtItem(root, "slots_new", "TẠO MỚI", Mock(68f, 610f + oy), new Vector2(382f, 53f), () => { pickedSlot = n; Show(Page.NewGame); });
                continue;
            }
            Label(root, DifficultyName(saved.Difficulty), 32, DifficultyColor(saved.Difficulty), UiKit.TopLeft, Mock(380f, 520f + oy),
                new Vector2(240f * SlotsScale, 32f), TextAnchor.MiddleRight);
            var summary = Label(root, Summary(saved, false), 16, new Color32(214, 220, 222, 255), UiKit.TopLeft, Mock(64f, 572f + oy),
                new Vector2(556f * SlotsScale, 22f), TextAnchor.MiddleLeft);
            summary.horizontalOverflow = HorizontalWrapMode.Overflow;
            ArtItem(root, "slots_play", "CHƠI", Mock(66f, 610f + oy), new Vector2(217f, 51f), () =>
            {
                if (GameSession.LoadSlot(n)) GameSession.GoToLobby();
                else dirty = true;
            });
            ArtItem(root, "slots_delete", "XÓA", Mock(403f, 610f + oy), new Vector2(150f, 51f), () => { pickedSlot = n; Show(Page.ConfirmDelete); },
                (Color)new Color32(255, 128, 104, 255));
        }

        // QUAY LẠI is painted in the picture; this is only its click area.
        UiKit.HitArea(root, 172f * SlotsScale, 1188f * SlotsScale, 340f * SlotsScale, 80f * SlotsScale, () => Show(Page.Main));
    }

    // A painted button (blank art) with its word drawn on top; brightens on hover.
    static void ArtItem(RectTransform parent, string art, string text, Vector2 position, Vector2 size, System.Action onClick, Color? color = null)
    {
        var image = UiKit.NewImage(text, parent, Color.white);
        image.sprite = UiKit.CastleArt(art);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, position, size);
        UiKit.MakeButton(image, image, UiKit.Colors(new Color(0.9f, 0.9f, 0.9f), Color.white, new Color(0.7f, 0.7f, 0.7f)), onClick);
        var label = UiKit.NewText("Label", image.rectTransform, 32, TextAnchor.MiddleCenter, color ?? (Color)new Color32(246, 232, 204, 255));
        UiKit.Stretch(label.rectTransform, 0f);
        label.raycastTarget = false;
        label.text = text;
        label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
    }

    void BuildNewGame(RectTransform panel)
    {
        Label(panel, $"FILE {pickedSlot}: CHỌN ĐỘ KHÓ", 32, UiKit.Gold, UiKit.TopCenter, new Vector2(0f, -280f), new Vector2(PanelWidth - 40f, 40f));
        var levels = new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard };
        for (int i = 0; i < levels.Length; i++)
        {
            var level = levels[i];
            float y = -340f - i * 150f;
            MenuItem(panel, DifficultyName(level), y, () =>
            {
                GameSession.NewGame(pickedSlot, level);
                GameSession.GoToLobby();
            }, DifficultyColor(level));
            var about = Label(panel, DifficultyText(level), 16, UiKit.Muted, UiKit.TopCenter, new Vector2(0f, y - 58f), new Vector2(PanelWidth - 60f, 60f),
                TextAnchor.UpperCenter);
            about.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        MenuItem(panel, "QUAY LẠI", -820f, () => Show(Page.Slots));
    }

    void BuildConfirmDelete(RectTransform panel)
    {
        Label(panel, $"XÓA FILE {pickedSlot}?", 32, UiKit.Enemy, UiKit.TopCenter, new Vector2(0f, -300f), new Vector2(PanelWidth - 40f, 40f));
        Label(panel, "Tiến trình trong file này sẽ mất hẳn:", 16, Color.white, UiKit.TopCenter, new Vector2(0f, -352f), new Vector2(PanelWidth - 40f, 20f));
        var saved = GameSession.Peek(pickedSlot, out _);
        if (saved != null)
            Label(panel, $"{DifficultyName(saved.Difficulty)} · {Summary(saved, false)}", 16, UiKit.Muted, UiKit.TopCenter, new Vector2(0f, -380f),
                new Vector2(PanelWidth - 40f, 20f));
        MenuItem(panel, "XÓA", -450f, () =>
        {
            GameSession.DeleteSlot(pickedSlot);
            Show(Page.Slots);
        }, UiKit.Enemy);
        MenuItem(panel, "HỦY", -530f, () => Show(Page.Slots));
    }

    static string DifficultyName(Difficulty d) => d == Difficulty.Easy ? "DỄ" : d == Difficulty.Hard ? "KHÓ" : "BÌNH THƯỜNG";

    static Color DifficultyColor(Difficulty d) =>
        d == Difficulty.Easy ? UiKit.HpHigh : d == Difficulty.Hard ? UiKit.Enemy : UiKit.Gold;

    static string DifficultyText(Difficulty d) =>
        d == Difficulty.Easy ? "Có sẵn tất cả quái. Hầm ngục: chọn ô bất kì phía trước, không phải đi từng tầng."
        : d == Difficulty.Hard ? "Quái hết máu trong trận sẽ ngã và không dùng được nữa, cho tới khi triệu hồi trúng lại loài đó."
        : "Lối chơi chuẩn.";

    // ---------- Actions ----------

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static string Summary(ArenaRun run, bool withDifficulty = true)
    {
        if (run == null) return "";
        int top = run.Roster.Count > 0 ? run.Roster.Max(m => m.Level) : 1;
        string text = $"{Ranks.Name(run.RankPoints)}  ·  {run.Roster.Count} quái  ·  Lv{top}  ·  {run.Gold} vàng";
        return withDifficulty ? DifficultyName(run.Difficulty) + "  ·  " + text : text;
    }

    // ---------- Helpers ----------

    // Text-only menu entry: light text that turns gold, with a gem marker on each side, on hover.
    void MenuItem(RectTransform panel, string text, float y, System.Action onClick, Color? hover = null)
    {
        var hit = UiKit.NewImage(text, panel, new Color(0f, 0f, 0f, 0f));   // invisible click area
        UiKit.Place(hit.rectTransform, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, y), new Vector2(PanelWidth - 60f, 56f));

        var label = UiKit.NewText("Label", hit.transform, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 0f);
        label.text = text;

        UiKit.MakeButton(hit, label, UiKit.Colors(ItemColor, hover ?? UiKit.Gold, UiKit.Accent), onClick);

        float half = label.preferredWidth / 2f + 26f;
        var markers = new List<GameObject>();
        for (int side = -1; side <= 1; side += 2)
        {
            var marker = UiKit.NewImage("Marker", hit.transform, hover ?? UiKit.Gold);
            UiKit.Place(marker.rectTransform, UiKit.Center, UiKit.Center, new Vector2(side * half, 0f), new Vector2(12f, 12f));
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            marker.raycastTarget = false;
            marker.gameObject.SetActive(false);
            markers.Add(marker.gameObject);
        }
        hit.gameObject.AddComponent<HoverMarkers>().Markers = markers;
    }

    static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = UiKit.NewText("Label", parent, size, align, color);
        UiKit.Place(t.rectTransform, anchor, anchor, position, box);
        t.text = text;
        return t;
    }

    // ---------- Generated pixel sprites ----------

    static Sprite MakeSprite(int w, int h, System.Func<int, int, Color32> pixel)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = pixel(x, y);
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

}
