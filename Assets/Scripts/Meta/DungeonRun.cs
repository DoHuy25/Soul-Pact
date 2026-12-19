// Dungeon mode: a branching map of floors (pick one of 2-3 nodes per floor), HP that carries over
// between fights, temporary relics that buff the whole party, EXP and gold paid out when the run
// ends, and a high-level recruit for beating the boss. Pure C# (no Unity), so it can be unit-tested.
using System;
using System.Collections.Generic;
using System.Linq;

public enum NodeKind { Battle, Elite, Rest, Treasure, Boss }

// Percent bonuses added to the party's stats for the rest of the run (a value: relics add theirs
// into the run's total). Serializable so relics can be read from StreamingAssets/relics.json.
[Serializable]
public class StatBonus
{
    public int Hp, Atk, Def, Mag, Res, Spd;

    public static int Apply(int value, int percent) => (int)Math.Round(value * (100 + percent) / 100.0);

    public void Add(StatBonus o)
    {
        Hp += o.Hp; Atk += o.Atk; Def += o.Def; Mag += o.Mag; Res += o.Res; Spd += o.Spd;
    }
}

// A dungeon relic, read from StreamingAssets/relics.json (the defaults below when the file is missing).
// Its picture is Resources/Castle/dlg_r_<Id> (dlg_rs_<Id> small); a relic without one shows the chest.
[Serializable]
public class RelicDef
{
    public string Id, Name, Description;
    public StatBonus Bonus = new StatBonus();
    public int HealAfterWin;   // percent of max HP every surviving monster gets back after a won fight
}

// The relics file: { "relics": [ { "Id": ..., "Name": ..., "Description": ..., "Bonus": { "Atk": 15 }, "HealAfterWin": 0 } ] }
[Serializable]
public class RelicList
{
    public RelicDef[] relics;
}

public static class Relics
{
    public const int MaxBonus = 100, MaxHealAfterWin = 100;

    static IReadOnlyList<RelicDef> all = Defaults;

    // Every relic of the game, in the order of the data.
    public static IReadOnlyList<RelicDef> All => all;

    // Uses relics read from the data after checking them (InvalidContentException names the first
    // problem; the relics in use stay as they were).
    public static void Use(IEnumerable<RelicDef> relics)
    {
        var list = relics?.ToList();
        void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidContentException("relics.json", what);
        }
        Check(list != null && list.Count > 0, "cần ít nhất 1 cổ vật");
        var ids = new HashSet<string>();
        foreach (var r in list)
        {
            Check(r != null && !string.IsNullOrWhiteSpace(r.Id), "cổ vật thiếu Id");
            Check(ids.Add(r.Id), $"Id \"{r.Id}\" bị trùng");
            Check(!string.IsNullOrWhiteSpace(r.Name), $"\"{r.Id}\" thiếu Name");
            Check(!string.IsNullOrWhiteSpace(r.Description), $"\"{r.Id}\" thiếu Description");
            var b = r.Bonus ?? new StatBonus();
            Check(new[] { b.Hp, b.Atk, b.Def, b.Mag, b.Res, b.Spd }.All(v => v >= -MaxBonus && v <= MaxBonus),
                $"\"{r.Id}\": Bonus phải trong -{MaxBonus}..{MaxBonus}%");
            Check(r.HealAfterWin >= 0 && r.HealAfterWin <= MaxHealAfterWin, $"\"{r.Id}\": HealAfterWin phải trong 0..{MaxHealAfterWin}%");
            if (r.Bonus == null) r.Bonus = new StatBonus();
        }
        all = list.AsReadOnly();
    }

    public static void Reset() => all = Defaults;

    public static RelicDef Find(string id) => all.FirstOrDefault(r => r.Id == id);

    static RelicDef[] Defaults => new[]
    {
        new RelicDef { Id = "fang",   Name = "Nanh Sói",       Description = "Cả đội +15% Tấn công",  Bonus = new StatBonus { Atk = 15 } },
        new RelicDef { Id = "stone",  Name = "Khiên Đá",       Description = "Cả đội +15% Phòng thủ", Bonus = new StatBonus { Def = 15 } },
        new RelicDef { Id = "orb",    Name = "Ngọc Pháp",      Description = "Cả đội +15% Phép",      Bonus = new StatBonus { Mag = 15 } },
        new RelicDef { Id = "cloak",  Name = "Áo Choàng Bạc",  Description = "Cả đội +15% Kháng phép", Bonus = new StatBonus { Res = 15 } },
        new RelicDef { Id = "feather",Name = "Lông Vũ Gió",    Description = "Cả đội +10% Tốc độ",    Bonus = new StatBonus { Spd = 10 } },
        new RelicDef { Id = "heart",  Name = "Tim Rồng",       Description = "Cả đội +15% Máu tối đa", Bonus = new StatBonus { Hp = 15 } },
        new RelicDef { Id = "spring", Name = "Suối Nguồn",     Description = "Thắng trận: hồi 15% máu", HealAfterWin = 15 },
        new RelicDef { Id = "crown",  Name = "Vương Miện Cổ",  Description = "Cả đội +5% mọi chỉ số",
            Bonus = new StatBonus { Hp = 5, Atk = 5, Def = 5, Mag = 5, Res = 5, Spd = 5 } },
    };
}

