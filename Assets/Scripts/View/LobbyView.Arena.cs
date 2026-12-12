using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lobby: the ranked arena window, the search / reveal of the opponent, and the result after a match.
public partial class LobbyView
{
    // Colour of each tier: Đồng, Bạc, Vàng, Bạch Kim, Kim Cương, Cao Thủ, Huyền Thoại.
    static readonly Color[] TierColors =
    {
        new Color32(214, 140, 76, 255), new Color32(200, 206, 216, 255), new Color32(255, 214, 90, 255),
        new Color32(110, 226, 210, 255), new Color32(120, 176, 255, 255), new Color32(206, 120, 255, 255),
        new Color32(255, 96, 96, 255),
    };

    static Color RankColor(int points) => TierColors[Ranks.Tier(points)];

    // Ranked arena, drawn like the mockup (Resources/Castle/arena_bg, 1200 x 1040, cut by
    // Tools/arena/build.py): current rank and RP, the team (click a slot to take that monster out),
    // the player's monsters in a grid that scrolls up and down (click to put in / take out), and
    // the fight button in the middle at the bottom.
    // Positions are mockup pixels from the window's top-left corner.
    void BuildArena()
    {
        const float CardW = 142f, CardH = 198f;      // roster card sprite incl. glow (drawn at CardScale)
        const float CardScale = 1.98f, StepX = 131f * CardScale, StepY = 204f * CardScale;   // 4 cards fill the width, one row the height
        const int Columns = 4;                       // at most 4 monsters in a row
        const float ViewX = 62f, ViewY = 594f, ViewW = 1064f, ViewH = 396f;   // the whole painted well
        var run = GameSession.Run;
        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.65f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var w = UiKit.NewImage("Arena", dim.transform, Color.white);
        w.sprite = HallSprite("arena_bg");
        UiKit.Place(w.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(1200f, 1040f));
        var root = w.rectTransform;

        UiKit.HitArea(root, 985f, 42f, 165f, 58f, Close);                               // ĐÓNG

        // Rank
        var rankColor = RankColor(run.RankPoints);
        MonsterCard.Label(root, Ranks.Name(run.RankPoints).ToUpper(), 64, rankColor, TextAnchor.MiddleLeft, 86f, 162f, 470f, 72f);
        MonsterCard.Label(root, $"Thắng {run.Wins}  -  Thua {run.Losses}", 16, new Color32(200, 206, 210, 255), TextAnchor.MiddleLeft,
            90f, 228f, 450f, 24f);
        bool top = Ranks.IsTop(run.RankPoints);
        int progress = Ranks.Progress(run.RankPoints);
        MonsterCard.Bar(root, 568f, 187f, 378f, top ? 1f : progress / (float)Ranks.PointsPerDivision, false);
        MonsterCard.Label(root, top ? $"+{progress} RP" : $"{progress}/{Ranks.PointsPerDivision} RP", 32, MonsterCard.NextGreen,
            TextAnchor.MiddleLeft, 974f, 168f, 170f, 40f);

        // Team slots (frames are in the background picture)
        float[] slotX = { 60f, 428f, 797f };
        for (int i = 0; i < ArenaRun.TeamSize; i++)
        {
            float sx = slotX[i];
            if (i >= run.Team.Count)
            {
                MonsterCard.Label(root, "(trống)", 32, UiKit.Muted, TextAnchor.MiddleCenter, sx, 395f, 352f, 40f);
                continue;
            }
            var owned = run.Team[i];
            UiKit.HitArea(root, sx, 337f, 352f, 158f, () => ArenaToggle(owned));
            var data = GameSession.Db.Find(owned.Id);
            if (data != null) MonsterInBox(root, data, false, new Vector2(sx + 70f, 476f), 120f, 112f);
            var name = MonsterCard.Label(root, GameSession.NameOf(owned.Id), 32, new Color32(214, 226, 226, 255), TextAnchor.MiddleLeft,
                sx + 134f, 376f, 214f, 40f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 16;
            name.resizeTextMaxSize = 32;
            MonsterCard.Label(root, "Lv" + owned.Level, 32, UiKit.Gold, TextAnchor.MiddleLeft, sx + 134f, 420f, 200f, 40f);
        }

        // "QUÁI CỦA BẠN" is in the picture; the count goes after it
        var listed = Arrange(run.Roster);
        MonsterCard.Label(root, listed.Count == run.Roster.Count ? $"({run.Roster.Count})" : $"({listed.Count}/{run.Roster.Count})",
            32, UiKit.Gold, TextAnchor.MiddleLeft, 262f, 528f, 160f, 44f);
        SearchBar(root, 430f, 522f, 500f);

        if (listed.Count == 0)
        {
            MonsterCard.Label(root, run.Roster.Count == 0 ? "Bạn chưa có quái nào - hãy triệu hồi ở Điện triệu hồi."
                : $"Không có quái nào tên \"{monsterQuery}\".", 16, UiKit.Gold, TextAnchor.MiddleCenter, ViewX, ViewY + 110f, ViewW, 24f);
        }
        else
        {
            var view = UiKit.NewImage("Roster", root, new Color(0f, 0f, 0f, 0f));
            UiKit.Place(view.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(ViewX, -ViewY), new Vector2(ViewW, ViewH));
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.NewRect("Content", view.transform);
            content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = Vector2.zero;
            int rows = (listed.Count + Columns - 1) / Columns;
            float contentH = (rows - 1) * StepY + CardH * CardScale;
            content.sizeDelta = new Vector2(ViewW, Mathf.Max(ViewH, contentH));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            UiKit.AllowSmoothScroll(view);
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;
            if (contentH > ViewH)
            {
                var track = UiKit.NewImage("ScrollBar", root, UiKit.HpBack);
                UiKit.Place(track.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(ViewX + ViewW + 4f, -(ViewY + 4f)),
                    new Vector2(6f, ViewH - 8f));
                var area = UiKit.NewRect("Area", track.transform);
                UiKit.Stretch(area, 0f);
                var handle = UiKit.NewImage("Handle", area, UiKit.Gold);
                UiKit.Stretch(handle.rectTransform, 0f);
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle.rectTransform;
                bar.targetGraphic = handle;
                scroll.verticalScrollbar = bar;
            }
            float left = (ViewW - ((Columns - 1) * StepX + CardW * CardScale)) / 2f;
            for (int i = 0; i < listed.Count; i++)
            {
                var owned = listed[i];
                var card = UiKit.NewImage("Card", content, Color.white);
                card.sprite = HallSprite("arena_card");
                UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft,
                    new Vector2(left + (i % Columns) * StepX, -(i / Columns) * StepY), new Vector2(CardW, CardH));
                card.rectTransform.localScale = Vector3.one * CardScale;   // pivot top-left: grows right and down
                UiKit.MakeButton(card, card, UiKit.Tint(), () => ArenaToggle(owned), clickSound: false);
                var data = GameSession.Db.Find(owned.Id);
                if (data != null) MonsterInBox(card.transform, data, owned.Dead, new Vector2(74f, 122f), 70f, 66f);
                if (owned.Dead) card.color = new Color(0.55f, 0.55f, 0.55f);
                var name = MonsterCard.Label(card.transform, GameSession.NameOf(owned.Id), 13, new Color32(214, 226, 226, 255),
                    TextAnchor.MiddleCenter, 18f, 125f, 106f, 20f);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 8;
                name.resizeTextMaxSize = 13;
                MonsterCard.Label(card.transform, "Lv" + owned.Level, 13, UiKit.Gold, TextAnchor.MiddleCenter, 18f, 149f, 106f, 20f);
            }
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(arenaScroll);
            scroll.onValueChanged.AddListener(v => arenaScroll = v.y);
        }

        if (arenaNote != null)
            MonsterCard.Label(root, arenaNote, 16, new Color32(255, 160, 120, 255), TextAnchor.MiddleRight, 560f, 497f, 584f, 24f);
        else if (run.Dungeon != null)
            MonsterCard.Label(root, "Đội trong hầm ngục giữ nguyên tới khi lượt hầm ngục kết thúc.", 16, UiKit.Muted, TextAnchor.MiddleRight,
                560f, 497f, 584f, 24f);   // under the team row, clear of the search bar

        // VÀO ĐẤU! at the end of the "QUÁI CỦA BẠN" row (the list below takes the whole well)
        var fight = UiKit.NewImage("Fight", root, Color.white);
        fight.sprite = HallSprite("arena_fight");
        UiKit.Place(fight.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(940f, -516f), new Vector2(204f, 60f));
        var go = UiKit.MakeButton(fight, fight, UiKit.Tint(), () =>
        {
            arenaNote = null;
            searchUntil = Time.time + 1.4f;
            Open(Panel.ArenaSearch);
        });
        go.interactable = run.Team.Count > 0;
    }

