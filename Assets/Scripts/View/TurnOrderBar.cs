using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The turn order during a battle, at the top-left: the round number, a bracket, then one octagonal
// portrait per monster in the order they act, and a small ornament under the last one. The monster
// acting (or choosing) now gets the big double-ring frame. Art: Resources/Castle/turn_*
// (Tools/turnbar/build.py, traced from ref2.png; 1 art pixel = 3 file pixels = 2 canvas pixels).
// Builds its own Canvas at runtime, so nothing needs to be set up in the scene.
public class TurnOrderBar : MonoBehaviour
{
    public class Entry
    {
        public object Key;          // the monster this icon stands for
        public Sprite Portrait;
        public bool Enemy;
        public int Priority;        // skill priority; shown as a badge when not 0
    }

    class Slot
    {
        public object Key;
        public RectTransform Root;
        public Image Window;        // the portrait's background, also its octagonal mask
        public Image Portrait;
        public Image Frame;
        public bool Dead;
    }

    // One art pixel on the 1920x1080 canvas; the sizes below are art pixels.
    const float Px = 2f;
    const float Left = 24f;                                     // gap to the left screen edge (canvas px)
    const float CapW = 48f, CapH = 11f, CapY = 41f;
    const float FrameW = 28f, FrameH = 27f, BigW = 42f, BigH = 39f, Gap = 6f, FirstY = 51f;
    const float TailW = 38f, TailH = 19f;
    const float CenterX = Left / Px + CapW / 2f;                // column centre, from the left edge

    static readonly Color WindowBack = new Color32(30, 48, 84, 255);   // same for both teams
    const float OrbSize = 64f;   // art px: the 128 px orb art drawn 1:1
    static readonly Color DeadTint = new Color(0.35f, 0.35f, 0.35f);

    readonly List<Slot> slots = new List<Slot>();
    RectTransform column, tail, orb;
    RectTransform waveBack, waveFront;
    Text orbValue, orbLabel;
    float pactLevel, pactShown;   // 0..1: the target level and the one drawn (it rises smoothly)

