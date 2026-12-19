// Progression: owned monsters, team, EXP and levels, the ranked arena (see Ranked.cs), recruiting,
// gold and summoning.
// Pure C# (no Unity), so it can be unit-tested without a scene.
using System;
using System.Collections.Generic;
using System.Linq;

// A monster the player owns (an entity: one object per monster in the roster; Id is its species,
// so a species is owned at most once). Invariants: Level >= 1, Exp >= 0, and after GainExp the EXP
// left is always less than what the next level needs.
public class OwnedMonster
{
    public string Id { get; internal set; }   // the species; fixed once the monster exists

    int level = 1, exp;
    public int Level { get => level; set => level = Math.Max(1, value); }
    public int Exp { get => exp; set => exp = Math.Max(0, value); }

    // Hard mode: fell in battle, can't fight until its species is summoned again.
    public bool Dead { get; internal set; }
    public bool CanFight => !Dead;

    public void Fall() => Dead = true;
    public void Revive() => Dead = false;

    // Adds EXP and levels up as many times as it covers; returns the number of levels gained.
    public int GainExp(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "EXP can't be negative.");
        int gained = 0;
        Exp += amount;
        while (Exp >= Leveling.ExpToNext(Level))
        {
            Exp -= Leveling.ExpToNext(Level);
            Level++;
            gained++;
        }
        return gained;
    }
}

// Easy: every monster from the start, and the dungeon lets you pick any node ahead.
// Normal: as designed. Hard: a monster that falls in battle stays out until summoned again.
public enum Difficulty { Easy, Normal, Hard }

// What one summon gave: a new monster, a fallen one back (hard), or EXP for one already owned.
public class SummonResult
{
    public OwnedMonster Monster;
    public bool New, Revived;
    public int Exp, LevelsGained;
}

// A monster the player can recruit: its species id and the level it joins at.
public class Recruit
{
    public string Id;
    public int Level = 1;
}

public class ExpGain
{
    public OwnedMonster Monster;
    public int Amount;
    public int LevelsGained;
}

public class BattleOutcome
{
    public bool Won;
    public int PointsBefore, PointsAfter;   // rank points before and after the match
    public readonly List<ExpGain> Exp = new List<ExpGain>();
    public readonly List<Recruit> Recruits = new List<Recruit>();   // the player may pick one
}

public static class Leveling
{
    public static double GrowthPerLevel => Balance.Config.growthPerLevel;   // +8% to every stat per level
    public const int MaxSpeed = 100;

    public static int ExpToNext(int level) => Balance.Config.expBase + Balance.Config.expPerLevel * (level - 1);

    public static int Scale(int baseStat, int level) =>
        (int)Math.Round(baseStat * (1.0 + GrowthPerLevel * (Math.Max(1, level) - 1)));

    public static int WinExp(double averageEnemyLevel) =>
        (int)Math.Round(Balance.Config.winExpBase + Balance.Config.winExpPerLevel * averageEnemyLevel);
}

// The player's save: monsters, team, ranked arena standing, dungeon run, gold (aggregate root).
// Everything is read-only from outside; it only changes through the methods below, which keep:
//   the team holds 1..TeamSize monsters (0 only while the roster is empty), all from the roster,
//   none fallen, none twice;  Gold >= 0;  RankPoints >= 0;  a summon only when CanSummon.
// (Setters are internal: the save code and the tests in Game.Battle.Tests may set them.)
public class ArenaRun
{
    public const int TeamSize = 3;
    public static int FreeSummonCount => Balance.Config.freeSummons;   // a new game starts with this many free summons
    public static int SummonCost => Balance.Config.summonCost;         // gold for every summon after that (one monster)

    readonly List<OwnedMonster> roster = new List<OwnedMonster>();
    readonly List<OwnedMonster> team = new List<OwnedMonster>();

