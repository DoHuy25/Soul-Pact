using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Settings reachable from anywhere: a small gear in the top right corner of every screen (not the
// main menu, which has its own settings page) opens a window with music / effects volume, the two
// music tracks and full screen. Lives across scene loads; created by itself when the game starts.
// While it is open, Esc closes it (the screens check IsOpen and leave that Esc alone).
public class SettingsOverlay : MonoBehaviour
{
    public static bool IsOpen => instance != null && instance.window != null;
    // True while open and on the frame its Esc closed it: screens skip their own Esc then.
    public static bool OwnsEscape => IsOpen || Time.frameCount == escFrame;
    static int escFrame = -1;

    static SettingsOverlay instance;

    // Opens the window from code (the main menu's CÀI ĐẶT).
    public static void Show()
    {
        if (instance == null) Create();
        if (instance.window == null) instance.Open();
    }
    RectTransform root, window;
    GameObject gear;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("SettingsOverlay", typeof(RectTransform));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SettingsOverlay>();
    }

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 900, true);    // above every screen
        root = (RectTransform)transform;
        BuildGear();
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Close();
        UiKit.EnsureEventSystem();
        // the main menu has its own settings page
        gear.SetActive(FindAnyObjectByType<MainMenuView>() == null);
    }

    void Update()
    {
        if (window == null) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            escFrame = Time.frameCount;
            Close();
        }
    }

    // Just the gear, in the top right corner (the screens' own top-right buttons sit left of it);
    // it lights up on hover.
    void BuildGear()
    {
        var icon = UiKit.NewImage("Gear", root, Color.white);
        icon.sprite = GearSprite();
        UiKit.Place(icon.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(40f, 40f));   // 2x the 20 px gear
        UiKit.MakeButton(icon, icon, UiKit.Colors(new Color(0.85f, 0.85f, 0.85f), Color.white, new Color(0.7f, 0.7f, 0.7f)), Toggle,
            clickSound: false);   // Toggle plays it
        gear = icon.gameObject;
    }

    void Toggle()
    {
        GameAudio.Play("click");
        if (window != null) Close();
        else Open();
    }

    void Close()
    {
        if (window == null) return;
        Destroy(window.parent.gameObject);
        window = null;
    }

    void Open()
    {
        var dim = UiKit.NewImage("Dim", root, new Color(0f, 0f, 0f, 0.6f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var outside = dim.gameObject.AddComponent<Button>();     // click outside: close
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);
        gear.transform.SetAsLastSibling();

        // the painted window (Resources/Castle/settings_bg, Tools/settings/build.py), 742 x 922;
        // title, row names, the small buttons and ĐÓNG are in the picture
        var art = UiKit.NewImage("Settings", dim.transform, Color.white);
        art.sprite = UiKit.CastleArt("settings_bg");
        UiKit.Place(art.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(742f, 922f));
        art.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // clicks inside don't close
        window = art.rectTransform;
        Fill();
    }

    static readonly Color Gold = new Color32(255, 206, 84, 255);

    // Positions are pixels of the picture, from its top-left corner.
    void Fill()
    {
        if (window == null) return;
        foreach (Transform child in window) Destroy(child.gameObject);
        Volume(172f, () => GameAudio.MusicVolume, v => GameAudio.MusicVolume = v);
        Volume(264f, () => GameAudio.SfxVolume, v => GameAudio.SfxVolume = v);
        Track(420f, () => GameAudio.BackgroundTrack, id => GameAudio.BackgroundTrack = id);
        Track(570f, () => GameAudio.BattleTrack, id => GameAudio.BattleTrack = id);
        Hit(220f, 780f, 304f, 88f, Close);                                   // ĐÓNG
        // not in a fight: leaving there would dodge a loss (the fight has its own BỎ CUỘC)
        if (SceneManager.GetActiveScene().name != GameSession.ArenaScene) MenuButton();
    }

    // A codex tab plate over the empty space above ĐÓNG; the run is already saved after every change.
    void MenuButton()
    {
        var plate = UiKit.NewImage("ToMenu", window, Color.white);
        plate.sprite = MonsterCard.Art("codex_tab_off", 16, 12, 16, 12);
        plate.type = Image.Type.Sliced;
        UiKit.Place(plate.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(156f, -672f), new Vector2(430f, 64f));
        UiKit.MakeButton(plate, plate, UiKit.Tint(), () => { GameSession.Save(); GameSession.GoToMenu(); });
        Write(plate.transform, "VỀ MÀN HÌNH CHÍNH", Color.white, 0f, 12f, 430f, 40f);
    }

    // "-" and "+" are painted; the value sits between them.
    void Volume(float y, Func<float> get, Action<float> set)
    {
        var value = Write(window, Percent(get()), Gold, 452f, y + 16f, 144f, 40f);
        Hit(372f, y, 76f, 72f, () => { set(Mathf.Round((get() - 0.1f) * 10f) / 10f); value.text = Percent(get()); });
        Hit(600f, y, 76f, 72f, () => { set(Mathf.Round((get() + 0.1f) * 10f) / 10f); value.text = Percent(get()); });
    }

    // "<" and ">" are painted; the track title sits between them.
    void Track(float y, Func<string> get, Action<string> set)
    {
        var title = Write(window, "", Gold, 152f, y + 16f, 440f, 40f);
        UiKit.FitSharp(title, 32);
        void Show() => title.text = GameAudio.Find(get()).Title;
        Show();
        Hit(68f, y, 76f, 72f, () => { set(GameAudio.Step(get(), -1)); Show(); });
        Hit(600f, y, 76f, 72f, () => { set(GameAudio.Step(get(), 1)); Show(); });
    }

    // Invisible button over a painted one; a soft light on hover.
    RectTransform Hit(float x, float y, float w, float h, Action onClick)
    {
        return UiKit.HitArea(window, x, y, w, h, onClick).rectTransform;
    }

    static Text Write(Transform parent, string text, Color color, float x, float y, float w, float h)
    {
        var t = UiKit.NewText("Label", parent, 32, TextAnchor.MiddleCenter, color);
        UiKit.Place(t.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        t.raycastTarget = false;
        t.text = text;
        return t;
    }

    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

    // A 20 x 20 pixel gear: 8 teeth around a ring with a hole.
    static Sprite gearSprite;
    static Sprite GearSprite()
    {
        if (gearSprite != null) return gearSprite;
        const int N = 20;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[N * N];
        var light = new Color32(226, 220, 200, 255);
        var dark = new Color32(40, 34, 28, 255);
        bool Solid(float x, float y)
        {
            float dx = x - 9.5f, dy = y - 9.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f;
            bool tooth = (a % 45f) < 20f;
            return r >= 3f && (r <= 6.5f || (tooth && r <= 9.2f));
        }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool solid = Solid(x, y);
                bool edge = !solid && (Solid(x + 1, y) || Solid(x - 1, y) || Solid(x, y + 1) || Solid(x, y - 1));
                px[y * N + x] = solid ? light : edge ? dark : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        gearSprite = Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f);
        return gearSprite;
    }
}