// An enemy in a dungeon fight: its species, level and a stat multiplier (wild monsters are weaker
// than the summoners' ones, and get stronger deeper in).
public class DungeonEnemy
{
    public string Id;
    public int Level = 1;
    public int StatPercent = 100;
}

// One node of the dungeon map. Read-only from outside: made by DungeonRun (or read from a save).
// The lists are internal so DungeonRun - and the tests - can build a map.
public class DungeonNode
{
    internal readonly List<int> next = new List<int>();
    internal readonly List<DungeonEnemy> enemies = new List<DungeonEnemy>();

    public DungeonNode()
    {
        Next = next.AsReadOnly();
        Enemies = enemies.AsReadOnly();
    }

    public int Floor { get; internal set; }
    public int Index { get; internal set; }
    public NodeKind Kind { get; internal set; }
    public IReadOnlyList<int> Next { get; }                    // indices into the next floor
    public IReadOnlyList<DungeonEnemy> Enemies { get; }
    public bool IsFight => Kind == NodeKind.Battle || Kind == NodeKind.Elite || Kind == NodeKind.Boss;

    // Enemy AI for this node's fight (balance data): plain battles are random, elites aggressive,
    // the boss tactical by default.
    public string Ai =>
        Kind == NodeKind.Boss ? Balance.Config.bossAi : Kind == NodeKind.Elite ? Balance.Config.eliteAi : Balance.Config.battleAi;
}

// One monster of the dungeon party. Its HP is kept as a part of max HP, because max HP changes
// with relics; always 0..1 (0 = fainted: out of fights until a rest).
public class DungeonMember
{
    public OwnedMonster Monster { get; internal set; }

    double hp = 1.0;
    public double Hp
    {
        get => hp;
        set => hp = double.IsNaN(value) ? 0.0 : Math.Max(0.0, Math.Min(1.0, value));
    }

    public bool Fainted => Hp <= 0.0;

    // Gets back a part of max HP (a rest wakes fainted members too).
    public void Recover(double part) => Hp += Math.Max(0.0, part);
}

public class DungeonFightResult
{
    public bool Won;
    public int Exp;             // banked for every party member, paid when the run ends
    public int Gold;            // banked for the player, paid when the run ends
    public RelicDef Relic;      // found after an elite
    public bool Cleared;        // the boss is beaten
}

public class DungeonRun
{
    public const int Floors = 9;                 // the last one is the boss, the one before it a rest or a treasure
    // Tunable numbers come from the balance data (StreamingAssets/balance.json).
    public static double RestHeal => Balance.Config.restHeal;   // rest: fraction of max HP back, fainted ones too
    public static int NormalStats => Balance.Config.normalStats;
    public static int EliteStats => Balance.Config.eliteStats;
    public static int BossStats => Balance.Config.bossStats;
    public static int GrowthPerFloor => Balance.Config.growthPerFloor;
    public static int BossLeadLevels => Balance.Config.bossLeadLevels;   // boss's lead monster: levels above the party
    public const int TreasureOffers = 3;

    // Read-only from outside: a run only changes through Enter, TakeRelic, SkipTreasure,
    // FinishFight and Abandon, which keep its rules (only a node linked from the current one can be
    // entered - any later one with FreeRoam -, a treasure gives one of its offers, banked EXP and
    // gold never go down). The lists are internal so the tests can set up a situation.
    readonly List<DungeonMember> party = new List<DungeonMember>();
    internal readonly List<List<DungeonNode>> map = new List<List<DungeonNode>>();
    readonly List<IReadOnlyList<DungeonNode>> floorViews = new List<IReadOnlyList<DungeonNode>>();
    internal readonly List<string> relicIds = new List<string>();
    readonly List<string> offers = new List<string>();
    readonly List<Recruit> recruits = new List<Recruit>();
    readonly List<DungeonNode> path = new List<DungeonNode>();