    public IReadOnlyList<OwnedMonster> Roster { get; }
    public IReadOnlyList<OwnedMonster> Team { get; }
    public int RankPoints { get; internal set; }       // ranked arena (Ranks)
    public int BestRankPoints { get; internal set; }
    public int Wins { get; internal set; }             // ranked matches
    public int Losses { get; internal set; }
    public ArenaMatch Match { get; internal set; }     // the next ranked opponent, made when needed
    public DungeonRun Dungeon { get; internal set; }   // the dungeon run in progress, if any
    public BattleSnapshot SavedBattle { get; private set; }   // the fight in progress, null between fights
    public int DungeonClears { get; internal set; }    // dungeon bosses beaten
    public int Gold { get; internal set; }             // earned in the dungeon, spent on summons
    public int FreeSummonsLeft { get; internal set; }
    public bool FreeSummonUsed => FreeSummonsLeft <= 0;
    public Difficulty Difficulty { get; internal set; }
    public bool Permadeath => Difficulty == Difficulty.Hard;

    // A new game starts with no monsters (pass no ids) and FreeSummonCount free summons.
    // Starting with monsters counts as having used them.
    public ArenaRun(IEnumerable<string> starterIds, Difficulty difficulty = Difficulty.Normal)
    {
        Roster = roster.AsReadOnly();
        Team = team.AsReadOnly();
        Difficulty = difficulty;
        foreach (var id in starterIds.Distinct()) AddToRoster(new Recruit { Id = id, Level = 1 });
        FreeSummonsLeft = roster.Count > 0 ? 0 : FreeSummonCount;
    }

    // Place of a monster in the roster (-1 if it is not there).
    public int RosterIndex(OwnedMonster m) => roster.IndexOf(m);

    // ---------- Summoning ----------

    public bool CanSummon => !FreeSummonUsed || Gold >= SummonCost;

    // Level of a bought summon: a little below the three best monsters, so it is useful right away.
    public int SummonLevel()
    {
        if (Roster.Count == 0) return 1;
        double top = Roster.OrderByDescending(m => m.Level).Take(TeamSize).Average(m => m.Level);
        return Math.Max(1, (int)Math.Round(top) - 2);
    }

    // One monster per summon: free (at Lv1) while free summons are left, then for SummonCost gold
    // (at about the team's level). Any species can come, owned or not: a new one joins the roster,
    // a fallen one (hard) comes back, an owned one turns into DuplicateExp for that monster.
    // Returns the result in a list (empty if the player can't pay).
    public List<SummonResult> Summon(IReadOnlyList<string> species, IRandom rng)
    {
        var got = new List<SummonResult>();
        if (species == null || species.Count == 0 || !CanSummon) return got;
        int level;
        if (FreeSummonsLeft > 0)
        {
            FreeSummonsLeft--;
            level = 1;
        }
        else
        {
            Gold -= SummonCost;
            level = SummonLevel();
        }
        var pool = species.Distinct().ToList();
        string id = pool[rng.Next(pool.Count)];
        var owned = Roster.FirstOrDefault(m => m.Id == id);
        if (owned == null)
            got.Add(new SummonResult { Monster = AddToRoster(new Recruit { Id = id, Level = level }), New = true });
        else if (owned.Dead)
        {
            owned.Revive();
            if (team.Count < TeamSize && !team.Contains(owned)) team.Add(owned);
            got.Add(new SummonResult { Monster = owned, Revived = true });
        }
        else
        {
            int exp = DuplicateExp(owned);
            got.Add(new SummonResult { Monster = owned, Exp = exp, LevelsGained = owned.GainExp(exp) });
        }
        return got;
    }

    // EXP for summoning a species already owned: a full level's worth for that monster.
    public static int DuplicateExp(OwnedMonster m) => Leveling.ExpToNext(m.Level);

    // Easy mode: every species joins the roster at Lv1 (the first three make the team).
    public void UnlockAll(IEnumerable<string> species)
    {
        foreach (var id in species.Distinct())
            if (!Roster.Any(m => m.Id == id)) AddToRoster(new Recruit { Id = id, Level = 1 });
    }

    // Hard mode: monsters that fell in a battle leave the team until summoned again. A team left
    // empty is refilled from the monsters still standing.
    public void MarkFallen(IEnumerable<OwnedMonster> fallen)
    {
        if (!Permadeath) return;
        foreach (var m in fallen)
            if (m != null && Roster.Contains(m)) m.Fall();
        TidyTeam();
    }