    float arenaScroll = 1f;
    string arenaNote;

    void ArenaToggle(OwnedMonster m)
    {
        var run = GameSession.Run;
        if (run.ToggleTeam(m))
        {
            GameSession.Save();
            arenaNote = null;
        }
        else arenaNote = m.Dead ? "Quái đã ngã - triệu hồi trúng loài này để hồi sinh." : run.Team.Contains(m) ? "Đội cần ít nhất 1 quái." : $"Đội đã đủ {ArenaRun.TeamSize} quái - bấm một quái trong đội để cho ra trước.";
        Open(Panel.Arena);
    }

    // A short "searching" pause before the opponent is listed.
    // Arena windows after VÀO ĐẤU (art from Tools/arena/build_panels.py; positions are picture
    // pixels from the window's top-left corner).
    RectTransform ArenaWindow(string art, Vector2 size)
    {
        var dim = UiKit.NewImage("Dim", panelRoot, new Color(0f, 0f, 0f, 0.65f));
        UiKit.Stretch(dim.rectTransform, 0f);
        var w = UiKit.NewImage("ArenaWindow", dim.transform, Color.white);
        w.sprite = HallSprite(art);
        UiKit.Place(w.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, size);
        return w.rectTransform;
    }

    // Orange-gold title letters with a dark rim, like the painted "ĐẤU TRƯỜNG".
    static Text Glow(Text text, Color rim)
    {
        var o = text.gameObject.AddComponent<Outline>();
        o.effectColor = rim;
        o.effectDistance = new Vector2(3f, -3f);
        var s = text.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(rim.r, rim.g, rim.b, 0.5f);
        s.effectDistance = new Vector2(0f, -6f);
        return text;
    }