    public IReadOnlyList<DungeonMember> Party { get; }
    public IReadOnlyList<IReadOnlyList<DungeonNode>> Map { get; }
    public IReadOnlyList<string> RelicIds { get; }
    public IReadOnlyList<string> Offers { get; }               // treasure: relics to pick from
    public IReadOnlyList<Recruit> Recruits { get; }            // after the boss: pick one
    public IReadOnlyList<DungeonNode> Path { get; }            // nodes visited, one per floor
    public int Level { get; internal set; } = 1;               // party's average level at the start; enemies are built from it
    public DungeonNode Current { get; internal set; }          // null before the first choice
    public bool Resolved { get; internal set; } = true;        // false while the current node still has to be played
    public bool Over { get; internal set; }
    public bool Cleared { get; internal set; }
    public bool FreeRoam { get; internal set; }                // easy: any node on a later floor can be picked
    public bool Permadeath { get; internal set; }              // hard: party members that faint are dead (no rest brings them back)
    public int BankedExp { get; internal set; }                // per party member
    public int BankedGold { get; internal set; }

    readonly IRandom rng;

    DungeonRun(IRandom rng)
    {
        this.rng = rng;
        Party = party.AsReadOnly();
        Map = floorViews.AsReadOnly();
        RelicIds = relicIds.AsReadOnly();
        Offers = offers.AsReadOnly();
        Recruits = recruits.AsReadOnly();
        Path = path.AsReadOnly();
    }

    void AddFloor(List<DungeonNode> floor)
    {
        map.Add(floor);
        floorViews.Add(floor.AsReadOnly());
    }

    public static DungeonRun Create(IEnumerable<OwnedMonster> team, IReadOnlyList<string> species, int? seed = null)
    {
        var run = new DungeonRun(seed.HasValue ? new SystemRandom(seed.Value) : new SystemRandom());
        if (team == null) throw new GameRuleException("The dungeon needs at least one monster.");
        foreach (var m in team) run.party.Add(new DungeonMember { Monster = m });
        if (run.party.Count == 0) throw new GameRuleException("The dungeon needs at least one monster.");
        if (species == null || species.Count == 0) throw new GameRuleException("No monster species for the enemies.");
        run.Level = Math.Max(1, (int)Math.Round(run.party.Average(p => p.Monster.Level)));
        run.GenerateMap(species);
        return run;
    }

    // ---------- Map ----------

    void GenerateMap(IReadOnlyList<string> species)
    {
        for (int f = 0; f < Floors; f++)
        {
            var kinds = new List<NodeKind>();
            if (f == Floors - 1) kinds.Add(NodeKind.Boss);
            else if (f == Floors - 2) { kinds.Add(NodeKind.Rest); kinds.Add(NodeKind.Treasure); }
            else if (f == 0) for (int i = 0, n = rng.Next(2, 4); i < n; i++) kinds.Add(NodeKind.Battle);
            else for (int i = 0, n = rng.Next(3) == 0 ? 2 : 3; i < n; i++) kinds.Add(RandomKind(f));

            var floor = new List<DungeonNode>();
            for (int i = 0; i < kinds.Count; i++)
            {
                var node = new DungeonNode { Floor = f, Index = i, Kind = kinds[i] };
                FillEnemies(node, species);
                floor.Add(node);
            }
            AddFloor(floor);
        }
        for (int f = 0; f + 1 < Floors; f++) Connect(map[f], map[f + 1]);
    }

    NodeKind RandomKind(int floor)
    {
        var c = Balance.Config;
        int battle = c.battleWeight, treasure = c.treasureWeight;
        int elite = floor >= 2 ? c.eliteWeight : 0, rest = floor >= 2 ? c.restWeight : 0;
        int roll = rng.Next(battle + treasure + elite + rest);
        if ((roll -= battle) < 0) return NodeKind.Battle;
        if ((roll -= treasure) < 0) return NodeKind.Treasure;
        if ((roll -= elite) < 0) return NodeKind.Elite;
        return NodeKind.Rest;
    }

    static double Position(int i, int count) => count <= 1 ? 0.5 : (double)i / (count - 1);