    void TidyTeam()
    {
        team.RemoveAll(m => !m.CanFight);
        if (team.Count == 0)
            foreach (var m in roster.Where(m => m.CanFight).Take(TeamSize)) team.Add(m);
        // Nobody left to fight with and no way to pay for a summon would be a dead end: one free summon.
        if (team.Count == 0 && roster.Count > 0 && !CanSummon) FreeSummonsLeft = 1;
    }

    // New monsters join the team automatically while it has a free slot. A species is owned at most
    // once: recruiting one already owned (e.g. a boss monster) adds no copy - like a duplicate
    // summon, the owned monster comes back if it had fallen, or else gets DuplicateExp.
    public OwnedMonster AddToRoster(Recruit r)
    {
        if (r == null || string.IsNullOrEmpty(r.Id)) throw new ArgumentException("A recruit needs a species id.", nameof(r));
        var owned = roster.FirstOrDefault(x => x.Id == r.Id);
        if (owned != null)
        {
            if (owned.Dead)
            {
                owned.Revive();
                if (team.Count < TeamSize && !team.Contains(owned)) team.Add(owned);
            }
            else owned.GainExp(DuplicateExp(owned));
            return owned;
        }
        var m = new OwnedMonster { Id = r.Id, Level = Math.Max(1, r.Level) };
        roster.Add(m);
        if (team.Count < TeamSize) team.Add(m);
        return m;
    }

    // Puts the monster in the team or takes it out. The team always keeps 1 to 3 monsters.
    public bool ToggleTeam(OwnedMonster m)
    {
        if (m == null || !roster.Contains(m)) return false;
        if (team.Contains(m))
        {
            if (team.Count <= 1) return false;
            team.Remove(m);
            return true;
        }
        if (team.Count >= TeamSize || m.Dead) return false;
        team.Add(m);
        return true;
    }

    // The next ranked opponent (made once, then kept until the match is played).
    public ArenaMatch NextMatch(IReadOnlyList<string> species, IRandom rng)
    {
        if (Match == null || Match.Team.Count == 0) Match = Ranks.Opponent(RankPoints, species, rng);
        return Match;
    }

    // Remembers the fight in progress so that closing the game doesn't lose it; null once it is over.
    public void KeepBattle(BattleSnapshot battle) => SavedBattle = battle;

    // Applies a ranked match: EXP for the whole team (half on a loss), rank points up (10 per
    // surviving monster) or down
    // (never below the start of the tier), and on a win the enemy species not owned yet as
    // recruit offers. A new opponent is drawn for the next match.
    public BattleOutcome FinishRanked(bool won, int survivors = TeamSize)
    {
        IReadOnlyList<Recruit> enemies = Match != null ? Match.Team : new List<Recruit>();
        var outcome = new BattleOutcome { Won = won, PointsBefore = RankPoints };
        double average = enemies.Count > 0 ? enemies.Average(e => e.Level) : 1.0;
        int exp = Leveling.WinExp(average);
        if (!won) exp /= 2;
        foreach (var m in Team)
            outcome.Exp.Add(new ExpGain { Monster = m, Amount = exp, LevelsGained = m.GainExp(exp) });

        if (won)
        {
            Wins++;
            RankPoints += Ranks.WinGain(survivors);
            BestRankPoints = Math.Max(BestRankPoints, RankPoints);
            foreach (var e in enemies)
                if (!Roster.Any(r => r.Id == e.Id) && !outcome.Recruits.Any(r => r.Id == e.Id))
                    outcome.Recruits.Add(new Recruit { Id = e.Id, Level = e.Level });
        }
        else
        {
            Losses++;
            RankPoints = Math.Max(Ranks.TierFloor(RankPoints), RankPoints - Ranks.LossPoints);
        }
        outcome.PointsAfter = RankPoints;
        Match = null;
        SavedBattle = null;
        return outcome;
    }

    // ---------- Dungeon ----------

    // Starts a dungeon run with the current team (a run already in progress is kept).
    public DungeonRun StartDungeon(IReadOnlyList<string> species, int? seed = null)
    {
        if (Dungeon == null)
        {
            Dungeon = DungeonRun.Create(Team, species, seed);
            Dungeon.FreeRoam = Difficulty == Difficulty.Easy;
            Dungeon.Permadeath = Permadeath;
        }
        return Dungeon;
    }

