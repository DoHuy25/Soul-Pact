// EditMode tests for the dungeon mode: map shape, node rules, HP carry-over, relics, rewards, saving.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DungeonTests
{
    static readonly string[] Species = { "a", "b", "c", "d" };

    static ArenaRun NewArena() => new ArenaRun(new[] { "a", "b", "c" });

    static DungeonRun NewDungeon(int seed = 1) => NewArena().StartDungeon(Species, seed);

    // Wins the current fight, keeping everyone's HP as it is.
    static void Win(DungeonRun d) => d.FinishFight(true, d.Party.Select(p => p.Hp).ToList());

    [Test]
    public void Map_HasBossAtTheEnd_AndEveryNodeIsReachable()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var d = NewDungeon(seed);
            Assert.AreEqual(DungeonRun.Floors, d.Map.Count);
            Assert.AreEqual(1, d.Map[DungeonRun.Floors - 1].Count);
            Assert.AreEqual(NodeKind.Boss, d.Boss.Kind);
            Assert.IsTrue(d.Map[0].All(n => n.Kind == NodeKind.Battle));
            for (int f = 0; f + 1 < d.Map.Count; f++)
            {
                Assert.IsTrue(d.Map[f].All(n => n.Next.Count > 0), $"seed {seed} floor {f}: dead end");
                for (int j = 0; j < d.Map[f + 1].Count; j++)
                    Assert.IsTrue(d.Map[f].Any(n => n.Next.Contains(j)), $"seed {seed} floor {f + 1} node {j} unreachable");
            }
        }
    }

    [Test]
    public void Fights_HaveEnemiesScaledFromTheParty()
    {
        var d = NewDungeon();
        Assert.AreEqual(1, d.Level);
        foreach (var n in d.Map[0]) Assert.AreEqual(2, n.Enemies.Count);
        Assert.AreEqual(3, d.Boss.Enemies.Count);
        Assert.AreEqual(1 + DungeonRun.BossLeadLevels, d.Boss.Enemies.Max(e => e.Level));
        Assert.AreEqual(DungeonRun.NormalStats, d.Map[0][0].Enemies[0].StatPercent);
    }

    [Test]
    public void Choices_FollowTheLinks_AndWaitForTheFight()
    {
        var d = NewDungeon();
        var start = d.Map[0][0];
        Assert.IsTrue(d.Enter(start));
        Assert.AreEqual(0, d.Choices().Count);          // fight not played yet
        Win(d);
        var next = d.Choices();
        CollectionAssert.AreEquivalent(start.Next.Select(i => d.Map[1][i]).ToList(), next);
        Assert.IsFalse(d.Enter(d.Map[2][0]));            // can't skip a floor
    }

    [Test]
    public void Hp_CarriesOver_AndRestHealsAndRevives()
    {
        var d = NewDungeon();
        d.Enter(d.Map[0][0]);
        d.FinishFight(true, new List<double> { 0.3, 0.0, 1.0 });
        Assert.AreEqual(0.3, d.Party[0].Hp, 1e-9);
        Assert.IsTrue(d.Party[1].Fainted);
        Assert.AreEqual(2, d.AliveCount);

        // jump straight to a rest node for the test
        d.Current = d.Map[DungeonRun.Floors - 3][0];
        d.Current.next.Clear();
        d.Current.next.Add(0);                           // floor 7, node 0 is the rest
        Assert.IsTrue(d.Enter(d.Map[DungeonRun.Floors - 2][0]));
        Assert.AreEqual(0.9, d.Party[0].Hp, 1e-9);
        Assert.AreEqual(DungeonRun.RestHeal, d.Party[1].Hp, 1e-9);
        Assert.AreEqual(1.0, d.Party[2].Hp, 1e-9);
        Assert.IsTrue(d.Resolved);
    }

    [Test]
    public void Treasure_OffersUnownedRelics_AndTheyAddUp()
    {
        var d = NewDungeon();
        d.relicIds.Add("fang");
        d.Current = d.Map[DungeonRun.Floors - 3][0];
        d.Current.next.Clear();
        d.Current.next.Add(1);                           // floor 7, node 1 is the treasure
        Assert.IsTrue(d.Enter(d.Map[DungeonRun.Floors - 2][1]));
        Assert.AreEqual(DungeonRun.TreasureOffers, d.Offers.Count);
        Assert.IsFalse(d.Offers.Contains("fang"));
        Assert.IsFalse(d.Resolved);

        Assert.IsFalse(d.TakeRelic("fang"));
        Assert.IsTrue(d.TakeRelic(d.Offers[0]));
        Assert.IsTrue(d.Resolved);
        Assert.AreEqual(2, d.RelicIds.Count);

        d.relicIds.Clear();
        d.relicIds.AddRange(new[] { "fang", "crown" });
        var bonus = d.TeamBonus();
        Assert.AreEqual(20, bonus.Atk);
        Assert.AreEqual(5, bonus.Hp);
        Assert.AreEqual(115, StatBonus.Apply(100, 15));
    }

    [Test]
    public void Loss_EndsTheRun_ButBankedExpAndGoldArePaid()
    {
        var arena = NewArena();
        var d = arena.StartDungeon(Species, 3);
        d.Enter(d.Map[0][0]);
        Win(d);
        int banked = d.BankedExp;
        Assert.AreEqual(Leveling.WinExp(1), banked);
        Assert.AreEqual(DungeonRun.FightGold(NodeKind.Battle, 0), d.BankedGold);
        int gold = d.BankedGold;

        d.Enter(d.Choices()[0]);
        if (d.Current.IsFight) d.FinishFight(false, new List<double> { 0, 0, 0 });
        else d.Abandon();
        Assert.IsTrue(d.Over);
        Assert.AreEqual(0, d.Choices().Count);

        var gains = arena.EndDungeon();
        Assert.IsNull(arena.Dungeon);
        Assert.AreEqual(3, gains.Count);
        Assert.IsTrue(gains.All(g => g.Amount == banked));
        Assert.AreEqual(gold, arena.Gold);                   // gold is paid like EXP
        Assert.AreEqual(0, arena.DungeonClears);
    }

    [Test]
    public void Boss_ClearsTheRun_AndAHighLevelRecruitJoins()
    {
        var arena = NewArena();
        var d = arena.StartDungeon(new[] { "x", "y" }, 4);   // species the player doesn't own yet
        d.Current = d.Map[DungeonRun.Floors - 2][0];
        d.Resolved = true;
        Assert.IsTrue(d.Enter(d.Boss));
        var result = d.FinishFight(true, new List<double> { 1, 1, 1 });

        Assert.IsTrue(result.Cleared);
        Assert.IsTrue(d.Over && d.Cleared);
        Assert.AreEqual(DungeonRun.FightExp(NodeKind.Boss, 1), result.Exp);
        Assert.AreEqual(1 + DungeonRun.BossLeadLevels, d.Recruits[0].Level);   // best one first

        var pick = d.Recruits[0];
        arena.EndDungeon(pick);
        Assert.AreEqual(4, arena.Roster.Count);
        Assert.AreEqual(pick.Level, arena.Roster.Last().Level);
        Assert.AreEqual(1, arena.DungeonClears);
    }

    [Test]
    public void Elite_GivesARelic()
    {
        var d = NewDungeon();
        var elite = new DungeonNode { Floor = 1, Index = 0, Kind = NodeKind.Elite };
        elite.enemies.Add(new DungeonEnemy { Id = "a" });
        d.map[1].Insert(0, elite);
        d.Map[0][0].next.Clear();
        d.Map[0][0].next.Add(0);
        d.Enter(d.Map[0][0]);
        Win(d);
        Assert.IsTrue(d.Enter(elite));
        var result = d.FinishFight(true, new List<double> { 1, 1, 1 });
        Assert.IsNotNull(result.Relic);
        Assert.AreEqual(1, d.RelicIds.Count);
        Assert.AreEqual(DungeonRun.FightExp(NodeKind.Elite, 1), result.Exp);
    }

    [Test]
    public void Snapshot_RoundTripsTheDungeon()
    {
        var arena = NewArena();
        var d = arena.StartDungeon(Species, 7);
        d.Enter(d.Map[0][0]);
        d.FinishFight(true, new List<double> { 0.5, 0.0, 1.0 });
        d.relicIds.Add("orb");

        var json = UnityEngine.JsonUtility.ToJson(arena.ToSnapshot());
        var loaded = ArenaRun.FromSnapshot(UnityEngine.JsonUtility.FromJson<RunSnapshot>(json));
        var l = loaded.Dungeon;

        Assert.IsNotNull(l);
        Assert.AreEqual(d.Map.Count, l.Map.Count);
        Assert.AreEqual(d.Map[3].Count, l.Map[3].Count);
        Assert.AreEqual(d.Map[3][0].Kind, l.Map[3][0].Kind);
        CollectionAssert.AreEqual(d.Map[2][0].Next, l.Map[2][0].Next);
        Assert.AreEqual(0, l.Current.Floor);
        Assert.AreEqual(1, l.Path.Count);
        Assert.AreSame(l.Current, l.Path[0]);
        Assert.AreEqual(0.5, l.Party[0].Hp, 1e-6);
        Assert.IsTrue(l.Party[1].Fainted);
        Assert.AreSame(loaded.Roster[0], l.Party[0].Monster);
        CollectionAssert.AreEqual(new[] { "orb" }, l.RelicIds);
        Assert.AreEqual(d.BankedExp, l.BankedExp);
        CollectionAssert.AreEquivalent(d.Choices().Select(n => n.Index), l.Choices().Select(n => n.Index));
    }

    [Test]
    public void Snapshot_WithoutDungeon_LoadsNone()
    {
        var json = UnityEngine.JsonUtility.ToJson(NewArena().ToSnapshot());
        Assert.IsNull(ArenaRun.FromSnapshot(UnityEngine.JsonUtility.FromJson<RunSnapshot>(json)).Dungeon);
    }
}
