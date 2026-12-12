using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The lobby is the barracks: a painted night castle (1920 x 1080). Five buildings are menus:
//  - Đấu trường (the round keep at the top): ranked matches against random summoners
//  - Hầm ngục (the gate with three glowing arches): start or continue a dungeon run
//  - Điện triệu hồi (the spiked tower on the left): summon monsters (the first summon is free and
//    gives 3; later ones cost gold, earned in the dungeon) and choose the team from those you own
//  - Tháp vinh danh (the domed and spired towers on the right): records
//  - Tháp tàng thư (the tall round tower with a dome): every monster species, owned ones in colour,
//    the others in black and white; click one for its stats and skills
// Hover a building to light it up and read its name at the bottom; click it to open it.
// This file holds the state, the loop and the shared helpers; each building's windows are in
// LobbyView.<Building>.cs (Castle, Arena, Summon, Codex, Records).
// Pictures: Resources/Castle/hall_*.png (made by Tools/castle_hall/build_hall.py). If they are
// missing, plain buttons are shown instead.
public partial class LobbyView : MonoBehaviour
{
    enum Panel { None, Arena, Dungeon, Summon, MonsterInfo, Records, Outcome, Codex, CodexInfo, Roster, ArenaSearch, ArenaReveal }
    enum CodexFilter { All, Owned, Missing }

    const float ArtWidth = 1920f, ArtHeight = 1080f;

    class Building
    {
        public string Id, Name, Description;
        public Panel Opens;
        public Vector2[] Outline;  // canvas pixels, y down from the top-left of the picture
        public Image Hover;
    }

