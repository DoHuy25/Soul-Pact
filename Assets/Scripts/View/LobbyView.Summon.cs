using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lobby: the summoning hall (summon, the team), the list of owned monsters and a monster's details.
public partial class LobbyView
{
    // ---------- Điện triệu hồi: the hall ----------

    // The summoning hall: the painted room, a magic circle on the floor, the summon button, the
    // team and a way to the full monster list. Summoning plays the ritual right here.
    void BuildSummon()
    {
        var black = UiKit.NewImage("Black", panelRoot, new Color32(6, 10, 16, 255));
        UiKit.Stretch(black.rectTransform, 0f);
        var hall = UiKit.NewRect("SummonHall", panelRoot);
        UiKit.Place(hall, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(ArtWidth, ArtHeight));
        var picture = UiKit.NewImage("Backdrop", hall, Color.white);
        UiKit.Stretch(picture.rectTransform, 0f);
        picture.sprite = Art("summon_hall");
        if (picture.sprite == null) picture.color = new Color32(16, 28, 34, 255);

        ritual = SummonRitual.Create(hall);
        ritual.Idle();
        hallHud = UiKit.NewRect("Hud", hall);
        UiKit.Stretch(hallHud, 0f);
        BuildHallHud();
    }

    // Everything on top of the hall that changes with the save: gold, team, buttons.
    void BuildHallHud()
    {
        foreach (Transform child in hallHud) Destroy(child.gameObject);
        hallButtons.Clear();
        var run = GameSession.Run;
        MonsterCard.Label(hallHud, "ĐIỆN TRIỆU HỒI", 64, UiKit.Gold, TextAnchor.MiddleLeft, 40f, 24f, 800f, 72f);
        UiKit.Coin(hallHud, new Vector2(44f, -99f));
        MonsterCard.Label(hallHud, run.Gold.ToString(), 32, UiKit.Gold, TextAnchor.MiddleLeft, 96f, 98f, 400f, 40f);
        hallButtons.Add(Clickable(MonsterCard.Button(hallHud, "RỜI ĐIỆN", "stone", 1640f, 24f, 190f, 63f, Close)));   // left of the settings gear

        // "Quái của bạn" sign and the team cards, bottom left (drawn like the mockup,
        // Tools/summon_hall/team_ref.png; art: Resources/Castle/team_*.png).
        var sign = UiKit.NewImage("RosterSign", hallHud, Color.white);
        UiKit.Place(sign.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(24f, -648f), new Vector2(464f, 110f));
        sign.sprite = HallSprite("team_sign", 80, 0, 80, 0);
        sign.type = Image.Type.Sliced;
        var signButton = UiKit.MakeButton(sign, sign, Warm(), () => Open(Panel.Roster));
        MonsterCard.Label(sign.transform, $"QUÁI CỦA BẠN ({run.Roster.Count})", 48, Color.white, TextAnchor.MiddleCenter, 0f, 0f, 464f, 110f);
        hallButtons.Add(signButton);

        MonsterCard.Label(hallHud, "ĐỘI HÌNH", 48, UiKit.Gold, TextAnchor.MiddleLeft, 39f, 772f, 400f, 56f);
        for (int i = 0; i < ArenaRun.TeamSize; i++)
        {
            float x = 35f + i * 198f;
            var card = UiKit.NewImage("TeamCard", hallHud, Color.white);
            UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -836f), new Vector2(180f, 207f));
            card.sprite = HallSprite("team_card");
            if (i >= run.Team.Count)
            {
                card.raycastTarget = false;
                MonsterCard.Label(card.transform, "(trống)", 16, UiKit.Muted, TextAnchor.MiddleCenter, 0f, 92f, 180f, 24f);
                continue;
            }
            var owned = run.Team[i];
            var button = UiKit.MakeButton(card, card, UiKit.Tint(1.2f), () => ShowMonster(owned, Panel.Summon));
            var data = GameSession.Db.Find(owned.Id);
            if (data != null) MonsterInBox(card.transform, data, false, new Vector2(90f, 146f), 118f, 118f);
            var name = MonsterCard.Label(card.transform, GameSession.NameOf(owned.Id), 16, Color.white, TextAnchor.MiddleCenter, 4f, 150f, 172f, 22f);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            MonsterCard.Label(card.transform, "Lv" + owned.Level, 16, UiKit.Gold, TextAnchor.MiddleCenter, 4f, 172f, 172f, 22f);
            hallButtons.Add(button);
        }

        // Summon, bottom right
        var summon = MonsterCard.Button(hallHud, SummonLabel(run), "gold", 1440f, 986f, 450f, 69f, DoSummon);
        if (run.FreeSummonUsed) UiKit.Coin(summon.Root, new Vector2(450f - 70f, -15f));
        if (!run.CanSummon) summon.Fill.color = new Color(0.55f, 0.55f, 0.55f, 1f);
        hallButtons.Add(Clickable(summon));
        if (note != null)
            MonsterCard.Label(hallHud, note, 16, new Color32(255, 140, 120, 255), TextAnchor.MiddleRight, 1040f, 954f, 850f, 24f);
        else if (!run.FreeSummonUsed)
            MonsterCard.Label(hallHud, $"Còn {run.FreeSummonsLeft} lượt triệu hồi miễn phí - mỗi lượt 1 quái chui lên từ vòng tròn ma thuật.", 16, UiKit.Gold,
                TextAnchor.MiddleRight, 1040f, 954f, 850f, 24f);
    }

    static Button Clickable(UiKit.Frame frame) => frame.Root.GetComponent<Button>();

    void SetHallButtons(bool on)
    {
        foreach (var b in hallButtons) if (b != null) b.interactable = on;
    }

    // Summon button text: the free summon first, then the price.
    static string SummonLabel(ArenaRun run) =>
        run.FreeSummonUsed ? $"TRIỆU HỒI   {ArenaRun.SummonCost}      " : $"TRIỆU HỒI MIỄN PHÍ ({run.FreeSummonsLeft}/{ArenaRun.FreeSummonCount})";

    // Pays (or uses the free summon), then the circle lights up and the new monsters rise from it.
    void DoSummon()
    {
        var run = GameSession.Run;
        if (ritual == null || ritual.Playing) return;
        if (!run.CanSummon)
        {
            note = $"Cần {ArenaRun.SummonCost} vàng (đang có {run.Gold}). Vàng kiếm được trong hầm ngục.";
            BuildHallHud();
            return;
        }
        var got = GameSession.Summon();
        if (got.Count == 0) return;
        note = null;
        SetHallButtons(false);   // the hud (team, gold) is rebuilt when the monster is up
        var data = got.Select(r => GameSession.Db.Find(r.Monster.Id)).ToList();
        ritualRoutine = StartCoroutine(ritual.Play(data, (i, monster) =>
        {
            var r = got[i];
            var m = r.Monster;
            string tag = r.New ? $"{GameSession.NameOf(m.Id)}  Lv{m.Level}"
                       : r.Revived ? $"{GameSession.NameOf(m.Id)} hồi sinh!"
                       : $"{GameSession.NameOf(m.Id)} +{r.Exp} EXP" + (r.LevelsGained > 0 ? $"  Lên Lv{m.Level}!" : "");
            ritual.Tag(tag, monster.anchoredPosition.x, ritual.Floor.y + 6f, 480f);
            var image = monster.GetComponent<Image>();
            image.raycastTarget = true;
            var b = monster.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => ShowMonster(m, Panel.Summon));
        }, () =>
        {
            ritualRoutine = null;
            BuildHallHud();
        }));
    }

    // "Quái của bạn", in the codex's look (stone window, arch cards, chain scroll bar): the team
    // (up to 3) in a column on the left, every owned monster in a scrolling grid on the right, 4 to
    // a row. Click a card for its details, where it can join or leave the team.
    void BuildRoster()
    {
        const float W = 1376f, H = 768f;
        const float CardW = 143f, CardH = 190f, ViewW = 960f, ViewH = 575f;
        const float CardScale = 2f, StepX = 156f * CardScale, StepY = 200f * CardScale;   // whole-number scale keeps the pixel art sharp
        const int Columns = 3;
        var run = GameSession.Run;

        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.7f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var window = UiKit.NewImage("Roster", dim.transform, Color.white);
        UiKit.Place(window.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(W, H));
        window.sprite = MonsterCard.Art("window", 44, 44, 44, 44);
        window.type = Image.Type.Sliced;
        var w = window.transform;

        EmberField.Create(w, new Rect(420f, 20f, 900f, 140f), 16);
        MonsterCard.Label(w, "QUÁI CỦA BẠN", 64, UiKit.Gold, TextAnchor.MiddleLeft, 50f, 22f, 430f, 72f);
        var listed = Arrange(run.Roster);
        MonsterCard.Label(w, listed.Count == run.Roster.Count ? $"Đang có {run.Roster.Count} quái" : $"Tìm thấy {listed.Count}/{run.Roster.Count} quái",
            32, UiKit.Gold, TextAnchor.MiddleLeft, 483f, 38f, 500f, 40f);
        CodexButton(w, "< ĐIỆN", "codex_tab_off", 1010f, 28f, 160f, 55f, () => Open(Panel.Summon));
        CodexButton(w, "ĐÓNG", "codex_btn_red", 1188f, 28f, 149f, 55f, Close);

        // Team: a column of hall team cards on the left
        MonsterCard.Label(w, "ĐỘI HÌNH", 32, UiKit.Gold, TextAnchor.MiddleLeft, 50f, 96f, 240f, 44f);
        var teamWell = UiKit.NewImage("TeamWell", w, new Color32(13, 21, 23, 220));
        UiKit.Place(teamWell.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(36f, -152f), new Vector2(260f, 586f));
        teamWell.raycastTarget = false;
        for (int i = 0; i < ArenaRun.TeamSize; i++)
        {
            var card = UiKit.NewImage("TeamCard", w, Color.white);
            UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(87f, -(160f + i * 192f)), new Vector2(158f, 182f));   // team_card at 0.88: sized, not scaled, so the text stays 16 px
            card.sprite = HallSprite("team_card");
            if (i >= run.Team.Count)
            {
                card.raycastTarget = false;
                MonsterCard.Label(card.transform, "(trống)", 16, UiKit.Muted, TextAnchor.MiddleCenter, 0f, 79f, 158f, 24f);
                continue;
            }
            var owned = run.Team[i];
            UiKit.MakeButton(card, card, UiKit.Tint(1.2f), () => ShowMonster(owned));
            var data = GameSession.Db.Find(owned.Id);
            if (data != null) MonsterInBox(card.transform, data, false, new Vector2(79f, 128f), 104f, 104f);
            var name = MonsterCard.Label(card.transform, GameSession.NameOf(owned.Id), 16, Color.white, TextAnchor.MiddleCenter, 4f, 131f, 150f, 22f);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            MonsterCard.Label(card.transform, "Lv" + owned.Level, 16, UiKit.Gold, TextAnchor.MiddleCenter, 4f, 151f, 150f, 22f);
        }

        // Every owned monster: search / sort, then the grid of arch cards
        SearchBar(w, 590f, 94f, 580f);
        var well = UiKit.NewImage("Well", w, new Color32(13, 21, 23, 220));
        UiKit.Place(well.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(306f, -152f), new Vector2(990f, 586f));
        well.raycastTarget = false;
        if (run.Dungeon != null)
            MonsterCard.Label(w, "Đội trong hầm ngục không đổi cho tới khi lượt hầm ngục kết thúc.", 16, UiKit.Muted, TextAnchor.MiddleCenter,
                306f, 740f, 990f, 22f);
        if (listed.Count == 0)
        {
            MonsterCard.Label(w, run.Roster.Count == 0 ? "Bạn chưa có quái nào - về điện và bấm TRIỆU HỒI."
                : $"Không có quái nào tên \"{monsterQuery}\".", 32, UiKit.Muted, TextAnchor.MiddleCenter, 306f, 420f, 990f, 40f);
            return;
        }

        var view = UiKit.NewImage("View", w, new Color(0f, 0f, 0f, 0f));
        UiKit.Place(view.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(321f, -160f), new Vector2(ViewW, ViewH));
        view.gameObject.AddComponent<RectMask2D>();
        var content = UiKit.NewRect("Content", view.transform);
        content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 1f);
        int rows = (listed.Count + Columns - 1) / Columns;
        content.sizeDelta = new Vector2(ViewW, Mathf.Max(ViewH, rows * StepY - (StepY - CardH * CardScale)));
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        UiKit.AllowSmoothScroll(view);
        scroll.content = content;
        scroll.viewport = view.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 60f;

        for (int i = 0; i < listed.Count; i++)
        {
            var owned = listed[i];
            bool inTeam = run.Team.Contains(owned);
            float x = (ViewW - (Columns - 1) * StepX - CardW * CardScale) / 2f + (i % Columns) * StepX, y = (i / Columns) * StepY;
            RosterCard(content, owned, inTeam, new Vector2(x, -y), () => ShowMonster(owned));
        }

        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(rosterScroll);
        scroll.onValueChanged.AddListener(v => rosterScroll = v.y);
        if (content.sizeDelta.y > ViewH)
            ChainScrollbar.Create(w, scroll, 1306f, 155f, 573f, StepY);
    }

    // An owned monster as a codex-style card (Summon roster, Arena): arch, name, level badge, TRONG ĐỘI mark.
    // Drawn at 2x (whole-number scale keeps the pixel art and the 16 px font sharp); top-left at pos.
    const float RosterCardW = 143f, RosterCardH = 190f, RosterCardScale = 2f;
    static void RosterCard(Transform content, OwnedMonster owned, bool inTeam, Vector2 pos, System.Action onClick, bool clickSound = true)
    {
        const float CardW = RosterCardW, CardH = RosterCardH;
        var data = GameSession.Db.Find(owned.Id);
        var card = UiKit.NewImage("Monster", content, Color.white);
        UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, pos, new Vector2(CardW, CardH));
        card.rectTransform.localScale = Vector3.one * RosterCardScale;
        card.sprite = MonsterCard.Art("codex_card");
        UiKit.MakeButton(card, card, UiKit.Tint(1.2f), onClick, clickSound: clickSound);
        if (data != null) CodexMonster(card.transform, data, owned.Dead);
        var name = MonsterCard.Label(card.transform, GameSession.NameOf(owned.Id), 16, Color.white, TextAnchor.MiddleCenter, 5f, 133f, CardW - 10f, 24f);
        name.horizontalOverflow = HorizontalWrapMode.Overflow;
        var badge = UiKit.NewImage("Badge", card.transform, Color.white);
        UiKit.Place(badge.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(31f, -158f), new Vector2(80f, 24f));
        badge.sprite = MonsterCard.Art(owned.Dead ? "codex_badge_red" : "codex_badge_teal", 6, 6, 6, 6);
        badge.type = Image.Type.Sliced;
        badge.raycastTarget = false;
        MonsterCard.Label(badge.transform, owned.Dead ? "ĐÃ GỤC" : "Lv" + owned.Level, 16,
            owned.Dead ? new Color32(235, 140, 140, 255) : new Color32(190, 255, 240, 255), TextAnchor.MiddleCenter, 0f, 0f, 80f, 24f);
        if (inTeam)
            MonsterCard.Label(card.transform, "TRONG ĐỘI", 16, UiKit.Gold, TextAnchor.MiddleCenter, 0f, 1f, CardW, 20f);
    }

    void ShowMonster(OwnedMonster m) => ShowMonster(m, panel == Panel.Codex || panel == Panel.CodexInfo ? Panel.Codex
        : panel == Panel.MonsterInfo ? infoBack : panel == Panel.Roster ? Panel.Roster : Panel.Summon);

    void ShowMonster(OwnedMonster m, Panel back)
    {
        infoBack = back;
        shown = m;
        note = null;
        Open(Panel.MonsterInfo);
    }

    // Detail card (MonsterCard, drawn like the mockup): the monster in its arch, level and EXP, the
    // team button, arrows to browse the roster, stats and skills.
    void BuildMonsterInfo()
    {
        var run = GameSession.Run;
        if (shown == null || !run.Roster.Contains(shown)) { Open(infoBack); return; }
        var data = GameSession.Db.Find(shown.Id);
        if (data == null) { Open(infoBack); return; }
        bool inTeam = run.Team.Contains(shown);

        var card = MonsterCard.Open(panelRoot, data.displayName.ToUpper(), infoBack == Panel.Codex ? "< SỔ QUÁI" : infoBack == Panel.Roster ? "< DANH SÁCH" : "< ĐIỆN",
            () => Open(infoBack), Close);
        card.ShowMonster(data, false);
        int need = Leveling.ExpToNext(shown.Level);
        card.Status(shown.Dead ? "ĐÃ NGÃ" : inTeam ? "TRONG ĐỘI" : "CHƯA VÀO ĐỘI", shown.Dead ? UiKit.Enemy : inTeam ? MonsterCard.Teal : MonsterCard.Grey,
            $"Cấp: Lv{shown.Level}", UiKit.Gold, $"EXP {shown.Exp}/{need} - còn {need - shown.Exp} EXP để lên Lv{shown.Level + 1}.");
        MonsterCard.Bar(card.Root, 56f, 640f, 326f, (float)shown.Exp / need, false);
        if (note != null)
            MonsterCard.Label(card.Root, note, 16, UiKit.Gold, TextAnchor.MiddleCenter, 40f, 672f, 360f, 24f);

        card.MainButton(inTeam ? "RỜI ĐỘI" : "VÀO ĐỘI", () =>
        {
            if (run.ToggleTeam(shown))
            {
                GameSession.Save();
                note = run.Team.Contains(shown) ? "Đã thêm vào đội." : "Đã rời đội.";
            }
            else note = shown.Dead ? "Quái đã ngã - triệu hồi trúng loài này để hồi sinh." : run.Team.Contains(shown) ? "Đội cần ít nhất 1 quái." : $"Đội đã đủ {ArenaRun.TeamSize} quái.";
            Refresh();
        });

        int index = run.RosterIndex(shown);
        card.Pager(index, run.Roster.Count,
            () => ShowMonster(run.Roster[(index - 1 + run.Roster.Count) % run.Roster.Count]),
            () => ShowMonster(run.Roster[(index + 1) % run.Roster.Count]));
        card.StatsAndSkills(data, shown.Level);
    }
}
