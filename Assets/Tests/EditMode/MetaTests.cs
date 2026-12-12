// EditMode tests for progression: team rules, EXP, levels, ranked arena, recruiting, summoning.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class MetaTests
{
    static ArenaRun NewRun() => new ArenaRun(new[] { "a", "b", "c" });

    static List<Recruit> Enemies(params (string id, int level)[] team) =>
        team.Select(t => new Recruit { Id = t.id, Level = t.level }).ToList();

    [Test]
    public void Starters_FillTheTeam()
    {
        var run = NewRun();
        Assert.AreEqual(3, run.Roster.Count);
        Assert.AreEqual(3, run.Team.Count);
        Assert.AreEqual(0, run.RankPoints);
    }

    [Test]
    public void AddExp_CanGainSeveralLevels()
    {
        var m = new OwnedMonster();
        int gained = m.GainExp(160);   // 60 to reach Lv2, 90 more to reach Lv3

        Assert.AreEqual(2, gained);
        Assert.AreEqual(3, m.Level);
        Assert.AreEqual(10, m.Exp);
    }

    [Test]
    public void Scale_Adds8PercentPerLevel()
    {
        Assert.AreEqual(100, Leveling.Scale(100, 1));
        Assert.AreEqual(116, Leveling.Scale(100, 3));
    }

    static ArenaMatch Match(params (string id, int level)[] team)
    {
        var m = new ArenaMatch { Name = "Test" };
        foreach (var e in Enemies(team)) m.AddMember(e);
        return m;
    }

    [Test]
    public void Win_GivesRankPoints_Exp_AndOffersUnownedEnemies()
    {
        var run = NewRun();
        run.Match = Match(("a", 1), ("x", 2), ("y", 2), ("x", 2));
        var outcome = run.FinishRanked(true);

        Assert.IsTrue(outcome.Won);
        Assert.AreEqual(Ranks.WinGain(ArenaRun.TeamSize), run.RankPoints);
        Assert.AreEqual(Ranks.WinGain(ArenaRun.TeamSize), run.BestRankPoints);
        Assert.AreEqual(1, run.Wins);
        int exp = Leveling.WinExp((1 + 2 + 2 + 2) / 4.0);
        Assert.AreEqual(3, outcome.Exp.Count);
        Assert.IsTrue(outcome.Exp.All(g => g.Amount == exp));
        CollectionAssert.AreEqual(new[] { "x", "y" }, outcome.Recruits.Select(r => r.Id).ToList());
        Assert.IsNull(run.Match);                                  // a new opponent is drawn next time
    }

    [Test]
    public void Loss_TakesRankPoints_ButNeverBelowTheTier_AndHalfExp()
    {
        var run = NewRun();
        run.RankPoints = 350;                                      // Bạc III, 50 RP
        run.Match = Match(("x", 1));
        var outcome = run.FinishRanked(false);
        Assert.AreEqual(330, run.RankPoints);
        Assert.AreEqual(Leveling.WinExp(1) / 2, outcome.Exp[0].Amount);
        Assert.IsEmpty(outcome.Recruits);

        run.RankPoints = 310;                                      // close to the start of Bạc
        run.Match = Match(("x", 1));
        run.FinishRanked(false);
        Assert.AreEqual(300, run.RankPoints);
        Assert.AreEqual("Bạc III", Ranks.Name(run.RankPoints));
        Assert.AreEqual(2, run.Losses);
    }

    [Test]
    public void Ranks_HaveNames_AndOpponentsGetStronger()
    {
        Assert.AreEqual("Đồng III", Ranks.Name(0));
        Assert.AreEqual("Đồng I", Ranks.Name(250));
        Assert.AreEqual("Vàng II", Ranks.Name(710));
        Assert.AreEqual(Ranks.Top, Ranks.Name(Ranks.TopPoints + 40));
        Assert.AreEqual(40, Ranks.Progress(Ranks.TopPoints + 40));

        var species = new[] { "a", "b", "c", "d", "e" };
        var low = Ranks.Opponent(0, species, new SystemRandom(1));
        var high = Ranks.Opponent(1500, species, new SystemRandom(1));
        Assert.AreEqual(3, low.Team.Select(m => m.Id).Distinct().Count());
        Assert.Less(low.Team[0].Level, high.Team[0].Level);
        Assert.Less(low.StatPercent, high.StatPercent);
    }

    [Test]
    public void NextMatch_IsKept_UntilItIsPlayed()
    {
        var run = NewRun();
        var species = new[] { "a", "b", "c", "d", "e" };
        var first = run.NextMatch(species, new SystemRandom(1));
        Assert.AreSame(first, run.NextMatch(species, new SystemRandom(2)));
        run.FinishRanked(true);
        Assert.AreNotSame(first, run.NextMatch(species, new SystemRandom(3)));
    }

    [Test]
    public void Snapshot_RoundTripsTheWholeRun()
    {
        var run = NewRun();
        var d = run.AddToRoster(new Recruit { Id = "d", Level = 4 });
        d.Exp = 33;
        run.ToggleTeam(run.Team[0]);   // team: b, c
        run.ToggleTeam(d);             // team: b, c, d
        run.RankPoints = 420;
        run.BestRankPoints = 600;
        run.Wins = 9;
        run.Losses = 4;
        run.Match = Match(("x", 5), ("y", 5));
        run.Match.StatPercent = 104;

        var copy = ArenaRun.FromSnapshot(run.ToSnapshot());

        CollectionAssert.AreEqual(new[] { "a", "b", "c", "d" }, copy.Roster.Select(m => m.Id).ToList());
        CollectionAssert.AreEqual(new[] { "b", "c", "d" }, copy.Team.Select(m => m.Id).ToList());
        Assert.AreEqual(4, copy.Roster[3].Level);
        Assert.AreEqual(33, copy.Roster[3].Exp);
        Assert.AreEqual(420, copy.RankPoints);
        Assert.AreEqual(600, copy.BestRankPoints);
        Assert.AreEqual(9, copy.Wins);
        Assert.AreEqual(4, copy.Losses);
        CollectionAssert.AreEqual(new[] { "x", "y" }, copy.Match.Team.Select(m => m.Id).ToList());
        Assert.AreEqual(5, copy.Match.Team[0].Level);
        Assert.AreEqual(104, copy.Match.StatPercent);
        Assert.AreSame(copy.Roster[1], copy.Team[0]);   // team entries are the roster's own objects
    }

    [Test]
    public void Snapshot_DropsUnknownMonsters_AndRefillsTheTeam()
    {
        var run = NewRun();
        var snapshot = run.ToSnapshot();

        var copy = ArenaRun.FromSnapshot(snapshot, id => id != "a");

        CollectionAssert.AreEqual(new[] { "b", "c" }, copy.Roster.Select(m => m.Id).ToList());
        CollectionAssert.AreEqual(new[] { "b", "c" }, copy.Team.Select(m => m.Id).ToList());
        Assert.Throws<SaveCorruptedException>(() => ArenaRun.FromSnapshot(snapshot, id => false));   // nothing usable left
    }

    [Test]
    public void Team_KeepsOneToThreeMonsters()
    {
        var run = NewRun();
        var extra = run.AddToRoster(new Recruit { Id = "d", Level = 2 });

        Assert.IsFalse(run.Team.Contains(extra));     // team was already full
        Assert.IsFalse(run.ToggleTeam(extra));        // no room for a 4th
        Assert.IsTrue(run.ToggleTeam(run.Team[0]));   // take one out
        Assert.IsTrue(run.ToggleTeam(extra));         // now it fits

        run.ToggleTeam(run.Team[0]);
        run.ToggleTeam(run.Team[0]);
        Assert.AreEqual(1, run.Team.Count);
        Assert.IsFalse(run.ToggleTeam(run.Team[0]));  // the last one stays
    }

    static readonly string[] Species = { "a", "b", "c", "d", "e", "f" };

    [Test]
    public void NewGame_HasThreeFreeSummons_OfOneMonsterEach()
    {
        var run = new ArenaRun(new string[0]);
        Assert.AreEqual(ArenaRun.FreeSummonCount, run.FreeSummonsLeft);
        Assert.IsTrue(run.CanSummon);

        for (int i = 0; i < ArenaRun.FreeSummonCount; i++)
        {
            var got = run.Summon(Species, new SystemRandom(1 + i));
            Assert.AreEqual(1, got.Count);
            Assert.GreaterOrEqual(got[0].Monster.Level, 1);
        }

        Assert.GreaterOrEqual(run.Roster.Count, 1);
        Assert.AreEqual(run.Roster.Count, run.Team.Count);
        Assert.AreEqual(0, run.Gold);
        Assert.IsTrue(run.FreeSummonUsed);
        Assert.IsFalse(run.CanSummon);                       // no gold yet
        Assert.AreEqual(0, run.Summon(Species, new SystemRandom(2)).Count);
    }

    [Test]
    public void LaterSummons_CostGold_AndAnOwnedSpeciesGivesExp()
    {
        var run = NewRun();                                  // a, b, c owned
        run.Gold = ArenaRun.SummonCost + 10;
        var a = run.Roster.First(m => m.Id == "a");
        int need = Leveling.ExpToNext(a.Level);
        var got = run.Summon(new[] { "a" }, new SystemRandom(3));

        Assert.AreEqual(10, run.Gold);
        Assert.AreEqual(3, run.Roster.Count);                // no second "a"
        Assert.IsFalse(got[0].New);
        Assert.AreEqual(need, got[0].Exp);
        Assert.AreEqual(2, a.Level);                         // a full level's worth
    }

    [Test]
    public void Hard_FallenMonsters_LeaveTheTeam_UntilSummonedAgain()
    {
        var run = NewRun();
        run.Difficulty = Difficulty.Hard;
        var a = run.Roster.First(m => m.Id == "a");
        run.MarkFallen(new[] { a });

        Assert.IsTrue(a.Dead);
        CollectionAssert.DoesNotContain(run.Team, a);
        Assert.IsFalse(run.ToggleTeam(a));

        var copy = ArenaRun.FromSnapshot(run.ToSnapshot());
        Assert.AreEqual(Difficulty.Hard, copy.Difficulty);
        Assert.IsTrue(copy.Roster.First(m => m.Id == "a").Dead);

        run.Gold = ArenaRun.SummonCost;
        var got = run.Summon(new[] { "a" }, new SystemRandom(1));
        Assert.IsTrue(got[0].Revived);
        Assert.IsFalse(a.Dead);
        CollectionAssert.Contains(run.Team, a);
    }

    [Test]
    public void Normal_FallenMonstersStay()
    {
        var run = NewRun();
        var a = run.Roster.First(m => m.Id == "a");
        run.MarkFallen(new[] { a });
        Assert.IsFalse(a.Dead);
        CollectionAssert.Contains(run.Team, a);
    }

    [Test]
    public void Easy_UnlocksEverything_AndTheDungeonLetsYouPickAnyNodeAhead()
    {
        var run = new ArenaRun(new string[0]) { Difficulty = Difficulty.Easy };
        run.UnlockAll(Species);
        Assert.AreEqual(Species.Distinct().Count(), run.Roster.Count);
        Assert.AreEqual(ArenaRun.TeamSize, run.Team.Count);

        var d = run.StartDungeon(Species, 5);
        Assert.IsTrue(d.FreeRoam);
        Assert.AreEqual(d.Map.Sum(f => f.Count), d.Choices().Count);
    }

    [Test]
    public void Snapshot_KeepsGold_AndANewGameBeforeItsSummon()
    {
        var fresh = new ArenaRun(new string[0]);
        var loaded = ArenaRun.FromSnapshot(UnityEngine.JsonUtility.FromJson<RunSnapshot>(UnityEngine.JsonUtility.ToJson(fresh.ToSnapshot())));
        Assert.IsNotNull(loaded);
        Assert.IsFalse(loaded.FreeSummonUsed);

        var run = NewRun();
        run.Gold = 321;
        var copy = ArenaRun.FromSnapshot(run.ToSnapshot());
        Assert.AreEqual(321, copy.Gold);
        Assert.IsTrue(copy.FreeSummonUsed);

        var old = run.ToSnapshot();
        old.version = 2;                                      // saves from before gold existed
        old.freeSummonUsed = false;
        old.freeSummonsLeft = -1;
        Assert.IsTrue(ArenaRun.FromSnapshot(old).FreeSummonUsed);
    }
}