    // A picture button (Resources/Castle) with a text on it.
    void ArtButton(Transform parent, string art, float x, float y, float w, float h, string text, int size, Color rim, System.Action onClick)
    {
        var image = UiKit.NewImage(text, parent, Color.white);
        image.sprite = HallSprite(art);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        UiKit.MakeButton(image, image, UiKit.Tint(), onClick);
        if (text.Length > 0) Glow(MonsterCard.Label(image.transform, text, size, new Color32(255, 244, 226, 255), TextAnchor.MiddleCenter, 0f, 0f, w, h - 6f), rim);
    }

    void BuildArenaSearch()
    {
        var run = GameSession.Run;
        var w = ArenaWindow("arena_win_search", new Vector2(760f, 840f));
        var spin = UiKit.NewImage("Spin", w, Color.white);
        spin.sprite = HallSprite("arena_spin");
        spin.raycastTarget = false;
        UiKit.Place(spin.rectTransform, UiKit.TopLeft, UiKit.Center, new Vector2(380f, -380f), new Vector2(160f, 160f));
        searchSpin = spin.rectTransform;
        searchText = Glow(MonsterCard.Label(w, "ĐANG TÌM ĐỐI THỦ.", 48, UiKit.Gold, TextAnchor.MiddleCenter, 30f, 486f, 700f, 70f),
            new Color32(110, 40, 8, 255));
        MonsterCard.Label(w, Ranks.Name(run.RankPoints), 32, RankColor(run.RankPoints), TextAnchor.MiddleCenter, 30f, 568f, 700f, 40f);
        GameSession.CurrentMatch();   // drawn (and saved) now, so leaving and coming back can't reroll it
    }

