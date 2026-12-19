// Tools > Export Balancing Table: writes Docs/BalancingTable.md (project folder) from the real game
// data - balance.json, every SkillData and MonsterData asset, the relics - so the table in the report
// always matches what the game runs with.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BalanceTableExporter
{
    [MenuItem("Tools/Export Balancing Table")]
    public static void Export()
    {
        GameSession.LoadBalance();
        var c = Balance.Config;
        var md = new StringBuilder();
        md.AppendLine("# Bảng cân bằng (Balancing Table)");
        md.AppendLine();
        md.AppendLine("Sinh tự động bởi *Tools > Export Balancing Table* từ `StreamingAssets/balance.json`, các asset `Data/Skills`, `Data/Monsters` và `Relics.All`.");
        md.AppendLine();

        md.AppendLine("## 1. Đường cong độ khó Đấu trường xếp hạng");
        md.AppendLine();
        md.AppendLine("| Bậc | RP | Cấp quái địch | Chỉ số địch | AI địch |");
        md.AppendLine("|---|---|---|---|---|");
        for (int step = 0; step <= Ranks.Tiers.Length * Ranks.Divisions; step += Ranks.Divisions)
        {
            int points = step * Ranks.PointsPerDivision;
            md.AppendLine($"| {Ranks.Name(points)} | {points} | {Ranks.EnemyLevel(points)}–{Ranks.EnemyLevel(points) + Ranks.Divisions - 1} " +
                          $"| {Ranks.EnemyStatPercent(points)}% | {Ranks.EnemyAi(points)} |");
        }
        md.AppendLine();
        md.AppendLine($"Thắng: +{c.pointsPerSurvivor} RP mỗi quái còn sống · Thua: −{c.lossPoints} RP (không rơi khỏi bậc).");
        md.AppendLine();

        md.AppendLine("## 2. Hầm ngục");
        md.AppendLine();
        md.AppendLine("| Ô | Chỉ số địch | AI | EXP | Vàng |");
        md.AppendLine("|---|---|---|---|---|");
        md.AppendLine($"| Thường | {c.normalStats}% + {c.growthPerFloor}%/tầng | {c.battleAi} | 100% | {c.battleGold} + {c.goldPerFloor}/tầng |");
        md.AppendLine($"| Tinh anh | {c.eliteStats}% + {c.growthPerFloor}%/tầng | {c.eliteAi} | {c.eliteExpPercent}% | {c.eliteGold} + {c.goldPerFloor}/tầng |");
        md.AppendLine($"| Trùm | {c.bossStats}%, quái đầu +{c.bossLeadLevels} cấp | {c.bossAi} | {c.bossExpPercent}% | {c.bossGold} |");
        md.AppendLine();
        md.AppendLine($"Tỉ lệ ô (từ tầng 3): Thường {c.battleWeight} · Kho báu {c.treasureWeight} · Tinh anh {c.eliteWeight} · Nghỉ {c.restWeight}. " +
                      $"Nghỉ hồi {c.restHeal * 100:0}% máu.");
        md.AppendLine();

        md.AppendLine("## 3. Cấp độ & triệu hồi");
        md.AppendLine();
        md.AppendLine($"- Chỉ số +{c.growthPerLevel * 100:0}%/cấp; EXP lên cấp = {c.expBase} + {c.expPerLevel}·(cấp − 1); EXP thắng = {c.winExpBase} + {c.winExpPerLevel}·cấp địch.");
        md.AppendLine($"- {c.freeSummons} lần triệu hồi miễn phí, sau đó {c.summonCost} vàng/lần.");
        md.AppendLine();

        md.AppendLine("## 4. Kỹ năng");
        md.AppendLine();
        md.AppendLine("| Kỹ năng | Loại | Mục tiêu | Sức mạnh | Năng lượng | Phép | Ưu tiên | Chỉ số | Trạng thái |");
        md.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var s in Load<SkillData>().OrderBy(s => s.kind).ThenBy(s => s.displayName))
        {
            string stat = s.kind == SkillKind.Stat ? $"{s.stat} {s.stages:+0;-0}" : "";
            string status = s.status != StatusType.None ? $"{s.status} {s.turns} lượt" : "";
            md.AppendLine($"| {s.displayName} | {s.kind} | {s.target} | {s.power} | {s.cost} | {(s.magic ? "✓" : "")} | {s.priority:+0;-0;0} | {stat} | {status} |");
        }
        md.AppendLine();

        md.AppendLine("## 5. Cổ vật hầm ngục");
        md.AppendLine();
        md.AppendLine("| Cổ vật | Hiệu ứng |");
        md.AppendLine("|---|---|");
        foreach (var r in Relics.All) md.AppendLine($"| {r.Name} | {r.Description} |");
        md.AppendLine();

        var monsters = Load<MonsterData>().OrderBy(m => m.displayName).ToList();
        md.AppendLine($"## 6. Quái ({monsters.Count} loài, chỉ số cấp 1)");
        md.AppendLine();
        if (monsters.Count > 0)
        {
            md.AppendLine("| | HP | ATK | DEF | MAG | RES | SPD |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            md.AppendLine(Summary("Thấp nhất", monsters, Enumerable.Min));
            md.AppendLine(Summary("Trung bình", monsters, v => (int)System.Math.Round(v.Average())));
            md.AppendLine(Summary("Cao nhất", monsters, Enumerable.Max));
            md.AppendLine();
        }
        md.AppendLine("| Quái | Hệ | HP | ATK | DEF | MAG | RES | SPD | Kỹ năng |");
        md.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var m in monsters)
        {
            string skills = string.Join(", ", m.skills.Where(s => s != null).Select(s => s.displayName));
            md.AppendLine($"| {m.displayName} | {(m.element == Element.None ? "" : m.element.ToString())} | {m.hp} | {m.atk} | {m.def} | {m.mag} | {m.res} | {m.spd} | {skills} |");
        }

        string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "BalancingTable.md");
        File.WriteAllText(path, md.ToString(), new UTF8Encoding(false));
        Debug.Log($"[BalanceTableExporter] Wrote {path}");
        EditorUtility.RevealInFinder(path);
    }

    static List<T> Load<T>() where T : Object =>
        AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(a => a != null)
            .ToList();

    static string Summary(string label, List<MonsterData> ms, System.Func<IEnumerable<int>, int> f) =>
        $"| {label} | {f(ms.Select(m => m.hp))} | {f(ms.Select(m => m.atk))} | {f(ms.Select(m => m.def))} " +
        $"| {f(ms.Select(m => m.mag))} | {f(ms.Select(m => m.res))} | {f(ms.Select(m => m.spd))} |";
}