    // Each node links to the node at the same height on the next floor, sometimes also to a
    // neighbour of it; then every node that nobody reaches gets a link from the nearest node.
    void Connect(List<DungeonNode> from, List<DungeonNode> to)
    {
        foreach (var node in from)
        {
            int j = (int)Math.Round(Position(node.Index, from.Count) * (to.Count - 1));
            node.next.Add(j);
            if (to.Count > 1 && rng.Next(2) == 0)
            {
                int k = j + (rng.Next(2) == 0 ? -1 : 1);
                if (k < 0 || k >= to.Count) k = j + (j == 0 ? 1 : -1);
                if (!node.next.Contains(k)) node.next.Add(k);
            }
        }
        for (int j = 0; j < to.Count; j++)
        {
            if (from.Any(n => n.next.Contains(j))) continue;
            int i = (int)Math.Round(Position(j, to.Count) * (from.Count - 1));
            from[i].next.Add(j);
        }
        foreach (var node in from) node.next.Sort();
    }

    void FillEnemies(DungeonNode node, IReadOnlyList<string> species)
    {
        string Pick() => species[rng.Next(species.Count)];
        int grow = GrowthPerFloor * node.Floor;
        switch (node.Kind)
        {
            case NodeKind.Battle:
                for (int i = 0; i < 2; i++)
                    node.enemies.Add(new DungeonEnemy { Id = Pick(), Level = Level, StatPercent = NormalStats + grow });
                break;
            case NodeKind.Elite:
                for (int i = 0; i < 3; i++)
                    node.enemies.Add(new DungeonEnemy { Id = Pick(), Level = Level, StatPercent = EliteStats + grow });
                break;
            case NodeKind.Boss:
                node.enemies.Add(new DungeonEnemy { Id = Pick(), Level = Level, StatPercent = BossStats });
                node.enemies.Add(new DungeonEnemy { Id = Pick(), Level = Level + BossLeadLevels, StatPercent = BossStats });
                node.enemies.Add(new DungeonEnemy { Id = Pick(), Level = Level, StatPercent = BossStats });
                break;
        }
    }

    // ---------- Playing ----------

    public int FloorReached => Current == null ? 0 : Current.Floor + 1;
    public bool InFight => Current != null && Current.IsFight && !Resolved;   // a fight still to be played (or finished)
    public int AliveCount => party.Count(p => !p.Fainted);
    public DungeonNode Boss => Map[Floors - 1][0];

    // The nodes the player may go to next (none while the current node is unfinished).
    public List<DungeonNode> Choices()
    {
        if (Over || !Resolved) return new List<DungeonNode>();
        if (FreeRoam)
        {
            int after = Current == null ? -1 : Current.Floor;
            return map.Where(f => f.Count > 0 && f[0].Floor > after).SelectMany(f => f).ToList();
        }
        if (Current == null) return map[0].ToList();
        if (Current.Floor + 1 >= map.Count) return new List<DungeonNode>();
        var next = map[Current.Floor + 1];
        return Current.next.Where(i => i >= 0 && i < next.Count).Select(i => next[i]).ToList();
    }

    // Moves to a node. Rests apply at once; treasures wait for TakeRelic/SkipTreasure;
    // fights wait for FinishFight.
    public bool Enter(DungeonNode node)
    {
        if (node == null || !Choices().Contains(node)) return false;
        Current = node;
        path.Add(node);
        Resolved = false;
        offers.Clear();
        switch (node.Kind)
        {
            case NodeKind.Rest:
                foreach (var p in party)
                    if (!p.Monster.Dead) p.Recover(RestHeal);
                Resolved = true;
                break;
            case NodeKind.Treasure:
                offers.AddRange(UnownedRelics().OrderBy(_ => rng.Next()).Take(TreasureOffers).Select(r => r.Id));
                if (offers.Count == 0) Resolved = true;
                break;
        }
        return true;
    }

    IEnumerable<RelicDef> UnownedRelics() => Relics.All.Where(r => !relicIds.Contains(r.Id));

    public bool TakeRelic(string id)
    {
        if (Resolved || Current == null || Current.Kind != NodeKind.Treasure || !offers.Contains(id)) return false;
        relicIds.Add(id);
        offers.Clear();
        Resolved = true;
        return true;
    }

    public void SkipTreasure()
    {
        if (Resolved || Current == null || Current.Kind != NodeKind.Treasure) return;
        offers.Clear();
        Resolved = true;
    }