    // Ends the dungeon run: every party member gets the banked EXP, the banked gold is added, and
    // after the boss the picked recruit (one of the boss's monsters) joins the roster. Returns the EXP gains.
    public List<ExpGain> EndDungeon(Recruit pick = null)
    {
        var gains = new List<ExpGain>();
        var d = Dungeon;
        if (d == null) return gains;
        Dungeon = null;
        Gold += d.BankedGold;
        foreach (var p in d.Party)
            if (Roster.Contains(p.Monster) && d.BankedExp > 0)
                gains.Add(new ExpGain { Monster = p.Monster, Amount = d.BankedExp, LevelsGained = p.Monster.GainExp(d.BankedExp) });
        if (d.Cleared)
        {
            DungeonClears++;
            var chosen = pick == null ? null : d.Recruits.FirstOrDefault(r => r.Id == pick.Id && r.Level == pick.Level);
            if (chosen != null) AddToRoster(chosen);
        }
        TidyTeam();
        return gains;
    }

    // ---------- Save / load ----------

    public RunSnapshot ToSnapshot()
    {
        var snapshot = new RunSnapshot
        {
            rankPoints = RankPoints, bestRankPoints = BestRankPoints, wins = Wins, losses = Losses, dungeonClears = DungeonClears,
            gold = Gold, freeSummonsLeft = FreeSummonsLeft, difficulty = (int)Difficulty,
        };
        foreach (var m in Roster)
            snapshot.roster.Add(new SavedMonster { id = m.Id, level = m.Level, exp = m.Exp, dead = m.Dead });
        foreach (var m in team)
            snapshot.team.Add(roster.IndexOf(m));
        if (Dungeon != null) snapshot.dungeon = Dungeon.ToSnapshot(Roster);
        if (SavedBattle != null) snapshot.battle = SavedBattle;
        if (Match != null)
        {
            snapshot.match.name = Match.Name;
            snapshot.match.statPercent = Match.StatPercent;
            snapshot.match.ai = Match.Ai;
            foreach (var e in Match.Team) snapshot.match.team.Add(new SavedMonster { id = e.Id, level = e.Level });
        }
        return snapshot;
    }