    // The opponent of the match, revealed: name, rank, their monsters in red cards, then the fight.
    void BuildArenaReveal()
    {
        var run = GameSession.Run;
        var next = GameSession.CurrentMatch();
        if (next == null) { Open(Panel.Arena); return; }
        GameAudio.Play("summon");
        var w = ArenaWindow("arena_win_reveal", new Vector2(960f, 1040f));
        Glow(MonsterCard.Label(w, "ĐỐI THỦ ĐÃ XUẤT HIỆN!", 48, UiKit.Gold, TextAnchor.MiddleLeft, 62f, 38f, 860f, 70f),
            new Color32(110, 40, 8, 255));
        Glow(MonsterCard.Label(w, next.Name, 64, UiKit.Gold, TextAnchor.MiddleCenter, 30f, 140f, 900f, 80f), new Color32(60, 30, 6, 255));
        MonsterCard.Label(w, Ranks.Name(run.RankPoints), 32, RankColor(run.RankPoints), TextAnchor.MiddleCenter, 30f, 224f, 900f, 40f);

        const float CardW = 302f, CardH = 422f, Step = 290f;
        int n = next.Team.Count;
        for (int i = 0; i < n; i++)
        {
            var member = next.Team[i];
            var card = UiKit.NewImage("Enemy", w, Color.white);
            card.sprite = HallSprite("arena_enemy");
            card.raycastTarget = false;
            float x = 480f - (n - 1) * Step / 2f + i * Step - CardW / 2f;
            UiKit.Place(card.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -282f), new Vector2(CardW, CardH));
            var data = GameSession.Db.Find(member.Id);
            var monster = data != null ? MonsterInBox(card.transform, data, false, new Vector2(158f, 262f), 148f, 140f) : null;
            if (monster != null) monster.rectTransform.localScale = new Vector3(-1f, 1f, 1f);   // facing the player
            var name = MonsterCard.Label(card.transform, GameSession.NameOf(member.Id), 32, new Color32(230, 236, 236, 255),
                TextAnchor.MiddleCenter, 40f, 284f, 222f, 44f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 16;
            name.resizeTextMaxSize = 32;
            MonsterCard.Label(card.transform, "Lv" + member.Level, 32, UiKit.Gold, TextAnchor.MiddleCenter, 40f, 336f, 222f, 44f);
        }
        MonsterCard.Label(w, "Đối thủ được giữ lại cho tới khi bạn đấu xong.", 16, UiKit.Muted, TextAnchor.MiddleCenter, 30f, 726f, 900f, 24f);

        ArtButton(w, "arena_later", 76f, 824f, 272f, 113f, "ĐỂ SAU", 32, new Color32(20, 26, 30, 255), () => Open(Panel.Arena));
        ArtButton(w, "arena_start", 430f, 813f, 460f, 135f, "BẮT ĐẦU!", 64, new Color32(90, 14, 10, 255), GameSession.GoToArena);
    }

    // After an arena battle: the stone result window (Resources/Castle/win_frame, cut from the mockup;
    // positions in its pixels) with RP and EXP; after a win with recruits, TIẾP TỤC opens the pick.
    bool outcomeRecruits;

