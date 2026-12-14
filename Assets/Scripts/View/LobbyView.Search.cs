using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Lobby: the search box and sort button shared by every monster list (arena roster, codex,
// summoning hall roster). The query and the sort stay while moving between those lists.
public partial class LobbyView
{
    enum MonsterSort { LevelHigh, LevelLow, NameAZ, NameZA, Original }
    static readonly string[] SortNames = { "Cấp cao nhất", "Cấp thấp nhất", "Tên A - Z", "Tên Z - A", "Thứ tự gốc" };

    string monsterQuery = "";
    MonsterSort monsterSort = MonsterSort.LevelHigh;   // until the player picks another
    bool sortMenuOpen;

    // Search box (filters on Enter or when it loses focus) and a sort button that drops down the
    // list of orders; the list is only re-sorted when the player picks one. Both are the stone plates of
    // the codex tabs, 49 high like them; a plate gets the gold rim while its choice is in effect (a query
    // typed, the menu open). x, y: top-left in the parent's pixels; width: both together.
    void SearchBar(Transform parent, float x, float y, float width)
    {
        const float H = 49f, SortW = 250f, Gap = 12f, Row = 44f;
        float searchW = width - SortW - Gap;
        var box = Plate(parent, monsterQuery.Length > 0, x, y, searchW, H);
        var icon = UiKit.NewImage("Icon", box.transform, Color.white);
        icon.sprite = MonsterCard.Art("icon_search");
        icon.raycastTarget = false;
        UiKit.Place(icon.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(14f, -10f), new Vector2(29f, 29f));
        var text = MonsterCard.Label(box.transform, "", 24, Color.white, TextAnchor.MiddleLeft, 52f, 0f, searchW - 100f, H);
        text.supportRichText = false;
        var hint = MonsterCard.Label(box.transform, "Tìm theo tên...", 24, new Color32(150, 178, 176, 255), TextAnchor.MiddleLeft,
            52f, 0f, searchW - 100f, H);
        var input = box.gameObject.AddComponent<InputField>();
        input.targetGraphic = box;
        input.colors = UiKit.Tint(1.1f);
        input.textComponent = text;
        input.placeholder = hint;
        input.lineType = InputField.LineType.SingleLine;
        input.characterLimit = 30;
        input.caretWidth = 2;
        input.customCaretColor = true;
        input.caretColor = UiKit.Gold;
        input.selectionColor = new Color32(255, 214, 64, 90);
        input.text = monsterQuery;
        input.onEndEdit.AddListener(v => SetQuery(v.Trim()));
        if (monsterQuery.Length > 0)
        {
            // clears the query: a hit area as tall as the plate, so it is easy to click
            var clear = UiKit.HitArea(box.transform, searchW - 48f, 0f, 48f, H, () => SetQuery(""));
            MonsterCard.Label(clear.transform, "X", 24, UiKit.Gold, TextAnchor.MiddleCenter, 0f, 0f, 48f, H).raycastTarget = false;
        }

        float sx = x + width - SortW;
        var sort = Plate(parent, sortMenuOpen, sx, y, SortW, H);
        UiKit.MakeButton(sort, sort, Warm(), () => { sortMenuOpen = !sortMenuOpen; Refresh(); });
        var label = MonsterCard.Label(sort.transform, SortNames[(int)monsterSort], 24, Color.white, TextAnchor.MiddleLeft, 18f, 0f, SortW - 56f, H);
        UiKit.FitSharp(label, 24);
        var arrow = UiKit.NewImage("Arrow", sort.transform, Color.white);
        arrow.sprite = MonsterCard.Art(sortMenuOpen ? "codex_arrow_up" : "codex_arrow_down");
        arrow.raycastTarget = false;
        UiKit.Place(arrow.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(SortW - 44f, -14f), new Vector2(26f, 22f));
        if (!sortMenuOpen) return;

        // The open list: its own canvas so it draws over the cards built after it; a click anywhere
        // else closes it without changing the order. The chosen order is gold with a gem beside it.
        var menu = UiKit.NewRect("SortMenu", parent);
        UiKit.Stretch(menu, 0f);
        var canvas = menu.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        menu.gameObject.AddComponent<GraphicRaycaster>();
        var blocker = UiKit.NewImage("Outside", menu, new Color(0f, 0f, 0f, 0f));
        UiKit.Place(blocker.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(8000f, 8000f));
        UiKit.MakeButton(blocker, blocker, UiKit.Tint(), () => { sortMenuOpen = false; Refresh(); }, clickSound: false);
        const float Pad = 14f;
        var panel = UiKit.NewImage("Panel", menu, Color.white);
        panel.sprite = MonsterCard.Art("panel", 40, 40, 40, 40);
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 1.6f;   // slimmer corners: the list is small
        UiKit.Place(panel.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(sx, -(y + H + 6f)), new Vector2(SortW, SortNames.Length * Row + Pad * 2f));
        for (int i = 0; i < SortNames.Length; i++)
        {
            var pick = (MonsterSort)i;
            bool chosen = pick == monsterSort;
            var row = UiKit.NewImage("Option", panel.transform, Color.white);
            UiKit.Place(row.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(10f, -(Pad + i * Row)), new Vector2(SortW - 20f, Row));
            UiKit.MakeButton(row, row, UiKit.Colors(new Color(1f, 1f, 1f, chosen ? 0.06f : 0f), new Color32(64, 224, 230, 40), new Color32(64, 224, 230, 70)), () =>
            {
                sortMenuOpen = false;
                monsterSort = pick;
                arenaScroll = codexScroll = rosterScroll = 1f;
                Refresh();
            });
            if (chosen)
            {
                var gem = UiKit.NewImage("Gem", row.transform, Color.white);
                gem.sprite = MonsterCard.Art("codex_gem");
                gem.preserveAspect = true;
                gem.raycastTarget = false;
                UiKit.Place(gem.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(8f, -9f), new Vector2(16f, 26f));
            }
            MonsterCard.Label(row.transform, SortNames[i], 24, chosen ? UiKit.Gold : new Color32(214, 226, 226, 255), TextAnchor.MiddleLeft,
                34f, 0f, SortW - 54f, Row).raycastTarget = false;
            if (i > 0)
            {
                var line = UiKit.NewImage("Line", row.transform, new Color32(120, 150, 150, 50));
                line.raycastTarget = false;
                UiKit.Place(line.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(8f, 0f), new Vector2(SortW - 36f, 1f));
            }
        }
    }

    // A codex tab plate as a box: gold rim when `on`.
    static Image Plate(Transform parent, bool on, float x, float y, float w, float h)
    {
        var image = UiKit.NewImage("Plate", parent, Color.white);
        image.sprite = MonsterCard.Art(on ? "codex_tab_on" : "codex_tab_off", 16, 12, 16, 12);
        image.type = Image.Type.Sliced;
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        return image;
    }

    void SetQuery(string v)
    {
        if (v == monsterQuery) return;
        monsterQuery = v;
        arenaScroll = codexScroll = rosterScroll = 1f;   // back to the top of the new list
        Refresh();
    }

    // Fills the parent minus 'left' on the left and 'right' on the right (full height).
    static void Inset(RectTransform rt, float left, float right)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, 0f);
        rt.offsetMax = new Vector2(-right, 0f);
    }

    // Does the species' name contain the query? Accents and case are ignored ("tim" finds "Tìm").
    bool MatchesQuery(string id) =>
        monsterQuery.Length == 0 || Plain(GameSession.NameOf(id)).Contains(Plain(monsterQuery));

    static string Plain(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    // Orders a list by the chosen sort; ties by name. Original keeps the list's own order.
    IEnumerable<T> Sorted<T>(IEnumerable<T> items, Func<T, string> id, Func<T, int> level)
    {
        var byName = StringComparer.CurrentCultureIgnoreCase;
        switch (monsterSort)
        {
            case MonsterSort.LevelHigh: return items.OrderByDescending(level).ThenBy(x => GameSession.NameOf(id(x)), byName);
            case MonsterSort.LevelLow: return items.OrderBy(level).ThenBy(x => GameSession.NameOf(id(x)), byName);
            case MonsterSort.NameAZ: return items.OrderBy(x => GameSession.NameOf(id(x)), byName);
            case MonsterSort.NameZA: return items.OrderByDescending(x => GameSession.NameOf(id(x)), byName);
            default: return items;
        }
    }

    // The player's monsters that match the query, in the chosen order.
    List<OwnedMonster> Arrange(IEnumerable<OwnedMonster> monsters)
    {
        return Sorted(monsters.Where(m => MatchesQuery(m.Id)), m => m.Id, m => m.Level).ToList();
    }
}