    // Rebuilds a run from a save. Monsters whose id is no longer known are dropped, and the team
    // is refilled from the roster if it ended up empty. Throws SaveCorruptedException if the data
    // can't make a game: nothing read, no roster, a newer save format, or no monster left after the
    // free summons were used (an empty roster is fine before them). A broken dungeon is only dropped.
    public static ArenaRun FromSnapshot(RunSnapshot snapshot, Func<string, bool> isKnown = null)
    {
        if (snapshot == null) throw new SaveCorruptedException("no data");
        if (snapshot.roster == null) throw new SaveCorruptedException("no monster list");
        if (snapshot.version > RunSnapshot.CurrentVersion)
            throw new SaveCorruptedException($"save format {snapshot.version} is newer than this game ({RunSnapshot.CurrentVersion})");
        var run = new ArenaRun(new string[0])
        {
            RankPoints = Math.Max(0, snapshot.rankPoints),
            BestRankPoints = Math.Max(0, Math.Max(snapshot.bestRankPoints, snapshot.rankPoints)),
            Wins = Math.Max(0, snapshot.wins),
            Losses = Math.Max(0, snapshot.losses),
            DungeonClears = Math.Max(0, snapshot.dungeonClears),
            Gold = Math.Max(0, snapshot.gold),
            // freeSummonsLeft is -1 in saves from before it existed: one free summon (of 3) or none
            FreeSummonsLeft = snapshot.freeSummonsLeft >= 0 ? Math.Min(FreeSummonCount, snapshot.freeSummonsLeft)
                : snapshot.freeSummonUsed || snapshot.version < 3 ? 0 : FreeSummonCount,
            Difficulty = (Difficulty)Math.Max(0, Math.Min(2, snapshot.difficulty)),
        };
        var byIndex = new Dictionary<int, OwnedMonster>();
        for (int i = 0; i < snapshot.roster.Count; i++)
        {
            var saved = snapshot.roster[i];
            if (saved == null || string.IsNullOrEmpty(saved.id) || (isKnown != null && !isKnown(saved.id))) continue;
            var m = new OwnedMonster { Id = saved.id, Level = Math.Max(1, saved.level), Exp = Math.Max(0, saved.exp), Dead = saved.dead };
            run.roster.Add(m);
            byIndex[i] = m;
        }
        if (run.Roster.Count == 0 && run.FreeSummonUsed) throw new SaveCorruptedException("no usable monster left");

        // Opponents saved before names went English (non-ASCII names) are dropped; a new one is drawn.
        if (snapshot.match != null && snapshot.match.team != null && (snapshot.match.name ?? "").All(c => c < 128))
        {
            var team = snapshot.match.team.Where(e => e != null && !string.IsNullOrEmpty(e.id) && (isKnown == null || isKnown(e.id))).ToList();
            if (team.Count > 0)
            {
                run.Match = new ArenaMatch
                {
                    Name = snapshot.match.name ?? "",
                    StatPercent = Math.Max(50, snapshot.match.statPercent),
                    Ai = string.IsNullOrEmpty(snapshot.match.ai) ? Ranks.EnemyAi(run.RankPoints) : snapshot.match.ai,
                };
                foreach (var e in team) run.Match.AddMember(new Recruit { Id = e.id, Level = Math.Max(1, e.level) });
            }
        }

        if (snapshot.team != null)
            foreach (int index in snapshot.team)
                if (byIndex.TryGetValue(index, out var m) && !m.Dead && !run.team.Contains(m) && run.team.Count < TeamSize)
                    run.team.Add(m);
        run.TidyTeam();

        // Party members point into the saved roster; remap them onto the monsters that were kept.
        if (snapshot.dungeon != null && snapshot.dungeon.active && snapshot.dungeon.party != null)
        {
            var kept = new List<OwnedMonster>();
            for (int i = 0; i < snapshot.roster.Count; i++) kept.Add(byIndex.TryGetValue(i, out var m) ? m : null);
            var party = snapshot.dungeon.party.Where(p => p != null && p.rosterIndex >= 0 && p.rosterIndex < kept.Count && kept[p.rosterIndex] != null);
            var original = snapshot.dungeon.party;
            snapshot.dungeon.party = party.Select(p => new SavedPartyMember { rosterIndex = run.roster.IndexOf(kept[p.rosterIndex]), hp = p.hp }).ToList();
            run.Dungeon = DungeonRun.FromSnapshot(snapshot.dungeon, run.Roster, isKnown);
            snapshot.dungeon.party = original;
            if (run.Dungeon != null)
            {
                run.Dungeon.FreeRoam = run.Difficulty == Difficulty.Easy;
                run.Dungeon.Permadeath = run.Permadeath;
            }
        }

        // A fight in progress is kept only while what it belongs to is still there.
        var battle = snapshot.battle;
        if (battle != null && battle.active && (battle.dungeon ? run.Dungeon != null && run.Dungeon.InFight : run.Match != null && run.Team.Count > 0))
            run.SavedBattle = battle;
        return run;
    }
}

// Save file format (serialised with Unity's JsonUtility, so: public fields, [Serializable]).
[Serializable]
public class SavedMatch
{
    public string name;
    public int statPercent = 100;
    public string ai = "";      // enemy AI id; empty in old saves (then it follows the rank)
    public List<SavedMonster> team = new List<SavedMonster>();
}

[Serializable]
public class SavedMonster
{
    public string id;
    public int level = 1;
    public int exp;
    public bool dead;   // hard mode
}

[Serializable]
public class RunSnapshot
{
    public const int CurrentVersion = 6;
    public int version = CurrentVersion;   // 3: gold and the free summon; 4: ranked arena; 5: three free summons; 6: difficulty
    public int difficulty = (int)Difficulty.Normal;
    public int rankPoints;
    public int bestRankPoints;
    public int wins, losses;
    public SavedMatch match = new SavedMatch();   // no team when there is none
    public List<SavedMonster> roster = new List<SavedMonster>();
    public List<int> team = new List<int>();   // indices into roster
    public int dungeonClears;
    public int gold;
    public bool freeSummonUsed;        // before version 5
    public int freeSummonsLeft = -1;
    public DungeonSnapshot dungeon = new DungeonSnapshot();   // active = false when there is none
    public BattleSnapshot battle = new BattleSnapshot();      // the same; missing in older saves
}
