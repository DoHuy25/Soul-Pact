// Ranked arena: rank points (RP) climb through tiers of three divisions each. Every match is
// against a random summoner whose monsters get stronger the higher the rank: higher level and
// a stat bonus. A win gives 10 RP per monster still alive, a loss takes 20, but never below the
// start of the tier.
using System;
using System.Collections.Generic;
using System.Linq;

// The opponent of the next ranked match (kept in the save, so reloading can't reroll it).
// Read-only from outside: made by Ranks.Opponent or read back from a save.
public class ArenaMatch
{
    readonly List<Recruit> team = new List<Recruit>();

    public ArenaMatch() { Team = team.AsReadOnly(); }

    public string Name { get; internal set; } = "";
    public int StatPercent { get; internal set; } = 100;   // HP/ATK/DEF/MAG/RES of the enemy, in percent
    public string Ai { get; internal set; } = "random";    // enemy AI id (see BattleAIs), gets smarter with rank
    public IReadOnlyList<Recruit> Team { get; }

    internal void AddMember(Recruit r) => team.Add(r ?? throw new ArgumentNullException(nameof(r)));
}

public static class Ranks
{
    public static readonly string[] Tiers = { "Đồng", "Bạc", "Vàng", "Bạch Kim", "Kim Cương", "Cao Thủ" };
    public const string Top = "Huyền Thoại";             // after the last tier, no divisions
    public const int Divisions = 3;                      // III, II, I
    public const int PointsPerDivision = 100;
    public static int PointsPerSurvivor => Balance.Config.pointsPerSurvivor;
    public static int LossPoints => Balance.Config.lossPoints;
    public static int WinGain(int survivors) => PointsPerSurvivor * Math.Max(0, survivors);
    public static int TopPoints => Tiers.Length * Divisions * PointsPerDivision;   // 1800: Huyền Thoại

    // 0 = Đồng III, 1 = Đồng II, ... 17 = Cao Thủ I, 18+ = Huyền Thoại (one more every 100 RP).
    public static int Step(int points) => Math.Max(0, points) / PointsPerDivision;

    public static int Tier(int points) => Math.Min(Tiers.Length, Step(points) / Divisions);

    public static bool IsTop(int points) => points >= TopPoints;

    public static string Name(int points)
    {
        if (IsTop(points)) return Top;
        int step = Step(points);
        return $"{Tiers[step / Divisions]} {new[] { "III", "II", "I" }[step % Divisions]}";
    }

    // RP inside the current division (0..99); at the top, RP above the Huyền Thoại line.
    public static int Progress(int points) => IsTop(points) ? points - TopPoints : Math.Max(0, points) % PointsPerDivision;

    // A loss never drops the player out of the tier they reached.
    public static int TierFloor(int points) =>
        IsTop(points) ? TopPoints : Tier(points) * Divisions * PointsPerDivision;

    // Enemy strength at a rank: Đồng III brings Lv1 monsters at 95% stats, every division adds
    // a level and 1% stats.
    public static int EnemyLevel(int points) => 1 + Step(points);
    public static int EnemyStatPercent(int points) =>
        Balance.Config.enemyStatBase + Math.Min(Balance.Config.enemyStatMaxBonus, Step(points));

    // Enemy AI at a rank, from the balance data (aiByTier).
    public static string EnemyAi(int points) => Balance.Config.AiForTier(Tier(points));

    static readonly string[] FirstNames =
    {
        "Aldric", "Rowan", "Elara", "Cassius", "Lyra", "Gideon", "Seraphine", "Darian", "Mira", "Tobias",
        "Isolde", "Kael", "Vivienne", "Bram", "Selene", "Corwin", "Aveline", "Ronan", "Freya", "Silas",
        "Imogen", "Lucan", "Wren", "Thaddeus", "Ophelia", "Ezra", "Rhea", "Dorian", "Nadia", "Griffin",
    };
    static readonly string[] LastNames =
    {
        "Blackwood", "Ashford", "Stormvale", "Thorne", "Ravenshaw", "Holloway", "Ironside", "Wintermere",
        "Duskwood", "Fairbairn", "Grimsby", "Hawthorne", "Kingsley", "Larkspur", "Mortimer", "Nightingale",
        "Oakheart", "Pemberton", "Quill", "Redmayne", "Silverstone", "Vance", "Whitlock", "Brightwater",
    };

    // A random summoner for this rank: three different species, all at the rank's level.
    public static ArenaMatch Opponent(int points, IReadOnlyList<string> species, IRandom rng)
    {
        var match = new ArenaMatch
        {
            Name = $"{FirstNames[rng.Next(FirstNames.Length)]} {LastNames[rng.Next(LastNames.Length)]}",
            StatPercent = EnemyStatPercent(points),
            Ai = EnemyAi(points),
        };
        var pool = species.Distinct().ToList();
        int level = EnemyLevel(points);
        for (int i = 0; i < ArenaRun.TeamSize && pool.Count > 0; i++)
        {
            string id = pool[rng.Next(pool.Count)];
            pool.Remove(id);
            match.AddMember(new Recruit { Id = id, Level = level });
        }
        return match;
    }
}