    // The liquid: two wave strips (256 px wide, repeating every 64 px) slide past each other inside
    // the orb's round mask; the surface sits WaveTop px under each strip's top edge.
    const float WaveTop = 8f, LiquidBottom = 8f, LiquidHeight = 111f;
    Text roundNumber;
    object current;

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 10, false);
        column = UiKit.NewRect("Column", transform);
        UiKit.Stretch(column, 0f);

        var light = new Color32(222, 224, 228, 255);
        roundNumber = UiKit.NewText("Round", column, 32, TextAnchor.MiddleCenter, light);
        Place(roundNumber.rectTransform, CenterX, 9f, CapW, 20f, true);
        var label = UiKit.NewText("Label", column, 16, TextAnchor.MiddleCenter, light);
        Place(label.rectTransform, CenterX, 28f, CapW, 10f, true);
        label.text = "Round";
        Art("Cap", "turn_cap", CenterX, CapY, CapW, CapH, centered: true);

        tail = Art("Tail", "turn_tail", CenterX, 0f, TailW, TailH, centered: true).rectTransform;

        // the player's Pact (Khế Ước) gauge: a glass orb that fills with red from the bottom
        orb = UiKit.NewRect("Pact", column);
        var shell = UiKit.NewImage("Orb", orb, Color.white);
        shell.sprite = UiKit.CastleArt("pact_orb");
        var inside = UiKit.NewImage("Liquid", orb, Color.white);   // round mask: the orb's inside
        inside.sprite = UiKit.CastleArt("pact_orb_fill");
        inside.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        waveBack = Wave(inside.transform, "pact_wave_back");
        waveFront = Wave(inside.transform, "pact_wave_front");
        var shade = UiKit.NewImage("Shade", orb, Color.white);
        shade.sprite = UiKit.CastleArt("pact_orb_shade");
        var shine = UiKit.NewImage("Shine", orb, Color.white);
        shine.sprite = UiKit.CastleArt("pact_orb_shine");
        foreach (var layer in new Graphic[] { shell, inside, shade, shine }) UiKit.Stretch(layer.rectTransform, 0f);
        orbValue = UiKit.NewText("Value", orb, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(orbValue.rectTransform, 0f);
        orbValue.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        orbLabel = UiKit.NewText("Label", orb, 16, TextAnchor.UpperCenter, UiKit.Gold);
        UiKit.Place(orbLabel.rectTransform, UiKit.BottomCenter, UiKit.TopCenter, new Vector2(0f, -2f), new Vector2(160f, 20f));
        orbLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        UiKit.NoRaycast(orb);
        SetPact(0, false);
        SetRound(1);
        Layout();
    }

    public void SetRound(int round) => roundNumber.text = round.ToString();

    static RectTransform Wave(Transform parent, string art)
    {
        var image = UiKit.NewImage(art, parent, Color.white);
        image.sprite = UiKit.CastleArt(art);
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(256f, 128f);
        return rt;
    }

    // The liquid sloshes: the back wave drifts left, the front one right, both bob a little.
    void Update()
    {
        if (waveFront == null) return;
        pactShown = Mathf.MoveTowards(pactShown, pactLevel, Time.deltaTime * 0.6f);
        bool any = pactShown > 0.005f;
        waveBack.gameObject.SetActive(any);
        waveFront.gameObject.SetActive(any);
        if (!any) return;
        float t = Time.time, level = LiquidBottom + pactShown * LiquidHeight;
        PlaceWave(waveBack, -(t * 16f % 64f), level + 3f + Mathf.Sin(t * 1.7f + 1f) * 1.5f);
        PlaceWave(waveFront, -64f + (t * 24f % 64f), level + Mathf.Sin(t * 2.2f) * 1.5f);
    }

    // x: strip offset (-64..0), surface: height of the surface above the orb's bottom; whole pixels only.
    static void PlaceWave(RectTransform wave, float x, float surface) =>
        wave.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(surface + WaveTop));

    // Pact gauge, 0..Battle.PactMax; used: spent this battle (the orb stays empty).
    public void SetPact(int value, bool used)
    {
        pactLevel = used ? 0f : Mathf.Clamp01(value / (float)Battle.PactMax);
        orbValue.text = used ? "" : value.ToString();
        orbLabel.text = used ? "KHẾ ƯỚC ĐÃ DÙNG" : "KHẾ ƯỚC";
    }

    public void Show(List<Entry> entries)
    {
        foreach (var s in slots) Destroy(s.Root.gameObject);
        slots.Clear();

        foreach (var e in entries)
        {
            var slot = new Slot { Key = e.Key };

            slot.Root = UiKit.NewRect("Slot", column);
            slot.Window = UiKit.NewImage("Window", slot.Root, WindowBack);
            UiKit.Stretch(slot.Window.rectTransform, 0f);
            slot.Window.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            slot.Portrait = UiKit.NewImage("Portrait", slot.Window.rectTransform, Color.white);
            UiKit.Stretch(slot.Portrait.rectTransform, 0f);
            slot.Portrait.sprite = e.Portrait;
            slot.Portrait.preserveAspect = true;
            slot.Portrait.raycastTarget = false;
            if (e.Enemy) slot.Portrait.rectTransform.localScale = new Vector3(-1f, 1f, 1f);   // enemies face left

            slot.Frame = UiKit.NewImage("Frame", slot.Root, Color.white);
            UiKit.Stretch(slot.Frame.rectTransform, 0f);
            slot.Frame.raycastTarget = false;

            if (e.Priority != 0)
            {
                var badge = UiKit.NewText("Priority", slot.Root, 16, TextAnchor.LowerRight,
                    e.Priority > 0 ? new Color(1f, 0.85f, 0.2f) : new Color(0.7f, 0.8f, 1f));
                badge.text = e.Priority > 0 ? "+" + e.Priority : e.Priority.ToString();
                UiKit.Stretch(badge.rectTransform, 6f);
            }
            slots.Add(slot);
        }
        Layout();
    }

    // Gives the monster that is acting (or choosing) now the big frame. Pass null to clear.
    public void SetCurrent(object key)
    {
        current = key;
        Layout();
    }

    // Greys out a monster that has fainted (it will skip its turn if it hadn't acted yet).
    public void SetDead(object key)
    {
        foreach (var s in slots)
        {
            if (s.Key != key) continue;
            s.Dead = true;
            s.Portrait.color = DeadTint;
            s.Window.color = DeadTint * s.Window.color;
        }
    }

    // Stacks the frames under the bracket, the ornament last.
    void Layout()
    {
        if (column == null) return;
        float y = FirstY;
        foreach (var s in slots)
        {
            bool big = current != null && s.Key == current;
            float w = big ? BigW : FrameW, h = big ? BigH : FrameH;
            Place(s.Root, CenterX, y, w, h, true);
            s.Window.sprite = UiKit.CastleArt(big ? "turn_window_big" : "turn_window");
            s.Frame.sprite = UiKit.CastleArt(big ? "turn_frame_big" : "turn_frame");
            s.Root.SetAsLastSibling();
            y += h + Gap;
        }
        Place(tail, CenterX, y - 2f, TailW, TailH, true);
        Place(orb, CenterX, y - 2f + TailH + 4f, OrbSize, OrbSize, true);
    }

    Image Art(string name, string art, float x, float y, float w, float h, bool centered)
    {
        var image = UiKit.NewImage(name, column, Color.white);
        image.sprite = UiKit.CastleArt(art);
        image.raycastTarget = false;
        Place(image.rectTransform, x, y, w, h, centered);
        return image;
    }

    // Places in art pixels: x is the centre (centered) or left edge, y the top, from the top-left corner.
    static void Place(RectTransform rt, float x, float y, float w, float h, bool centered)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(centered ? 0.5f : 0f, 1f);
        rt.anchoredPosition = new Vector2(x * Px, -y * Px);
        rt.sizeDelta = new Vector2(w * Px, h * Px);
    }
}
