// EditMode integration tests for saving in the middle of a fight: Battle -> BattleSnapshot ->
// RunSnapshot -> JSON and back.
using System.Linq;
using NUnit.Framework;

public class BattleSaveTests
{
    static SkillDef Hit() => new SkillDef { Name = "Hit", Power = 60 };
    static SkillDef Skill(StatusType s, TargetType target) =>
        new SkillDef { Name = s.ToString(), Kind = SkillKind.Stat, Stat = StatType.Atk, Stages = 1, Target = target, Status = s, Turns = 3 };
    static SkillDef Taunt() => new SkillDef { Name = "Taunt", Kind = SkillKind.Taunt, Target = TargetType.Self };

    static Monster Mon(string name, params SkillDef[] skills) => new Monster
    {
        Name = name, MaxHp = 500, Atk = 50, Def = 50, Mag = 50, Res = 50, Spd = 20, Skills = skills.ToList(),
    };

    static Battle NewBattle() => new Battle(
        new[] { Mon("p1", Skill(StatusType.Shield, TargetType.Self)), Mon("p2", Taunt()) },
        new[] { Mon("e1", Hit()), Mon("e2", Skill(StatusType.Burn, TargetType.AllEnemies)) }, 7);

    // One round, so that every kind of state is there: HP lost, energy, taunt, stages, shield, burn.
    static Battle AfterOneRound()
    {
        var b = NewBattle();
        Monster p1 = b.Teams[0][0], p2 = b.Teams[0][1], e1 = b.Teams[1][0], e2 = b.Teams[1][1];
        b.ResolveRound(new[]
        {
            new BattleAction { Actor = p1, Skill = p1.Skills[0] }, new BattleAction { Actor = p2, Skill = p2.Skills[0] },
            new BattleAction { Actor = e1, Skill = e1.Skills[0], Target = p2 }, new BattleAction { Actor = e2, Skill = e2.Skills[0] },
        }.ToList());
        return b;
    }

    static string Describe(Battle b) => b.Round + " | " + string.Join(" | ", b.Teams.SelectMany(t => t).Select(m =>
        $"{m.Name} hp{m.Hp} en{m.Energy} taunt{m.Taunt} sh{m.Shield} atk{m.Stage(StatType.Atk)} "
        + string.Join(",", m.Statuses.OrderBy(s => s.Key).Select(s => $"{s.Key}:{s.Value}"))));

    static RunSnapshot ThroughJson(RunSnapshot s) =>
        UnityEngine.JsonUtility.FromJson<RunSnapshot>(UnityEngine.JsonUtility.ToJson(s));

    static ArenaRun RunWithMatch()
    {
        var run = new ArenaRun(new[] { "a" });
        run.NextMatch(new[] { "x" }, new SystemRandom(1));
        return run;
    }

    [Test]
    public void FightInProgress_ComesBackTheSame_ThroughTheSaveFile()
    {
        var before = AfterOneRound();
        StringAssert.Contains("Burn", Describe(before));     // the round left something to save
        StringAssert.Contains("Shield", Describe(before));
        var run = RunWithMatch();
        run.KeepBattle(before.ToSnapshot());

        var loaded = ArenaRun.FromSnapshot(ThroughJson(run.ToSnapshot()));
        var after = NewBattle();

        Assert.IsTrue(after.Restore(loaded.SavedBattle));
        Assert.AreEqual(Describe(before), Describe(after));
    }

    [Test]
    public void Restore_RefusesAnotherTeam_AndChangesNothing()
    {
        var saved = AfterOneRound().ToSnapshot();
        var other = new Battle(new[] { Mon("someone", Hit()), Mon("p2", Hit()) }, new[] { Mon("e1", Hit()), Mon("e2", Hit()) }, 1);
        string before = Describe(other);

        Assert.IsFalse(other.Restore(saved));
        Assert.IsFalse(other.Restore(null));
        Assert.AreEqual(before, Describe(other));
    }

    [Test]
    public void Restore_ClampsAnEditedFile()
    {
        var saved = NewBattle().ToSnapshot();
        var p1 = saved.players[0];
        p1.hp = 99999; p1.energy = 99; p1.taunt = -4; p1.stages = new[] { 50 };
        p1.statuses.Add(new SavedStatus { type = 77, turns = 2 });
        p1.statuses.Add(new SavedStatus { type = (int)StatusType.Burn, turns = 400 });
        saved.round = 9999;
        var b = NewBattle();

        Assert.IsTrue(b.Restore(saved));

        var m = b.Teams[0][0];
        Assert.AreEqual(500, m.Hp);
        Assert.AreEqual(Monster.MaxEnergy, m.Energy);
        Assert.AreEqual(0, m.Taunt);
        Assert.AreEqual(Monster.MaxStage, m.Stage(StatType.Atk));
        Assert.AreEqual(Monster.MaxStatusTurns, m.Statuses.Single().Value);
        Assert.AreEqual(-1, b.Winner);
    }

    [Test]
    public void SavedFight_IsForgotten_WhenTheMatchIsOver_OrItsMatchIsGone()
    {
        var run = RunWithMatch();
        run.KeepBattle(AfterOneRound().ToSnapshot());
        var snapshot = ThroughJson(run.ToSnapshot());
        snapshot.match = null;
        Assert.IsNull(ArenaRun.FromSnapshot(snapshot).SavedBattle);

        run.FinishRanked(false);
        Assert.IsNull(run.SavedBattle);
        Assert.IsNull(ArenaRun.FromSnapshot(ThroughJson(run.ToSnapshot())).SavedBattle);
    }
}