    public StatBonus TeamBonus()
    {
        var total = new StatBonus();
        foreach (var id in relicIds)
        {
            var r = Relics.Find(id);
            if (r != null) total.Add(r.Bonus);
        }
        return total;
    }

    int HealAfterWin() => relicIds.Select(Relics.Find).Where(r => r != null).Sum(r => r.HealAfterWin);

    public static int FightExp(NodeKind kind, int level)
    {
        int exp = Leveling.WinExp(level);
        if (kind == NodeKind.Elite) return exp * Balance.Config.eliteExpPercent / 100;
        if (kind == NodeKind.Boss) return exp * Balance.Config.bossExpPercent / 100;
        return exp;
    }

    // Gold for a won fight: more on deeper floors, most for elites and the boss.
    public static int FightGold(NodeKind kind, int floor)
    {
        var c = Balance.Config;
        if (kind == NodeKind.Boss) return c.bossGold;
        if (kind == NodeKind.Elite) return c.eliteGold + c.goldPerFloor * floor;
        return c.battleGold + c.goldPerFloor * floor;
    }

    // Records a fight: hpAfter[i] is party member i's HP fraction at the end (0 = fainted; members
    // that sat out fainted keep 0). A loss ends the run; the boss win clears it.
    public DungeonFightResult FinishFight(bool won, IList<double> hpAfter)
    {
        if (!InFight) return null;
        for (int i = 0; i < party.Count && hpAfter != null && i < hpAfter.Count; i++)
            party[i].Hp = hpAfter[i];
        if (Permadeath)
            foreach (var p in party)
                if (p.Fainted) p.Monster.Fall();

        var result = new DungeonFightResult { Won = won };
        Resolved = true;
        if (!won)
        {
            Over = true;
            return result;
        }

        result.Exp = FightExp(Current.Kind, Level);
        BankedExp += result.Exp;
        result.Gold = FightGold(Current.Kind, Current.Floor);
        BankedGold += result.Gold;
        double heal = HealAfterWin() / 100.0;
        foreach (var p in party)
            if (!p.Fainted) p.Recover(heal);

        if (Current.Kind == NodeKind.Elite)
        {
            var found = UnownedRelics().ToList();
            if (found.Count > 0)
            {
                result.Relic = found[rng.Next(found.Count)];
                relicIds.Add(result.Relic.Id);
            }
        }
        if (Current.Kind == NodeKind.Boss)
        {
            Over = Cleared = result.Cleared = true;
            foreach (var e in Current.Enemies.OrderByDescending(x => x.Level))   // best one first
                if (!recruits.Any(r => r.Id == e.Id))
                    recruits.Add(new Recruit { Id = e.Id, Level = e.Level });
        }
        return result;
    }

    // Gives up: the run ends, banked EXP is still paid.
    public void Abandon()
    {
        Over = true;
        Resolved = true;
        offers.Clear();
    }

    // ---------- Save / load ----------

    public DungeonSnapshot ToSnapshot(IReadOnlyList<OwnedMonster> roster)
    {
        var s = new DungeonSnapshot
        {
            active = true, level = Level, resolved = Resolved, over = Over, cleared = Cleared, bankedExp = BankedExp,
            bankedGold = BankedGold,
            currentFloor = Current != null ? Current.Floor : -1, currentIndex = Current != null ? Current.Index : -1,
        };
        foreach (var p in party) s.party.Add(new SavedPartyMember { rosterIndex = IndexIn(roster, p.Monster), hp = p.Hp });
        foreach (var floor in map)
        {
            var sf = new SavedFloor();
            foreach (var n in floor)
            {
                var sn = new SavedNode { kind = (int)n.Kind };
                sn.next.AddRange(n.next);
                foreach (var e in n.enemies) sn.enemies.Add(new SavedEnemy { id = e.Id, level = e.Level, stats = e.StatPercent });
                sf.nodes.Add(sn);
            }
            s.floors.Add(sf);
        }
        foreach (var n in path) s.path.Add(n.Index);
        s.relics.AddRange(relicIds);
        s.offers.AddRange(offers);
        foreach (var r in recruits) s.recruits.Add(new SavedMonster { id = r.Id, level = r.Level });
        return s;
    }

    // Place of a monster in the roster, by reference (-1 if absent).
    static int IndexIn(IReadOnlyList<OwnedMonster> roster, OwnedMonster m)
    {
        for (int i = 0; i < roster.Count; i++)
            if (ReferenceEquals(roster[i], m)) return i;
        return -1;
    }

