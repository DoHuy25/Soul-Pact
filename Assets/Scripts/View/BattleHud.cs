using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Battle screen UI, built from code at runtime (uGUI):
//  - one card per player monster along the bottom: portrait, HP bar and its skills as icons
//    (hover an icon for what it does; drag it onto a target when that monster is choosing)
//  - HP bars over enemies, target markers, floating damage numbers
//  - selection ring under the acting monster, log line at the top, result panel
// BattleView drives it; this class only draws.
public class BattleHud : MonoBehaviour
{
    const float HeadHeight = 3.6f;   // world units from a unit's feet to just above its head
    const float Margin = 24f;

    // Card layout in art pixels (Resources/Castle/hud_*, Tools/turnbar/hud_build.py); 1 art px = Px canvas px.
    // The card is cut out of the mockup (Tools/turnbar/hud_cut.py), so the units are the mockup's pixels.
    const float Px = 1f;   // whole art pixels: any other scale drops or doubles pixel rows
    const float CardW = 613f, CardH = 120f, CardGap = 16f, Raise = 12f;
    const float AvatarX = 31f, AvatarY = 27f, AvatarW = 65f, AvatarH = 61f;      // the portrait window
    const float FillX = 122f, FillY = 48f, FillW = 128f, FillH = 20f;            // the red HP bar
    const float NumX = 252f, NumY = 47f, NumW = 60f, NumH = 21f;                 // the number box
    const float EnergyY = 77f, EnergyH = 9f;                                     // energy segments, under the HP bar
    static readonly Color EnergyOn = new Color32(96, 206, 255, 255), EnergyOff = new Color32(34, 40, 52, 255);
    const float SlotX0 = 337f, SlotStep = 64.67f, SlotY = 31f, Slot = 59f, IconInset = 7f;
    const int MaxSlots = 4;
    static readonly Color AvatarBack = new Color32(30, 48, 84, 255);

    class HpView
    {
        public Image Fill;
        public Text Label;
        public float Shown;
        public int Target;
        public int Max;
        public bool Filled;     // a card bar (the art is the colour) rather than an enemy bar
    }

    class SkillSlot
    {
        public SkillDef Skill;
        public Image Frame;
        public Image Icon;
        public Button Button;
        public Text Cost;
    }

    class Card
    {
        public Image Back;
        public Image Portrait;
        public Image AvatarBack;
        public Vector2 Home;
        public readonly List<SkillSlot> Slots = new List<SkillSlot>();
    }