    static Vector2[] P(params int[] xy)
    {
        var points = new Vector2[xy.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return points;
    }

    readonly List<Building> buildings = new List<Building>
    {
        new Building { Id = "keep", Name = "Đấu trường", Opens = Panel.Arena,
            Description = "Đấu xếp hạng: đối thủ ngẫu nhiên, hạng càng cao đối thủ càng mạnh.",
            Outline = P(803,112, 1129,112, 1135,169, 1135,352, 1121,416, 1067,456, 1017,422, 854,422, 817,382, 803,338) },
        new Building { Id = "summon", Name = "Điện triệu hồi", Opens = Panel.Summon,
            Description = "Chọn tối đa 3 quái vào đội từ những quái bạn đã thu phục.",
            Outline = P(443,152, 451,152, 460,197, 480,259, 510,267, 510,298, 488,301, 491,374, 553,405, 547,447, 494,453,
                        496,619, 404,619, 404,456, 342,425, 356,394, 409,374, 409,301, 387,298, 384,270, 415,259, 435,197) },
        new Building { Id = "dungeon", Name = "Tháp vinh danh", Opens = Panel.Records,
            Description = "Thành tích của bạn: hạng đấu trường, số trận thắng, phá đảo hầm ngục.",
            Outline = P(1211,301, 1236,253, 1301,225, 1366,253, 1388,301, 1391,397, 1427,397, 1433,270, 1456,236, 1486,208,
                        1526,194, 1571,214, 1599,233, 1624,267, 1619,397, 1585,425, 1585,562, 1571,636, 1394,636, 1188,630,
                        1186,475, 1211,464) },
        new Building { Id = "arena", Name = "Hầm ngục", Opens = Panel.Dungeon,
            Description = "Bản đồ rẽ nhánh 9 tầng, máu giữ nguyên, cổ vật và trùm cuối.",
            Outline = P(553,540, 849,540, 849,532, 1062,532, 1062,745, 955,759, 945,984, 499,984, 496,724, 553,710) },
        new Building { Id = "codex", Name = "Tháp tàng thư", Opens = Panel.Codex,
            Description = "Sổ quái: mọi loài quái trong thế giới, cả những loài bạn chưa thu phục.",
            Outline = P(647,82, 668,91, 690,112, 703,141, 698,155, 698,350, 720,359, 721,501, 690,520, 600,520,
                        600,155, 592,141, 605,112, 626,91) },
    };

    RectTransform canvasRoot, castle, panelRoot;
    Text titleText, infoText, goldText;
    Image glowImage;
    readonly List<(Image image, Sprite[] frames, float phase)> flags = new List<(Image, Sprite[], float)>();
    Building hovered;
    float hoverSince;

    // Fireflies drifting out of the hovered building's doors and windows.
    class Firefly { public Image Image; public Vector2 Start; public float Born, Life, Rise, Sway, Phase, Size; public Color Tint; }
    readonly List<Firefly> fireflies = new List<Firefly>();
    readonly Dictionary<string, List<Vector2>> lightPoints = new Dictionary<string, List<Vector2>>();
    RectTransform fireflyLayer;
    Sprite fireflySprite;
    float nextFirefly;
    OwnedMonster shown;            // the monster on the detail page of the summoning hall
    string note;                   // one-line feedback on the detail page
    SummonRitual ritual;           // the summoning hall's circle and the monsters it brings up
    Coroutine ritualRoutine;
    RectTransform hallHud;         // buttons and team of the summoning hall, rebuilt on their own
    readonly List<Button> hallButtons = new List<Button>();
    float rosterScroll = 1f;       // scroll position of the summoning hall's monster list (1 = top)
    CodexFilter codexFilter = CodexFilter.All;
    float searchUntil;             // "Đang tìm đối thủ..." shows until this time, then the opponent
    Text searchText;
    RectTransform searchSpin;
    float codexScroll = 1f;        // scroll position of the codex list (1 = top)
    string codexId;                // the species on the codex detail page
    Panel infoBack = Panel.Summon; // where the monster detail page goes back to
    Panel panel = Panel.None;
    bool dirty;

    void Start()
    {
        var ui = new GameObject("LobbyUI", typeof(RectTransform));
        ui.transform.SetParent(transform, false);
        UiKit.SetupCanvas(ui, 0, true);
        canvasRoot = (RectTransform)ui.transform;
        UiKit.EnsureEventSystem();

        GameAudio.PlayMusic("music_menu");
        GameSession.EnsureStarted();
        if (!GameSession.Ready)
        {
            var warn = UiKit.NewText("Missing", canvasRoot, 32, TextAnchor.MiddleCenter, UiKit.Enemy);
            UiKit.Stretch(warn.rectTransform, 0f);
            warn.text = "Chưa có dữ liệu game.\nTrong Unity chọn Tools > Build Game Data and Lobby.";
            return;
        }

        var back = UiKit.NewImage("Black", canvasRoot, new Color32(6, 10, 16, 255));   // beyond the picture on wide screens
        UiKit.Stretch(back.rectTransform, 0f);
        back.raycastTarget = false;
        if (!BuildCastle()) BuildFallbackButtons();
        BuildCaption();

        panelRoot = UiKit.NewRect("Panels", canvasRoot);
        UiKit.Stretch(panelRoot, 0f);
        if (GameSession.LastOutcome != null)
        {
            if (GameSession.LastOutcome.Exp.Any(g => g.LevelsGained > 0)) GameAudio.Play("levelup");
            Open(Panel.Outcome);
        }
        else if (GameSession.Run.Roster.Count == 0) Open(Panel.Summon);   // new game: the free summon first
    }

    // ---------- Loop ----------

    void Update()
    {
        if (glowImage != null)
            glowImage.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(Time.time * 1.6f));
        foreach (var flag in flags)
            flag.image.sprite = flag.frames[(int)(Time.time * 9f + flag.phase) % flag.frames.Length];
        UpdateFireflies();
        // Hovered building: its doors and windows light up, then breathe gently.
        if (hovered != null && hovered.Hover != null)
        {
            float t = Time.time - hoverSince;
            const float Strength = 1f;      // how bright the light gets (1 = as painted in the hover picture)
            float a = Strength * Mathf.Clamp01(t / 0.15f) * (0.8f + 0.2f * Mathf.Cos(t * 4f));
            hovered.Hover.color = new Color(1f, 1f, 1f, a);
        }

        if (panel == Panel.ArenaSearch)
        {
            if (searchText != null) searchText.text = "ĐANG TÌM ĐỐI THỦ" + new string('.', 1 + (int)(Time.time * 3f) % 3);
            if (searchSpin != null) searchSpin.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 220f);
            if (Time.time >= searchUntil) Open(Panel.ArenaReveal);
        }

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !SettingsOverlay.OwnsEscape)
        {
            if (panel == Panel.ArenaSearch || panel == Panel.ArenaReveal) Open(Panel.Arena);
            else if (panel == Panel.MonsterInfo) Open(infoBack);
            else if (panel == Panel.CodexInfo) Open(Panel.Codex);
            else if (panel == Panel.Roster) Open(Panel.Summon);
            else if (panel == Panel.Summon && ritual != null && ritual.Playing) { }   // let the ritual finish
            else if (panel != Panel.None) Close();
            else GameSession.GoToMenu();
        }
        if (!dirty) return;
        dirty = false;
        BuildPanel();
    }

    void Open(Panel p)
    {
        if (p != panel) { note = null; arenaNote = null; }
        if (ritualRoutine != null) { StopCoroutine(ritualRoutine); ritualRoutine = null; }
        panel = p;
        Hover(null);
        dirty = true;
    }

    void Close()
    {
        if (panel == Panel.Outcome) { GameSession.LastOutcome = null; outcomeRecruits = false; }
        panel = Panel.None;
        dirty = true;
        Hover(null);
    }

    void Refresh() => dirty = true;

    // ---------- Panels ----------

    void BuildPanel()
    {
        if (goldText != null) goldText.text = GameSession.Run.Gold.ToString();
        if (panelRoot == null) return;
        foreach (Transform child in panelRoot) Destroy(child.gameObject);
        switch (panel)
        {
            case Panel.Arena: BuildArena(); break;
            case Panel.Dungeon: BuildDungeon(); break;
            case Panel.Summon: BuildSummon(); break;
            case Panel.MonsterInfo: BuildMonsterInfo(); break;
            case Panel.Records: BuildRecords(); break;
            case Panel.Outcome: BuildOutcome(GameSession.LastOutcome); break;
            case Panel.Codex: BuildCodex(); break;
            case Panel.CodexInfo: BuildCodexInfo(); break;
            case Panel.Roster: BuildRoster(); break;
            case Panel.ArenaSearch: BuildArenaSearch(); break;
            case Panel.ArenaReveal: BuildArenaReveal(); break;
        }
    }

    // Dark screen, a framed window with a title and (optionally) a close button.
    RectTransform Window(string title, Vector2 size, bool closable = true)
    {
        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.65f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var frame = UiKit.NewFrame("Window", dim.transform, UiKit.Gold, UiKit.Panel);
        UiKit.Place(frame.Root, UiKit.Center, UiKit.Center, Vector2.zero, size);
        Label(frame.Root, title, 64, UiKit.Gold, TextAnchor.MiddleLeft, UiKit.TopLeft, new Vector2(30f, -18f), new Vector2(size.x - 300f, 72f));
        if (closable)
        {
            var close = TextButton(frame.Root, "ĐÓNG", 32, Close);
            var topRight = new Vector2(1f, 1f);
            UiKit.Place(close.Root, topRight, topRight, new Vector2(-24f, -24f), new Vector2(180f, 60f));
        }
        return frame.Root;
    }

    // A building was clicked: the dungeon goes straight to its map (a run is started if there is
    // none); the others open their window.
    void OpenBuilding(Panel panel)
    {
        if (panel != Panel.Dungeon) { Open(panel); return; }
        var run = GameSession.Run;
        if (run != null && (run.Dungeon != null || run.Team.Count > 0) && GameSession.StartDungeon() != null)
        {
            GameSession.GoToDungeon();
            return;
        }
        Open(Panel.Dungeon);          // no monsters yet
    }

    // Only shown when the dungeon can't start: no monsters yet.
    void BuildDungeon()
    {
        var w = Window("HẦM NGỤC", new Vector2(1000f, 420f));
        Label(w, "Cần ít nhất 1 quái trong đội để vào hầm ngục.", 32, Color.white, TextAnchor.MiddleCenter, UiKit.TopLeft,
            new Vector2(40f, -130f), new Vector2(920f, 40f));
        NeedTeam(w, new Vector2(0f, 30f), UiKit.BottomCenter);
    }

    // No monsters yet: point the player to the summoning hall instead of the start button.
    void NeedTeam(Transform w, Vector2 position, Vector2 anchor)
    {
        var go = TextButton(w, "ĐẾN ĐIỆN TRIỆU HỒI", 32, () => Open(Panel.Summon));
        UiKit.Place(go.Root, anchor, anchor, position, new Vector2(520f, 90f));
        Label(w, "Bạn chưa có quái nào - hãy triệu hồi trước.", 16, UiKit.Gold, TextAnchor.MiddleCenter, anchor,
            position + new Vector2(0f, 100f), new Vector2(520f, 24f));
    }

    // ---------- Helpers ----------

    static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 position, Vector2 boxSize)
    {
        var t = UiKit.NewText("Label", parent, size, align, color);
        UiKit.Place(t.rectTransform, anchor, anchor, position, boxSize);
        t.text = text;
        return t;
    }

    static UiKit.Frame TextButton(Transform parent, string text, int size, System.Action onClick)
    {
        var button = UiKit.NewButton("Button", parent, onClick);
        var label = UiKit.NewText("Label", button.Root, size, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 0f);
        label.text = text;
        return button;
    }

    static void BottomButton(Transform parent, string text, System.Action onClick)
    {
        var button = TextButton(parent, text, 32, onClick);
        UiKit.Place(button.Root, UiKit.BottomCenter, UiKit.BottomCenter, new Vector2(0f, 24f), new Vector2(320f, 72f));
    }

    static void AddPortrait(Transform parent, MonsterData data, Vector2 anchor, Vector2 position, float size, bool faceLeft,
        bool blackAndWhite = false)
    {
        var box = UiKit.NewImage("PortraitBox", parent, UiKit.Ink);
        UiKit.Place(box.rectTransform, anchor, anchor, position, new Vector2(size, size));
        box.raycastTarget = false;
        var image = UiKit.NewImage("Portrait", box.transform, Color.white);
        UiKit.Stretch(image.rectTransform, 4f);
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.sprite = data != null ? UnitArt.Portrait(data.IdleFrame) : null;
        if (image.sprite == null) image.color = Color.clear;
        if (faceLeft) image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        if (blackAndWhite && image.sprite != null)
        {
            image.material = UnitArt.Grayscale();
            image.color = new Color(0.75f, 0.75f, 0.75f, 1f);   // a little dimmer than the owned ones
        }
    }

}