    // Returns null if the save has no usable dungeon (inactive, broken map or no party left).
    public static DungeonRun FromSnapshot(DungeonSnapshot s, IReadOnlyList<OwnedMonster> roster, Func<string, bool> isKnown = null)
    {
        if (s == null || !s.active || s.floors == null || s.floors.Count == 0 || s.party == null || roster == null) return null;
        bool Known(string id) => !string.IsNullOrEmpty(id) && (isKnown == null || isKnown(id));
        var run = new DungeonRun(new SystemRandom())
        {
            Level = Math.Max(1, s.level), Resolved = s.resolved, Over = s.over, Cleared = s.cleared,
            BankedExp = Math.Max(0, s.bankedExp),
            BankedGold = Math.Max(0, s.bankedGold),
        };
        foreach (var p in s.party)
            if (p != null && p.rosterIndex >= 0 && p.rosterIndex < roster.Count)
                run.party.Add(new DungeonMember { Monster = roster[p.rosterIndex], Hp = p.hp });
        if (run.party.Count == 0) return null;

        for (int f = 0; f < s.floors.Count; f++)
        {
            var floor = new List<DungeonNode>();
            var nodes = s.floors[f] != null && s.floors[f].nodes != null ? s.floors[f].nodes : new List<SavedNode>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var sn = nodes[i] ?? new SavedNode();
                var node = new DungeonNode { Floor = f, Index = i, Kind = (NodeKind)Math.Max(0, Math.Min(4, sn.kind)) };
                if (sn.next != null) node.next.AddRange(sn.next);
                if (sn.enemies != null)
                    foreach (var e in sn.enemies)
                        if (e != null && Known(e.id))
                            node.enemies.Add(new DungeonEnemy { Id = e.id, Level = Math.Max(1, e.level), StatPercent = Math.Max(1, e.stats) });
                floor.Add(node);
            }
            if (floor.Count == 0) return null;
            run.AddFloor(floor);
        }
        foreach (var floor in run.map)
            foreach (var node in floor)
                if (node.IsFight && node.Enemies.Count == 0) return null;   // species removed from the game

        if (s.currentFloor >= 0)
        {
            if (s.currentFloor >= run.map.Count || s.currentIndex < 0 || s.currentIndex >= run.map[s.currentFloor].Count) return null;
            run.Current = run.map[s.currentFloor][s.currentIndex];
        }
        else run.Resolved = true;
        if (s.path != null)
            for (int f = 0; f < s.path.Count && f < run.map.Count; f++)
            {
                int i = s.path[f];
                if (i < 0 || i >= run.map[f].Count) break;
                run.path.Add(run.map[f][i]);
            }

        if (s.relics != null) run.relicIds.AddRange(s.relics.Where(id => Relics.Find(id) != null).Distinct());
        if (s.offers != null) run.offers.AddRange(s.offers.Where(id => Relics.Find(id) != null));
        if (run.Current != null && run.Current.Kind == NodeKind.Treasure && !run.Resolved && run.offers.Count == 0)
            run.Resolved = true;
        if (s.recruits != null)
            foreach (var r in s.recruits)
                if (r != null && Known(r.id)) run.recruits.Add(new Recruit { Id = r.id, Level = Math.Max(1, r.level) });
        return run;
    }
}

[Serializable]
public class SavedPartyMember
{
    public int rosterIndex;
    public double hp = 1.0;   // not a float: 7/25 would come back a little higher and round up to 8/25
}

[Serializable]
public class SavedEnemy
{
    public string id;
    public int level = 1;
    public int stats = 100;
}

[Serializable]
public class SavedNode
{
    public int kind;
    public List<int> next = new List<int>();
    public List<SavedEnemy> enemies = new List<SavedEnemy>();
}

[Serializable]
public class SavedFloor
{
    public List<SavedNode> nodes = new List<SavedNode>();
}

[Serializable]
public class DungeonSnapshot
{
    public bool active;
    public int level = 1;
    public int currentFloor = -1, currentIndex = -1;
    public bool resolved = true, over, cleared;
    public int bankedExp;
    public int bankedGold;
    public List<SavedPartyMember> party = new List<SavedPartyMember>();
    public List<SavedFloor> floors = new List<SavedFloor>();
    public List<int> path = new List<int>();   // visited node index on each floor
    public List<string> relics = new List<string>();
    public List<string> offers = new List<string>();
    public List<SavedMonster> recruits = new List<SavedMonster>();
}