    // Pointer input on a skill icon: tooltip on hover, drag-and-drop onto a target.
    class SlotInput : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler,
        UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public BattleHud Hud;
        public Monster Owner;
        public SkillSlot Slot;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { if (Hud.dragged == null) Hud.ShowTip(Slot, Slot.Skill.Name, Describe(Slot.Skill), Slot.Frame.rectTransform); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => Hud.HideTip(Slot);
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) => Hud.BeginDrag(Owner, Slot, e.position);
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => Hud.MoveDrag(Slot, e.position);
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e) => Hud.EndDrag(Slot);
    }

    class Marker
    {
        public RectTransform Root;
        public bool OverBar;
    }

    class FloatText
    {
        public Text Text;
        public Vector3 World;
        public float Born;
    }

    Dictionary<Monster, UnitSpriteAnimator> views;
    readonly Dictionary<Monster, HpView> hp = new Dictionary<Monster, HpView>();
    readonly Dictionary<Monster, Card> cards = new Dictionary<Monster, Card>();
    readonly Dictionary<Monster, RectTransform> enemyBars = new Dictionary<Monster, RectTransform>();
    readonly Dictionary<Monster, Marker> markers = new Dictionary<Monster, Marker>();
    readonly List<FloatText> floats = new List<FloatText>();
    RectTransform canvasRect, worldLayer;
    Text logText;
    RectTransform tip;
    Text tipName, tipText;
    object tipFor;   // the skill slot or status icon the tooltip belongs to

    // Hovering a status icon shows what the state does.
    class TipInput : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public BattleHud Hud;
        public string Title, Body;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Hud.ShowTip(this, Title, Body, (RectTransform)transform);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => Hud.HideTip(this);
    }

    // The row of status icons: on top of each card, and just above each enemy's HP bar.
    const float IconSize = 40f, IconGap = 2f;   // 40 px framed icons drawn 1:1
    const float EnemyIconSize = 32f, IconRise = EnemyIconSize + 2f;   // enemies: the "_s" 32 px art, 1:1
    readonly Dictionary<Monster, RectTransform> iconRows = new Dictionary<Monster, RectTransform>();
    readonly Dictionary<Monster, Text> enemyNames = new Dictionary<Monster, Text>();

    // Picking a skill: whose turn it is, what to tell BattleView, and the icon being dragged.
    Monster chooser;
    Action<SkillDef> onDragStart, onDrop;
    SkillSlot dragged;
    Image ghost;
    SpriteRenderer ring;
    Monster active, hovered;

    public void Init(Dictionary<Monster, UnitSpriteAnimator> unitViews, Dictionary<Monster, Sprite> portraits, IReadOnlyList<Monster> party)
    {
        views = unitViews;
        UiKit.SetupCanvas(gameObject, 5, true);
        canvasRect = (RectTransform)transform;
        UiKit.EnsureEventSystem();

        // Things that follow units go in this layer, drawn under the panels.
        worldLayer = UiKit.NewRect("World", transform);
        UiKit.Stretch(worldLayer, 0f);

        // dark plate behind the log line so it reads over the sky
        var logPlate = UiKit.NewFrame("LogPlate", transform, new Color32(150, 120, 70, 255), new Color32(14, 16, 22, 215));
        UiKit.Place(logPlate.Root, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, -4f), new Vector2(1200f, 56f));
        UiKit.NoRaycast(logPlate.Root);
        logText = UiKit.NewText("Log", transform, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Place(logText.rectTransform, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, -12f), new Vector2(1200f, 40f));

        for (int i = 0; i < party.Count; i++)
            cards[party[i]] = BuildCard(party[i], portraits[party[i]], i, party.Count);
        BuildTip();
        BuildPact();
        foreach (var kv in views)
            if (kv.Key.Team == 1) enemyBars[kv.Key] = BuildEnemyBar(kv.Key);
        RefreshEnergy();

        ring = BuildRing();
    }

    // ---------- Called by BattleView ----------

    public void SetLog(string text) => logText.text = text;

    // Highlights whose turn it is: ring under the unit, raised gold card for player monsters.
    public void SetActive(Monster m)
    {
        active = m;
        foreach (var kv in cards)
        {
            bool on = kv.Key == m;
            kv.Value.Back.sprite = UiKit.CastleArt(on && kv.Key.Alive ? "hud_card_on" : "hud_card");
            kv.Value.Back.rectTransform.anchoredPosition = kv.Value.Home + (on ? new Vector2(0f, Raise) : Vector2.zero);
        }
        ring.enabled = m != null;
    }

    // The chooser's skill icons can be dragged; the others stay for reading (hover).
    // dragStart: an icon was picked up (show the valid targets); drop: it was let go (BattleView
    // checks whether it is over a valid target).
    public void ShowSkills(Monster who, Action<SkillDef> dragStart, Action<SkillDef> drop)
    {
        chooser = who;
        RefreshEnergy();
        onDragStart = dragStart;
        onDrop = drop;
        foreach (var kv in cards)
            foreach (var slot in kv.Value.Slots)
                slot.Button.interactable = kv.Key == who;
        SetLog($"{who.Name}: kéo một chiêu vào mục tiêu");
    }

    // ---------- Pact (Khế Ước) ----------
    // The button above the cards that appears when the gauge (on the turn bar) is full.
    UiKit.Frame pactButton;
    Text pactButtonText;
    Action onPact;

    void BuildPact()
    {
        var root = UiKit.NewRect("Pact", transform);
        UiKit.Place(root, UiKit.BottomCenter, UiKit.BottomCenter, new Vector2(0f, Margin + CardH * Px + 40f), new Vector2(296f, 40f));
        pactButton = UiKit.NewButton("PactButton", root, () => onPact?.Invoke());
        UiKit.Place(pactButton.Root, UiKit.TopLeft, UiKit.TopLeft, Vector2.zero, new Vector2(296f, 40f));
        pactButtonText = UiKit.NewText("Label", pactButton.Root, 16, TextAnchor.MiddleCenter, UiKit.Gold);
        UiKit.Stretch(pactButtonText.rectTransform, 4f);
        pactButtonText.raycastTarget = false;
        UiKit.NoRaycast(root);
        pactButton.Fill.raycastTarget = true;   // NoRaycast took the button's own click target too
        pactButton.Root.gameObject.SetActive(false);
    }

    // Shows the button for the monster picking now; null hides it.
    public void ShowPact(SkillDef pact, Action pick)
    {
        onPact = pick;
        pactButton.Root.gameObject.SetActive(pact != null);
        if (pact != null) pactButtonText.text = pact.Name;
    }

    public void HideCommands()
    {
        ShowPact(null, null);
        CancelDrag();
        chooser = null;
        onDragStart = onDrop = null;
        foreach (var card in cards.Values)
            foreach (var slot in card.Slots) slot.Button.interactable = false;
        HideTip(tipFor);
    }

    void BeginDrag(Monster owner, SkillSlot slot, Vector2 screen)
    {
        if (owner != chooser || chooser == null || dragged != null) return;
        if (!owner.CanUse(slot.Skill))
        {
            SetLog($"Không đủ năng lượng: {slot.Skill.Name} cần {slot.Skill.Cost}, đang có {owner.Energy}.");
            return;
        }
        dragged = slot;
        HideTip(tipFor);
        slot.Frame.sprite = UiKit.CastleArt("hud_slot_on");
        slot.Icon.color = new Color(1f, 1f, 1f, 0.35f);
        ghost = UiKit.NewImage("Dragged " + slot.Skill.Name, transform, new Color(1f, 1f, 1f, 0.9f));
        ghost.sprite = slot.Icon.sprite;
        ghost.raycastTarget = false;
        UiKit.Place(ghost.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(64f, 64f));
        MoveDrag(slot, screen);
        onDragStart?.Invoke(slot.Skill);
    }

    void MoveDrag(SkillSlot slot, Vector2 screen)
    {
        if (slot != dragged || ghost == null) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        ghost.rectTransform.anchoredPosition = local;
        ghost.rectTransform.SetAsLastSibling();
    }

    void EndDrag(SkillSlot slot)
    {
        if (slot != dragged) return;
        var skill = slot.Skill;
        var drop = onDrop;
        CancelDrag();
        drop?.Invoke(skill);
    }

    void CancelDrag()
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
        if (dragged != null)
        {
            dragged.Frame.sprite = UiKit.CastleArt("hud_slot");
            if (chooser != null) Tint(chooser, dragged);
        }
        dragged = null;
    }

    public void ShowTargets(List<Monster> targets)
    {
        ClearTargets();
        foreach (var m in targets)
        {
            var root = UiKit.NewRect("Marker", worldLayer);
            UiKit.Place(root, UiKit.Center, UiKit.BottomCenter, Vector2.zero, new Vector2(34f, 34f));
            var gemEdge = UiKit.NewImage("Edge", root, UiKit.Ink);
            UiKit.Place(gemEdge.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(24f, 24f));
            gemEdge.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            var gem = UiKit.NewImage("Gem", gemEdge.transform, UiKit.Gold);
            UiKit.Stretch(gem.rectTransform, 4f);
            UiKit.NoRaycast(root);
            markers[m] = new Marker { Root = root, OverBar = enemyBars.ContainsKey(m) };
        }
    }

    public void ClearTargets()
    {
        foreach (var mk in markers.Values) Destroy(mk.Root.gameObject);
        markers.Clear();
        hovered = null;
    }

    public void SetHovered(Monster m) => hovered = m;

    // Rebuilds every icon row: taunt, timed states, stat ups, stat downs (hover one for details).
    public void RefreshStatus()
    {
        foreach (var kv in iconRows)
        {
            var m = kv.Key;
            foreach (Transform child in kv.Value) Destroy(child.gameObject);
            kv.Value.DetachChildren();   // Destroy waits for the frame end; childCount must drop now
            var icons = new List<(string art, int count, string title, string body)>();
            if (m.Alive)
            {
                if (m.Taunt > 0) icons.Add(("st_taunt", m.Taunt, "Khiêu khích", $"Đòn đánh đơn của địch phải nhắm vào quái này. Còn {m.Taunt} lượt."));
                foreach (var st in m.Statuses) icons.Add(StatusIcon(m, st.Key, st.Value));
                var ups = new List<string>(); var downs = new List<string>();
                foreach (StatType stat in Enum.GetValues(typeof(StatType)))
                {
                    int stage = m.Stage(stat);
                    if (stage > 0) ups.Add($"{StatName(stat)} {stage:+#}");
                    if (stage < 0) downs.Add($"{StatName(stat)} {stage:-#}");
                }
                if (ups.Count > 0) icons.Add(("st_buff", 0, "Tăng chỉ số", string.Join(", ", ups) + "."));
                if (downs.Count > 0) icons.Add(("st_debuff", 0, "Giảm chỉ số", string.Join(", ", downs) + "."));
            }
            bool centred = enemyNames.ContainsKey(m);
            float size = centred ? EnemyIconSize : IconSize;
            float x0 = centred ? -(icons.Count * (size + IconGap) - IconGap) / 2f : 0f;
            for (int i = 0; i < icons.Count; i++)
                BuildIcon(kv.Value, icons[i], x0 + i * (size + IconGap), size);
            // enemy name sits above the icons when there are some, right on the HP bar when not
            if (centred) enemyNames[m].rectTransform.anchoredPosition = new Vector2(0f, icons.Count > 0 ? IconRise : 0f);
        }
        if (tipFor is TipInput) HideTip(tipFor);   // its icon was just destroyed
        RefreshEnergy();
    }

    static (string, int, string, string) StatusIcon(Monster m, StatusType s, int turns)
    {
        switch (s)
        {
            case StatusType.Burn: return ("st_burn", turns, "Bỏng", $"Mất {Monster.BurnPercent}% máu tối đa cuối mỗi vòng. Còn {turns} lượt.");
            case StatusType.Poison: return ("st_poison", turns, "Độc", $"Mất {Monster.PoisonPercent}% máu tối đa cuối mỗi vòng. Còn {turns} lượt.");
            case StatusType.Stun: return ("st_stun", turns, "Choáng", $"Mất {turns} hành động tiếp theo.");
            case StatusType.Shield: return ("st_shield", turns, "Lá chắn", $"Chặn thêm {m.Shield} sát thương. Còn {turns} lượt.");
            default: return ("st_regen", turns, "Hồi phục", $"Hồi {Monster.RegenPercent}% máu tối đa cuối mỗi vòng. Còn {turns} lượt.");
        }
    }

    void BuildIcon(RectTransform row, (string art, int count, string title, string body) info, float x, float size)
    {
        var plate = UiKit.NewImage(info.title, row, Color.white);   // the art carries its own frame
        plate.sprite = UiKit.CastleArt(size < IconSize ? info.art + "_s" : info.art);
        UiKit.Place(plate.rectTransform, UiKit.BottomLeft, UiKit.BottomLeft, new Vector2(x, 0f), new Vector2(size, size));
        if (info.count > 0)
        {
            var n = UiKit.NewText("Turns", plate.transform, 16, TextAnchor.LowerRight, Color.white);
            UiKit.Place(n.rectTransform, UiKit.BottomLeft, UiKit.BottomLeft, new Vector2(0f, 1f), new Vector2(size - 3f, 18f));
            n.text = info.count.ToString();
            n.raycastTarget = false;
            Rim(n);
        }
        var input = plate.gameObject.AddComponent<TipInput>();
        input.Hud = this; input.Title = info.title; input.Body = info.body;
    }

    static RectTransform NewIconRow(Transform parent, Vector2 anchor, Vector2 position)
    {
        var row = UiKit.NewRect("Status", parent);
        // pivot on the bottom edge: the row grows upward from position, never over the bars below it
        UiKit.Place(row, anchor, new Vector2(anchor.x, 0f), position, new Vector2(0f, IconSize));
        return row;
    }

    // The bar drains smoothly towards the new value.
    public void SetHp(Monster m, int value)
    {
        if (!hp.TryGetValue(m, out var view)) return;
        view.Target = value;
        if (value <= 0 && cards.TryGetValue(m, out var card))
        {
            card.Portrait.color = UiKit.Dead;
            card.AvatarBack.color = UiKit.Dead;
            foreach (var slot in card.Slots) slot.Icon.color = UiKit.Dead;
        }
    }

    public void ShowPopup(Monster m, string text, Color color)
    {
        var t = UiKit.NewText("Popup", worldLayer, 32, TextAnchor.MiddleCenter, color);
        UiKit.Place(t.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(300f, 40f));
        t.text = text;
        floats.Add(new FloatText
        {
            Text = t,
            World = views[m].transform.position + Vector3.up * (HeadHeight - 0.8f),
            Born = Time.time,
        });
    }

    // "BỎ CUỘC" button in the top-right corner; asks once before giving up (counts as a loss).
    GameObject surrender, surrenderAsk;

    public void ShowSurrender(Action onConfirm)
    {
        // the button is the painted plate (Resources/Castle/btn_surrender, lettering included)
        var image = UiKit.NewImage("Surrender", transform, Color.white);
        image.sprite = UiKit.CastleArt("btn_surrender");
        image.preserveAspect = true;
        UiKit.Place(image.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Margin - 64f, -Margin), new Vector2(270f, 90f));   // left of the settings gear
        UiKit.MakeButton(image, image, UiKit.Tint(), () => AskSurrender(onConfirm));
        surrender = image.gameObject;
    }

    void AskSurrender(Action onConfirm)
    {
        if (surrenderAsk != null) return;
        var dim = UiKit.NewImage("SurrenderAsk", transform, new Color(0f, 0f, 0f, 0.6f));
        UiKit.Stretch(dim.rectTransform, 0f);
        surrenderAsk = dim.gameObject;
        // Resources/Castle/quit_frame: the whole question is painted; the two plates are buttons on it
        var box = ArtImage("quit_frame", dim.transform, UiKit.Center, Vector2.zero, new Vector2(1018f, 460f));
        ArtPlate(box, "quit_yes", 80f, 258f, 406f, 122f, () =>
        {
            Destroy(surrenderAsk);
            onConfirm();
        });
        ArtPlate(box, "quit_no", 528f, 258f, 408f, 122f, () => Destroy(surrenderAsk));
    }

    // A picture from Resources/Castle (size in its own pixels, the art is cut at 2x).
    static RectTransform ArtImage(string art, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var image = UiKit.NewImage(art, parent, Color.white);
        image.sprite = UiKit.CastleArt(art);
        UiKit.Place(image.rectTransform, anchor, anchor, position, size);
        return image.rectTransform;
    }

    // A painted plate laid exactly over the same spot of its window picture, so it can light up.
    static RectTransform ArtPlate(RectTransform window, string art, float x, float y, float w, float h, Action onClick)
    {
        var plate = ArtImage(art, window, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        var image = plate.GetComponent<Image>();
        UiKit.MakeButton(image, image, UiKit.Tint(), onClick);
        return plate;
    }

    public void ShowResult(bool playerWon, string buttonLabel, Action onContinue)
    {
        if (surrender != null) Destroy(surrender);
        if (surrenderAsk != null) Destroy(surrenderAsk);
        HideCommands();
        ClearTargets();
        SetActive(null);

        var dim = UiKit.NewImage("Result", transform, new Color(0f, 0f, 0f, 0.55f));
        UiKit.Stretch(dim.rectTransform, 0f);
        // Resources/Castle/result_frame with the plate button (result_btn) on it; positions in its pixels
        var box = ArtImage("result_frame", dim.transform, UiKit.Center, Vector2.zero, new Vector2(702f, 386f));
        var title = MonsterCard.Label(box, playerWon ? "CHIẾN THẮNG!" : "THẤT BẠI", 80, playerWon ? UiKit.Gold : UiKit.Enemy,
            TextAnchor.MiddleCenter, 0f, 66f, 702f, 100f);
        var rim = title.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color32(110, 40, 8, 255);
        rim.effectDistance = new Vector2(3f, -3f);
        var plate = ArtPlate(box, "result_btn", 144f, 194f, 418f, 132f, onContinue);
        MonsterCard.Label(plate, buttonLabel.ToUpper(), 32, Color.white, TextAnchor.MiddleCenter, 0f, 0f, 418f, 128f);
    }

    // ---------- Per frame ----------

    void Update()
    {
        foreach (var view in hp.Values)
        {
            if (Mathf.Approximately(view.Shown, view.Target)) continue;
            view.Shown = Mathf.MoveTowards(view.Shown, view.Target, view.Max * 1.5f * Time.deltaTime);
            Refresh(view);
        }
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;

        foreach (var kv in enemyBars)
        {
            kv.Value.gameObject.SetActive(hp[kv.Key].Shown > 0f);
            kv.Value.anchoredPosition = ToCanvas(cam, Head(kv.Key));
        }

        float bob = Mathf.Sin(Time.time * 6f) * 6f;
        foreach (var kv in markers)
        {
            float lift = kv.Value.OverBar ? 46f : 10f;   // enemies have a name and HP bar above the head
            if (kv.Value.OverBar && iconRows[kv.Key].childCount > 0) lift += IconRise;
            kv.Value.Root.anchoredPosition = ToCanvas(cam, Head(kv.Key)) + new Vector2(0f, lift + bob);
            kv.Value.Root.localScale = Vector3.one * (kv.Key == hovered ? 1.5f : 1f);
        }

        for (int i = floats.Count - 1; i >= 0; i--)
        {
            var f = floats[i];
            float age = Time.time - f.Born;
            if (age > 1f)
            {
                Destroy(f.Text.gameObject);
                floats.RemoveAt(i);
                continue;
            }
            f.Text.rectTransform.anchoredPosition = ToCanvas(cam, f.World) + new Vector2(0f, age * 70f);
            var c = f.Text.color;
            c.a = 1f - age * age;
            f.Text.color = c;
        }

        if (active != null && ring.enabled)
        {
            var unit = views[active];
            ring.transform.position = unit.transform.position;
            ring.sortingOrder = unit.GetComponent<SpriteRenderer>().sortingOrder - 1;
        }
    }

    // ---------- Building ----------

    // One card: portrait, HP bar with the number, up to four skill icons.
    Card BuildCard(Monster m, Sprite portrait, int index, int count)
    {
        var card = new Card();
        card.Back = UiKit.NewImage("Card " + m.Name, transform, Color.white);
        card.Back.sprite = UiKit.CastleArt("hud_card");
        card.Back.raycastTarget = false;
        float width = CardW * Px, total = count * width + (count - 1) * CardGap;
        card.Home = new Vector2(-total / 2f + width / 2f + index * (width + CardGap), Margin);
        UiKit.Place(card.Back.rectTransform, UiKit.BottomCenter, UiKit.BottomCenter, card.Home, new Vector2(width, CardH * Px));
        var root = card.Back.rectTransform;

        card.AvatarBack = Piece(root, "hud_avatar_mask", AvatarX, AvatarY, AvatarW, AvatarH);
        card.AvatarBack.color = AvatarBack;
        card.AvatarBack.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        card.Portrait = UiKit.NewImage("Portrait", card.AvatarBack.transform, Color.white);
        UiKit.Stretch(card.Portrait.rectTransform, 0f);
        card.Portrait.sprite = portrait;
        card.Portrait.preserveAspect = true;
        card.Portrait.raycastTarget = false;

        var fill = Piece(root, "hud_hp", FillX, FillY, FillW, FillH);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        var label = UiKit.NewText("Hp", root, 16, TextAnchor.MiddleCenter, Color.white);
        PlaceArt(label.rectTransform, NumX, NumY, NumW, NumH);
        hp[m] = NewHpView(m, fill, label, true);
        energy[m] = BuildEnergy(root, new Vector2(FillX * Px, -EnergyY * Px), new Vector2(FillW * Px, EnergyH * Px), 3f);
        // on top of the card, resting on the stone just above the HP bar
        iconRows[m] = NewIconRow(root, UiKit.TopLeft, new Vector2(FillX * Px, -16f * Px));   // resting on the stone's top edge

        for (int i = 0; i < Mathf.Min(MaxSlots, m.Skills.Count); i++)
        {
            var slot = new SkillSlot { Skill = m.Skills[i] };
            slot.Frame = Piece(root, "hud_slot", Mathf.Round(SlotX0 + i * SlotStep), SlotY, Slot, Slot);
            slot.Icon = UiKit.NewImage("Icon", slot.Frame.transform, Color.white);
            UiKit.Stretch(slot.Icon.rectTransform, IconInset * Px);
            slot.Icon.sprite = MonsterCard.Art(MonsterCard.Icon(slot.Skill));
            slot.Icon.raycastTarget = false;
            if (slot.Skill.Cost > 0)
            {
                // the energy it costs, in the slot's top-right corner
                slot.Cost = UiKit.NewText("Cost", slot.Frame.transform, 16, TextAnchor.UpperRight, UiKit.Gold);
                UiKit.Stretch(slot.Cost.rectTransform, 4f);
                slot.Cost.text = slot.Skill.Cost.ToString();
                Rim(slot.Cost);
            }
            // clicking alone does nothing: the skill is used by dragging it onto a target
            slot.Button = UiKit.MakeButton(slot.Frame, slot.Frame, UiKit.Tint(1.2f), () => { }, clickSound: false);
            slot.Button.interactable = false;
            var colors = slot.Button.colors;
            colors.disabledColor = Color.white;   // not your turn: still readable, just not clickable
            slot.Button.colors = colors;
            var input = slot.Frame.gameObject.AddComponent<SlotInput>();
            input.Hud = this;
            input.Owner = m;
            input.Slot = slot;
            card.Slots.Add(slot);
        }
        return card;
    }

    static void Rim(Text text)
    {
        var rim = text.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color(0f, 0f, 0f, 0.9f);
        rim.effectDistance = new Vector2(2f, -2f);
    }

    // One energy bar per monster (cards and enemy bars): MaxEnergy segments, lit up to its energy.
    readonly Dictionary<Monster, Image[]> energy = new Dictionary<Monster, Image[]>();

    static Image[] BuildEnergy(Transform parent, Vector2 topLeft, Vector2 size, float gap)
    {
        var segments = new Image[Monster.MaxEnergy];
        float w = (size.x - gap * (segments.Length - 1)) / segments.Length;
        for (int i = 0; i < segments.Length; i++)
        {
            var back = UiKit.NewImage("Energy" + i, parent, UiKit.Ink);
            UiKit.Place(back.rectTransform, UiKit.TopLeft, UiKit.TopLeft, topLeft + new Vector2(i * (w + gap), 0f), new Vector2(w, size.y));
            back.raycastTarget = false;
            segments[i] = UiKit.NewImage("Fill", back.transform, EnergyOff);
            UiKit.Stretch(segments[i].rectTransform, 1f);
            segments[i].raycastTarget = false;
        }
        return segments;
    }

    // Energy bars, and the skills a monster can't pay for greyed out.
    public void RefreshEnergy()
    {
        foreach (var kv in energy)
        {
            int lit = kv.Key.Alive ? kv.Key.Energy : 0;
            for (int i = 0; i < kv.Value.Length; i++) kv.Value[i].color = i < lit ? EnergyOn : EnergyOff;
        }
        foreach (var kv in cards)
            if (kv.Key.Alive)
                foreach (var slot in kv.Value.Slots) Tint(kv.Key, slot);
    }

    static void Tint(Monster owner, SkillSlot slot) =>
        slot.Icon.color = owner.CanUse(slot.Skill) ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.6f);

    Image Piece(RectTransform parent, string art, float x, float y, float w, float h)
    {
        var image = UiKit.NewImage(art, parent, Color.white);
        image.sprite = UiKit.CastleArt(art);
        image.raycastTarget = false;
        PlaceArt(image.rectTransform, x, y, w, h);
        return image;
    }

    // Top-left corner (x, y) and size in art pixels, inside a card.
    static void PlaceArt(RectTransform rt, float x, float y, float w, float h) =>
        UiKit.Place(rt, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x * Px, -y * Px), new Vector2(w * Px, h * Px));

    // ---------- Skill tooltip ----------

    void BuildTip()
    {
        var box = UiKit.NewFrame("SkillTip", transform, new Color32(92, 100, 112, 255), new Color32(27, 33, 39, 240));
        tip = box.Root;
        UiKit.NoRaycast(tip);
        tipName = UiKit.NewText("Name", tip, 32, TextAnchor.MiddleLeft, UiKit.Gold);
        UiKit.Place(tipName.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(16f, -8f), new Vector2(448f, 36f));
        tipText = UiKit.NewText("Text", tip, 16, TextAnchor.UpperLeft, Color.white);
        UiKit.Place(tipText.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(16f, -48f), new Vector2(448f, 40f));
        tipText.horizontalOverflow = HorizontalWrapMode.Wrap;
        tip.gameObject.SetActive(false);
    }

    void ShowTip(object owner, string title, string body, RectTransform icon)
    {
        tipFor = owner;
        tipName.text = title;
        tipText.text = body;
        // above the icon, kept on screen
        Vector3 top = icon.TransformPoint(new Vector3(icon.rect.center.x, icon.rect.yMax, 0f));
        Vector2 local = canvasRect.InverseTransformPoint(top);
        const float w = 480f, h = 96f;
        float halfW = canvasRect.rect.width / 2f;
        float x = Mathf.Clamp(local.x, -halfW + w / 2f + 8f, halfW - w / 2f - 8f);
        UiKit.Place(tip, UiKit.Center, UiKit.BottomCenter, new Vector2(x, local.y + 10f), new Vector2(w, h));
        tip.SetAsLastSibling();
        tip.gameObject.SetActive(true);
    }

    void HideTip(object owner)
    {
        if (owner != tipFor || tip == null) return;
        tipFor = null;
        tip.gameObject.SetActive(false);
    }

    RectTransform BuildEnemyBar(Monster m)
    {
        var root = UiKit.NewRect("Bar " + m.Name, worldLayer);
        // just the name and a thin bar (no level, no HP numbers)
        UiKit.Place(root, UiKit.Center, UiKit.BottomCenter, Vector2.zero, new Vector2(160f, 38f));

        var name = UiKit.NewText("Name", root, 16, TextAnchor.MiddleCenter, Color.white);
        UiKit.Place(name.rectTransform, UiKit.TopCenter, UiKit.TopCenter, Vector2.zero, new Vector2(320f, 20f));
        name.text = m.Name;
        enemyNames[m] = name;
        var rim = name.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color(0f, 0f, 0f, 0.85f);
        rim.effectDistance = new Vector2(2f, -2f);

        var fill = BuildBar(root, new Vector2(10f, -22f), new Vector2(140f, 8f), 2f);
        hp[m] = NewHpView(m, fill, null, false);
        energy[m] = BuildEnergy(root, new Vector2(10f, -32f), new Vector2(140f, 6f), 2f);
        UiKit.NoRaycast(root);
        // just above the HP bar (its top is 22 px below the top of the plate); added after NoRaycast so icons get hover
        iconRows[m] = NewIconRow(root, UiKit.TopCenter, new Vector2(0f, -21f));
        return root;
    }

    static Image BuildBar(Transform parent, Vector2 topLeft, Vector2 size, float border = 3f)
    {
        var frame = UiKit.NewImage("HpBar", parent, UiKit.Ink);
        UiKit.Place(frame.rectTransform, UiKit.TopLeft, UiKit.TopLeft, topLeft, size);
        var back = UiKit.NewImage("Back", frame.transform, UiKit.HpBack);
        UiKit.Stretch(back.rectTransform, border);
        var fill = UiKit.NewImage("Fill", back.transform, UiKit.HpHigh);
        UiKit.Stretch(fill.rectTransform, 0f);
        return fill;
    }

    static HpView NewHpView(Monster m, Image fill, Text label, bool filled)
    {
        var view = new HpView { Fill = fill, Label = label, Shown = m.Hp, Target = m.Hp, Max = m.MaxHp, Filled = filled };
        Refresh(view);
        return view;
    }

    static void Refresh(HpView view)
    {
        float f = view.Max > 0 ? Mathf.Clamp01(view.Shown / view.Max) : 0f;
        if (view.Filled)
        {
            view.Fill.fillAmount = f;   // the red bar art, cut to the HP left
            view.Label.text = Mathf.CeilToInt(view.Shown).ToString();
            return;
        }
        view.Fill.rectTransform.anchorMax = new Vector2(f, 1f);
        view.Fill.color = f > 0.5f ? UiKit.HpHigh : f > 0.25f ? UiKit.HpMid : UiKit.HpLow;
        if (view.Label != null) view.Label.text = Mathf.CeilToInt(view.Shown) + "/" + view.Max;
    }

    // Yellow ellipse drawn under the acting unit's feet.
    static SpriteRenderer BuildRing()
    {
        const int w = 64, h = 20;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        var pixels = new Color32[w * h];
        float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = (x - cx) / cx, dy = (y - cy) / cy;
            float d = dx * dx + dy * dy;
            pixels[y * w + x] = d <= 1f && d >= 0.55f ? new Color32(255, 214, 64, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        var sr = new GameObject("SelectionRing").AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 26f);
        sr.enabled = false;
        return sr;
    }

    // Just above the monster's real head (monsters differ in height), so an HP bar stays close to
    // its own monster instead of floating over the ones behind it.
    readonly Dictionary<Monster, float> headHeights = new Dictionary<Monster, float>();

    Vector3 Head(Monster m)
    {
        var unit = views[m];
        if (!headHeights.TryGetValue(m, out float height))
        {
            height = HeadHeight;
            var idle = unit.clips.Find(c => c.name == "idle");
            if (idle != null && idle.frames.Length > 0 && idle.frames[0] != null)
            {
                // the top of the drawn body (baked rect), not of the whole frame: most frames have
                // a lot of empty space above the monster, which put the bar far over its head
                var first = idle.frames[0];
                float top = UnitArt.Body(idle.frames).yMax - first.pivot.y;   // pixels above the feet
                height = Mathf.Clamp(top / first.pixelsPerUnit * unit.transform.lossyScale.y + 0.1f, 0.6f, HeadHeight);
            }
            headHeights[m] = height;
        }
        return unit.transform.position + Vector3.up * height;
    }

    Vector2 ToCanvas(Camera cam, Vector3 world)
    {
        Vector2 screen = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        return local;
    }

    public static string StatName(StatType stat)
    {
        switch (stat)
        {
            case StatType.Atk: return "ATK";
            case StatType.Def: return "DEF";
            case StatType.Mag: return "MAG";
            case StatType.Res: return "RES";
            default: return "SPD";
        }
    }

    public static string ElementName(Element e)
    {
        switch (e)
        {
            case Element.Fire: return "Hoả";
            case Element.Water: return "Thuỷ";
            case Element.Wood: return "Mộc";
            case Element.Lightning: return "Lôi";
            case Element.Light: return "Quang";
            case Element.Dark: return "Ám";
            default: return "Vô hệ";
        }
    }

    public static string StatusName(StatusType s)
    {
        switch (s)
        {
            case StatusType.Burn: return "BỎNG";
            case StatusType.Poison: return "ĐỘC";
            case StatusType.Stun: return "CHOÁNG";
            case StatusType.Shield: return "LÁ CHẮN";
            case StatusType.Regen: return "HỒI PHỤC";
            default: return "";
        }
    }

    // What a timed state does (the tooltip line for skills that leave one).
    static string StatusText(SkillDef s)
    {
        switch (s.Status)
        {
            case StatusType.Burn: return $"gây Bỏng {s.Turns} lượt (-{Monster.BurnPercent}% máu/lượt)";
            case StatusType.Poison: return $"gây Độc {s.Turns} lượt (-{Monster.PoisonPercent}% máu/lượt)";
            case StatusType.Stun: return $"gây Choáng (mất {s.Turns} lượt)";
            case StatusType.Shield: return $"Lá chắn {Monster.ShieldPercent}% máu, {s.Turns} lượt";
            case StatusType.Regen: return $"Hồi phục {s.Turns} lượt (+{Monster.RegenPercent}% máu/lượt)";
            case StatusType.Cleanse: return "giải Bỏng, Độc, Choáng";
            default: return "";
        }
    }

    // What a skill does, to whom, and its priority (the skill tooltip).
    public static string Describe(SkillDef s)
    {
        string target = s.Target == TargetType.OneEnemy ? "1 địch"
                      : s.Target == TargetType.AllEnemies ? "toàn bộ địch"
                      : s.Target == TargetType.OneAlly ? "1 đồng đội"
                      : s.Target == TargetType.AllAllies ? "toàn đội" : "bản thân";
        string effect;
        switch (s.Kind)
        {
            case SkillKind.Heal: effect = $"hồi {s.Power} HP, "; break;
            case SkillKind.Guard: effect = $"giảm nửa sát thương, +{Monster.GuardEnergy} năng lượng, "; break;
            case SkillKind.Taunt: effect = "kéo đòn đánh đơn về mình 2 lượt, "; break;
            case SkillKind.Stat: effect = $"{StatName(s.Stat)} {s.Stages:+#;-#}, "; break;
            default:
                effect = $"sức mạnh {s.Power}{(s.Magic ? " phép" : "")}"
                       + (s.Element != Element.None ? $" hệ {ElementName(s.Element)} (khắc {ElementName(Elements.Beats(s.Element))})" : "") + ", ";
                break;
        }
        string text = effect + target;
        if (s.FrontOnly) text += " (hàng trước)";
        if (s.Status != StatusType.None && s.Turns > 0) text += ", " + StatusText(s);
        if (s.Priority != 0) text += $", ưu tiên {s.Priority:+#;-#}";
        return s.Cost > 0 ? $"{text}, tốn {s.Cost} năng lượng" : text;
    }
}
