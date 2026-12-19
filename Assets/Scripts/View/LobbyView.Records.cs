using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lobby: the honor tower - the player's record, and the high scores of the save files.
public partial class LobbyView
{
    void BuildRecords()
    {
        var run = GameSession.Run;
        // stone window like the arena (Tools/arena/build_panels.py), positions in picture pixels
        var w = ArenaWindow("honor_win", new Vector2(1000f, 760f));
        Glow(MonsterCard.Label(w, "THÁP VINH DANH", 48, UiKit.Gold, TextAnchor.MiddleLeft, 62f, 34f, 680f, 70f), new Color32(110, 40, 8, 255));
        ArtButton(w, "honor_close", 775f, 40f, 165f, 58f, "", 16, Color.black, Close);
        var best = run.Roster.OrderByDescending(m => m.Level).FirstOrDefault();
        var rows = new List<(string, string)>
        {
            ("Hạng hiện tại", Ranks.Name(run.RankPoints)),
            ("Trận xếp hạng", $"{run.Wins} thắng · {run.Losses} thua"),
            ("Quái mạnh nhất", best != null ? $"{GameSession.NameOf(best.Id)} Lv{best.Level} · {run.Roster.Count} loài" : "-"),
        };
        // high scores: every save file, best rank points first
        var scores = Enumerable.Range(1, GameSession.Slots).Select(n => (slot: n, run: GameSession.Peek(n, out _))).Where(s => s.run != null)
            .OrderByDescending(s => s.run.BestRankPoints).ThenByDescending(s => s.run.DungeonClears).ToList();
        for (int i = 0; i < scores.Count; i++)
        {
            var (slot, r) = scores[i];
            rows.Add(($"Điểm cao #{i + 1} · File {slot}", $"{r.BestRankPoints} RP · {Ranks.Name(r.BestRankPoints)} · phá đảo {r.DungeonClears}"));
        }
        for (int i = 0; i < rows.Count; i++)
        {
            var row = UiKit.NewImage("Row", w, Color.white);
            row.sprite = HallSprite("honor_row");
            row.raycastTarget = false;
            UiKit.Place(row.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(60f, -130f - i * 96f), new Vector2(880f, 80f));
            MonsterCard.Label(row.transform, rows[i].Item1, 32, new Color32(200, 210, 214, 255), TextAnchor.MiddleLeft, 40f, 18f, 440f, 44f);
            var value = MonsterCard.Label(row.transform, rows[i].Item2, 32, UiKit.Gold, TextAnchor.MiddleRight, 400f, 18f, 440f, 44f);
            UiKit.FitSharp(value, 32);
        }
    }
}
