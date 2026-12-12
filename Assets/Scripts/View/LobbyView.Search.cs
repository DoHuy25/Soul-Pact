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
    static readonly string[] SortNames = { "CẤP CAO NHẤT", "CẤP THẤP NHẤT", "TÊN A-Z", "TÊN Z-A", "THỨ TỰ GỐC" };

    string monsterQuery = "";
    MonsterSort monsterSort = MonsterSort.LevelHigh;   // until the player picks another
    bool sortMenuOpen;

    // Search box (filters on Enter or when it loses focus) and a sort button that drops down the
    // list of orders; the list is only re-sorted when the player picks one.
    // x, y: top-left in the parent's pixels; width: both together.
    void SearchBar(Transform parent, float x, float y, float width)
    {
        // Stone plates from the mockup (Resources/Castle/search_box 864x253, sort_box 494x248): the ends
        // with the corners and chains keep their shape, the plain middle stretches to the width.
        const float H = 60f, SortW = 260f, Gap = 10f;
        var box = UiKit.NewImage("Search", parent, Color.white);
        box.sprite = HallSprite("search_box", 300, 0, 300, 0);
        box.type = Image.Type.Sliced;
        box.pixelsPerUnitMultiplier = 253f / H;
        UiKit.Place(box.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(width - SortW - Gap, H));
        // the text sits in the dark field, right of the painted magnifier
        var text = UiKit.NewText("Text", box.rectTransform, 16, TextAnchor.MiddleLeft, Color.white);
        Inset(text.rectTransform, 42f, 18f);
        text.supportRichText = false;
        var hint = UiKit.NewText("Hint", box.rectTransform, 16, TextAnchor.MiddleLeft, new Color32(170, 178, 186, 255));
        Inset(hint.rectTransform, 42f, 18f);
        hint.text = "Tìm theo tên... (Enter)";
        var input = box.gameObject.AddComponent<InputField>();
        input.targetGraphic = box;
        input.textComponent = text;
        input.placeholder = hint;
        input.lineType = InputField.LineType.SingleLine;
        input.characterLimit = 30;
        input.text = monsterQuery;
        input.onEndEdit.AddListener(v =>
        {
            v = v.Trim();
            if (v == monsterQuery) return;
            monsterQuery = v;
            arenaScroll = codexScroll = rosterScroll = 1f;   // back to the top of the new list
            Refresh();
        });

        float sx = x + width - SortW;
        var sort = UiKit.NewImage("Sort", parent, Color.white);
        sort.sprite = HallSprite("sort_box", 140, 0, 210, 0);
        sort.type = Image.Type.Sliced;
        sort.pixelsPerUnitMultiplier = 248f / H;
        UiKit.Place(sort.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(sx, -y), new Vector2(SortW, H));
        UiKit.MakeButton(sort, sort, UiKit.Tint(), () => { sortMenuOpen = !sortMenuOpen; Refresh(); });
        var label = UiKit.NewText("Label", sort.rectTransform, 16, TextAnchor.MiddleCenter, new Color32(255, 196, 110, 255));
        Inset(label.rectTransform, 20f, 22f);
        label.text = "XẾP: " + SortNames[(int)monsterSort];
        if (!sortMenuOpen) return;

        // The open list: its own canvas so it draws over the cards built after it; a click anywhere
        // else closes it without changing the order.
        var menu = UiKit.NewRect("SortMenu", parent);
        UiKit.Stretch(menu, 0f);
        var canvas = menu.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        menu.gameObject.AddComponent<GraphicRaycaster>();
        var blocker = UiKit.NewImage("Outside", menu, new Color(0f, 0f, 0f, 0f));
        UiKit.Place(blocker.rectTransform, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(8000f, 8000f));
        UiKit.MakeButton(blocker, blocker, UiKit.Tint(), () => { sortMenuOpen = false; Refresh(); }, clickSound: false);
        for (int i = 0; i < SortNames.Length; i++)
        {
            var pick = (MonsterSort)i;
            var option = TextButton(menu, (pick == monsterSort ? "> " : "") + SortNames[i], 16, () =>
            {
                sortMenuOpen = false;
                monsterSort = pick;
                arenaScroll = codexScroll = rosterScroll = 1f;
                Refresh();
            });
            UiKit.Place(option.Root, UiKit.TopLeft, UiKit.TopLeft, new Vector2(sx, -(y + H + 4f + i * 46f)), new Vector2(SortW, 44f));
        }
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