    void BuildOutcome(BattleOutcome o)
    {
        if (o == null) { outcomeRecruits = false; Close(); return; }
        if (outcomeRecruits) { BuildRecruitPick(o); return; }
        bool promoted = Ranks.Step(o.PointsAfter) > Ranks.Step(o.PointsBefore);
        bool demoted = Ranks.Step(o.PointsAfter) < Ranks.Step(o.PointsBefore);
        // a win (or a promotion) gets the dragon frame, a loss the chained one; positions in their pixels
        bool bright = o.Won || promoted;
        var w = bright ? ArenaWindow("win_frame", new Vector2(1054f, 688f)) : ArenaWindow("lose_frame", new Vector2(1008f, 632f));
        float titleY = bright ? 146f : 86f, infoY = bright ? 262f : 212f, rowY = bright ? 358f : 304f;
        float iconX = bright ? 236f : 260f, nameX = bright ? 272f : 298f, levelX = bright ? 680f : 708f;

        string title = promoted ? "THĂNG HẠNG!" : o.Won ? "CHIẾN THẮNG!" : "THẤT BẠI";
        Glow(MonsterCard.Label(w, title, 80, bright ? UiKit.Gold : UiKit.Enemy, TextAnchor.MiddleCenter, 0f, titleY, w.sizeDelta.x, 104f),
            new Color32(110, 40, 8, 255));

        int delta = o.PointsAfter - o.PointsBefore;
        string rp = delta >= 0 ? $"+{delta} RP" : $"<color=#E86A60>{delta} RP</color>";
        string text = promoted ? $"{rp}  ·  lên {Ranks.Name(o.PointsAfter)}!"
                    : demoted ? $"{rp}  ·  xuống {Ranks.Name(o.PointsAfter)}. Quái vẫn giữ cấp (nhận một nửa EXP)."
                    : delta == 0 && !o.Won ? $"Không mất RP  ·  {Ranks.Name(o.PointsAfter)}. Nhận một nửa EXP."
                    : o.Won ? $"{rp}  ·  {Ranks.Name(o.PointsAfter)} ({Ranks.Progress(o.PointsAfter)}/{Ranks.PointsPerDivision} RP)"
                    : $"{rp}  ·  {Ranks.Name(o.PointsAfter)}. Quái vẫn giữ cấp (nhận một nửa EXP).";
        Color infoColor = promoted ? RankColor(o.PointsAfter) : o.Won ? (Color)new Color32(240, 206, 140, 255) : new Color32(200, 198, 204, 255);
        var info = MonsterCard.Label(w, text, 32, infoColor, TextAnchor.MiddleCenter, 60f, infoY, w.sizeDelta.x - 120f, 40f);
        info.resizeTextForBestFit = true;
        info.resizeTextMinSize = 16;
        info.resizeTextMaxSize = 32;

        for (int i = 0; i < o.Exp.Count && i < 3; i++)
        {
            var gain = o.Exp[i];
            float y = rowY + i * 56f;
            var data = GameSession.Db.Find(gain.Monster.Id);
            if (data != null) MonsterInBox(w, data, false, new Vector2(iconX, y + 22f), 46f, 44f);
            var name = MonsterCard.Label(w, $"{GameSession.NameOf(gain.Monster.Id)}:  +{gain.Amount} EXP", 32, Color.white,
                TextAnchor.MiddleLeft, nameX, y - 22f, levelX - nameX - 16f, 44f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 16;
            name.resizeTextMaxSize = 32;
            bool up = gain.LevelsGained > 0;
            MonsterCard.Label(w, up ? $"LÊN CẤP {gain.Monster.Level}!" : $"(Lv{gain.Monster.Level})", 32, up ? UiKit.Gold : Color.white,
                TextAnchor.MiddleLeft, levelX, y - 22f, 260f, 44f);
        }

        bool pick = o.Won && o.Recruits.Count > 0;
        if (bright) ArtButton(w, "win_continue", 364f, 530f, 324f, 104f, "", 32, Color.black, () =>
        {
            if (!pick) { Close(); return; }
            outcomeRecruits = true;
            Refresh();
        });
        else ArtButton(w, "lose_btn", 348f, 476f, 324f, 100f, "", 32, Color.black, Close);   // "KẾT THÚC" is painted
    }

    // The second step after a win: one of the opponent's monsters to recruit (or skip).
    void BuildRecruitPick(BattleOutcome o)
    {
        var w = Window("THU PHỤC", new Vector2(1160f, 520f), false);
        float y = -100f;
        {
            Label(w, "Chọn 1 quái của đối thủ để thu phục:", 32, UiKit.Accent, TextAnchor.MiddleCenter, UiKit.TopCenter, new Vector2(0f, y), new Vector2(1100f, 40f));
            y -= 56f;
            float total = o.Recruits.Count * 220f - 20f;
            for (int i = 0; i < o.Recruits.Count; i++)
            {
                var recruit = o.Recruits[i];
                var pick = UiKit.NewButton("Recruit", w, () =>
                {
                    GameSession.Run.AddToRoster(recruit);
                    GameSession.Save();
                    Close();
                });
                UiKit.Place(pick.Root, UiKit.TopCenter, UiKit.TopCenter, new Vector2(-total / 2f + 100f + i * 220f, y), new Vector2(200f, 236f));
                AddPortrait(pick.Root, GameSession.Db.Find(recruit.Id), UiKit.TopCenter, new Vector2(0f, -12f), 140f, false);
                Label(pick.Root, GameSession.NameOf(recruit.Id), 16, Color.white, TextAnchor.MiddleCenter, UiKit.TopCenter, new Vector2(0f, -160f), new Vector2(192f, 20f));
                Label(pick.Root, "Lv" + recruit.Level, 32, UiKit.Gold, TextAnchor.MiddleCenter, UiKit.TopCenter, new Vector2(0f, -186f), new Vector2(192f, 36f));
            }
            BottomButton(w, "Bỏ qua", Close);
        }
    }
}
