// EditMode tests for soul energy (Monster.Energy, SkillDef.Cost): start value, gain per round, the
// cap, spending, refusing skills it can't pay for, and the Rest fallback.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class EnergyTests
{
    static SkillDef Strike() => new SkillDef { Name = "Strike", Power = 10 };
    static SkillDef Storm() => new SkillDef { Name = "Storm", Power = 10, Target = TargetType.AllEnemies, Cost = 2 };
    static SkillDef Guard() => new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self };

    // Lots of HP so nobody faints while the rounds go by.
    static Monster Mon(string name, params SkillDef[] skills) => new Monster
    {
        Name = name, MaxHp = 1000, Atk = 10, Def = 10, Mag = 10, Res = 10, Spd = 10, Skills = skills.ToList(),
    };

    static List<ActionResult> Round(Battle b, params BattleAction[] actions) => b.ResolveRound(actions.ToList());
    static BattleAction Use(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    [Test]
    public void StartsWithStartEnergy_GainsOneARound_UpToTheCap()
    {
        var p = Mon("p", Strike());
        var e = Mon("e", Strike());
        var b = new Battle(new[] { p }, new[] { e }, 1);
        Assert.AreEqual(Monster.StartEnergy, p.Energy);

        Round(b, Use(p, p.Skills[0], e), Use(e, e.Skills[0], p));
        Assert.AreEqual(Monster.StartEnergy + Monster.EnergyPerRound, p.Energy);

        for (int i = 0; i < 10; i++) Round(b, Use(p, p.Skills[0], e), Use(e, e.Skills[0], p));
        Assert.AreEqual(Monster.MaxEnergy, p.Energy);
    }

    [Test]
    public void UsingASkill_SpendsItsCost()
    {
        var p = Mon("p", Strike(), Storm());
        var e = Mon("e", Strike());
        var b = new Battle(new[] { p }, new[] { e }, 1);
        Round(b, Use(p, p.Skills[0], e), Use(e, e.Skills[0], p));   // 1 -> 2
        Assert.AreEqual(2, p.Energy);

        Round(b, Use(p, p.Skills[1]), Use(e, e.Skills[0], p));       // pays 2, then +1
        Assert.AreEqual(1, p.Energy);
    }

    [Test]
    public void ASkillItCantPayFor_IsRefused_AndNothingChanges()
    {
        var p = Mon("p", Strike(), Storm());
        var e = Mon("e", Strike());
        var turn = new TurnManager(new Battle(new[] { p }, new[] { e }, 1));

        Assert.Throws<InvalidActionException>(() => turn.Choose(p.Skills[1]));   // costs 2, has 1
        Assert.AreEqual(TurnPhase.Choosing, turn.Phase);
        Assert.AreEqual(Monster.StartEnergy, p.Energy);
        Assert.Throws<InvalidActionException>(() => turn.Battle.Validate(Use(p, p.Skills[1])));
    }

    [Test]
    public void Guarding_BringsBackExtraEnergy()
    {
        var p = Mon("p", Guard());
        var e = Mon("e", Strike());
        var b = new Battle(new[] { p }, new[] { e }, 1);
        Round(b, Use(p, p.Skills[0]), Use(e, e.Skills[0], p));
        Assert.AreEqual(Monster.StartEnergy + Monster.EnergyPerRound + Monster.GuardEnergy, p.Energy);
    }

    [Test]
    public void WithNothingAffordable_OnlyRestIsUsable_AndRestIsAllowed()
    {
        var p = Mon("p", Storm());
        var e = Mon("e", Strike());
        var turn = new TurnManager(new Battle(new[] { p }, new[] { e }, 1));

        CollectionAssert.AreEqual(new[] { Monster.Rest }, p.Usable);
        turn.Choose(Monster.Rest);
        turn.Resolve();
        Assert.AreEqual(Monster.StartEnergy + Monster.EnergyPerRound + Monster.GuardEnergy, p.Energy);
        CollectionAssert.AreEqual(p.Skills, p.Usable);   // 3 energy now: the storm is affordable
    }

    [Test]
    public void TheAI_NeverPicksASkillItCantPayFor()
    {
        var p = Mon("p", Strike());
        var e = Mon("e", Storm(), Strike(), Storm());
        var b = new Battle(new[] { p }, new[] { e }, 7);
        for (int i = 0; i < 20; i++)
            Assert.AreSame(e.Skills[1], new RandomAI().Choose(b, e).Skill);   // only Strike is affordable at 1
    }

    [Test]
    public void CostOutsideZeroToMax_IsRefused()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new SkillDef { Cost = -1 });
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new SkillDef { Cost = Monster.MaxEnergy + 1 });
    }
}
