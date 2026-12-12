// EditMode tests for the balance data (Balance.cs, StreamingAssets/balance.json) and the
// difficulty curve of the enemy AI: smarter with the rank, and by dungeon node kind.
using System;
using NUnit.Framework;

public class BalanceTests
{
    [TearDown]
    public void RestoreDefaults() => Balance.Reset();

    // ---------- AI difficulty curve ----------

    [Test]
    public void RankedAi_GetsSmarterWithTheTier()
    {
        Assert.AreEqual(BattleAIs.RandomId, Ranks.EnemyAi(0));        // Đồng III
        Assert.AreEqual(BattleAIs.RandomId, Ranks.EnemyAi(299));      // Đồng I, last RP
        Assert.AreEqual(BattleAIs.AggressiveId, Ranks.EnemyAi(300));  // Bạc III
        Assert.AreEqual(BattleAIs.TacticalId, Ranks.EnemyAi(900));    // Bạch Kim III
        Assert.AreEqual(BattleAIs.TacticalId, Ranks.EnemyAi(Ranks.TopPoints + 500));   // past the table: last entry
    }

    [Test]
    public void Opponent_BringsTheAiOfItsRank_AndTheSaveKeepsIt()
    {
        var run = new ArenaRun(new[] { "a", "b", "c" }) { RankPoints = 900 };
        var match = run.NextMatch(new[] { "x", "y", "z" }, new SystemRandom(3));
        Assert.AreEqual(BattleAIs.TacticalId, match.Ai);

        var copy = ArenaRun.FromSnapshot(run.ToSnapshot());

        Assert.AreEqual(BattleAIs.TacticalId, copy.Match.Ai);
    }

    [Test]
    public void OldSave_WithoutAi_GetsTheAiOfItsRank()
    {
        var run = new ArenaRun(new[] { "a", "b", "c" }) { RankPoints = 400 };
        run.NextMatch(new[] { "x", "y", "z" }, new SystemRandom(3));
        var snapshot = run.ToSnapshot();
        snapshot.match.ai = "";

        Assert.AreEqual(BattleAIs.AggressiveId, ArenaRun.FromSnapshot(snapshot).Match.Ai);
    }

    [Test]
    public void DungeonAi_DependsOnTheNodeKind()
    {
        Assert.AreEqual(BattleAIs.RandomId, new DungeonNode { Kind = NodeKind.Battle }.Ai);
        Assert.AreEqual(BattleAIs.AggressiveId, new DungeonNode { Kind = NodeKind.Elite }.Ai);
        Assert.AreEqual(BattleAIs.TacticalId, new DungeonNode { Kind = NodeKind.Boss }.Ai);
    }

    [Test]
    public void EveryAiInTheDefaults_IsARealBehaviour()
    {
        var c = new BalanceConfig();
        foreach (var id in c.aiByTier) Assert.IsTrue(BattleAIs.Exists(id), id);
        Assert.IsTrue(BattleAIs.Exists(c.battleAi) && BattleAIs.Exists(c.eliteAi) && BattleAIs.Exists(c.bossAi));
    }

    // ---------- Tuning without recompiling ----------

    [Test]
    public void ChangingTheData_ChangesTheRules()
    {
        Balance.Use(new BalanceConfig { lossPoints = 50, pointsPerSurvivor = 25, aiByTier = new[] { "tactical" } });
        var run = new ArenaRun(new[] { "a", "b", "c" }) { RankPoints = 450 };   // Bạc III, 150 above the floor

        run.Match = new ArenaMatch { Name = "Rival" };
        run.Match.AddMember(new Recruit { Id = "x", Level = 1 });
        run.FinishRanked(false);

        Assert.AreEqual(400, run.RankPoints);
        Assert.AreEqual(75, Ranks.WinGain(3));
        Assert.AreEqual(BattleAIs.TacticalId, Ranks.EnemyAi(0));
    }

    [Test]
    public void DungeonNumbers_ComeFromTheData()
    {
        Balance.Use(new BalanceConfig { bossGold = 999, eliteExpPercent = 300 });

        Assert.AreEqual(999, DungeonRun.FightGold(NodeKind.Boss, 8));
        Assert.AreEqual(Leveling.WinExp(2) * 3, DungeonRun.FightExp(NodeKind.Elite, 2));
    }

    [Test]
    public void BadValues_AreRejected_AndTheOldConfigStays()
    {
        Balance.Use(new BalanceConfig { lossPoints = 30 });

        var e = Assert.Throws<InvalidBalanceException>(() => Balance.Use(new BalanceConfig { restHeal = 2.0 }));
        Assert.AreEqual("restHeal", e.Field);
        Assert.Throws<InvalidBalanceException>(() => Balance.Use(new BalanceConfig { aiByTier = new string[0] }));
        Assert.Throws<InvalidBalanceException>(() => Balance.Use(new BalanceConfig { battleWeight = 0, treasureWeight = 0 }));
        Assert.Throws<ArgumentNullException>(() => Balance.Use(null));
        Assert.AreEqual(30, Balance.Config.lossPoints);
    }

    [Test]
    public void AiForTier_ClampsToTheTable()
    {
        var c = new BalanceConfig { aiByTier = new[] { "random", "tactical" } };

        Assert.AreEqual("random", c.AiForTier(-1));
        Assert.AreEqual("tactical", c.AiForTier(1));
        Assert.AreEqual("tactical", c.AiForTier(10));
    }
}
