// EditMode tests for timed states (StatusType): Burn/Poison/Regen ticks and how long they last,
// Shield soaking damage, Stun losing an action, Cleanse, and no stacking.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class StatusTests
{
    static SkillDef Guard() => new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self };
    static SkillDef Rider(StatusType s, int turns, TargetType target = TargetType.OneEnemy) =>
        new SkillDef { Name = s.ToString(), Kind = SkillKind.Stat, Stat = StatType.Spd, Stages = 0, Target = target, Status = s, Turns = turns };

    static Monster Mon(string name, params SkillDef[] skills) => new Monster
    {
        Name = name, MaxHp = 1000, Atk = 10, Def = 10, Mag = 10, Res = 10, Spd = 10, Skills = skills.ToList(),
    };

    static List<ActionResult> Round(Battle b, params BattleAction[] actions) => b.ResolveRound(actions.ToList());
    static BattleAction Use(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    [Test]
    public void Burn_TakesItsPercentEveryRound_ForItsTurns_ThenEnds()
    {
        var p = Mon("p", Rider(StatusType.Burn, 2), Guard());
        var e = Mon("e", Guard());
        var b = new Battle(new[] { p }, new[] { e }, 1);

        Round(b, Use(p, p.Skills[0], e), Use(e, e.Skills[0]));
        Assert.AreEqual(1000 - 80, e.Hp);
        Assert.AreEqual(StatusType.Burn, b.StatusTicks.Single().Status);

        Round(b, Use(p, p.Skills[1]), Use(e, e.Skills[0]));
        Assert.AreEqual(1000 - 160, e.Hp);
        Assert.IsFalse(e.Has(StatusType.Burn));

        Round(b, Use(p, p.Skills[1]), Use(e, e.Skills[0]));
        Assert.AreEqual(1000 - 160, e.Hp);
        Assert.IsEmpty(b.StatusTicks);
    }

    [Test]
    public void Shield_SoaksDamage_BeforeHp()
    {
        var m = Mon("m");
        m.Hp = 1000;
        m.AddStatus(StatusType.Shield, 2);
        Assert.AreEqual(250, m.Shield);

        Assert.AreEqual(0, m.TakeDamage(200));
        Assert.AreEqual(1000, m.Hp);
        Assert.AreEqual(100, m.TakeDamage(150));   // 50 soaked, the shield breaks
        Assert.AreEqual(900, m.Hp);
        Assert.IsFalse(m.Has(StatusType.Shield));
    }

    [Test]
    public void Stun_LosesTheNextAction_WithoutSpendingEnergy()
    {
        var strike = new SkillDef { Name = "Strike", Power = 10 };
        var p = Mon("p", Rider(StatusType.Stun, 1), Guard());
        var e = Mon("e", strike);
        p.Spd = 20;   // acts first, so the stun lands before e's action
        var b = new Battle(new[] { p }, new[] { e }, 1);

        var results = Round(b, Use(p, p.Skills[0], e), Use(e, strike, p));
        Assert.IsTrue(results.Single(r => r.Actor == e).Stunned);
        Assert.AreEqual(1000, p.Hp);
        Assert.IsFalse(e.Has(StatusType.Stun));

        results = Round(b, Use(p, p.Skills[1]), Use(e, strike, p));   // only one action lost
        Assert.IsFalse(results.Single(r => r.Actor == e).Stunned);
        Assert.Less(p.Hp, 1000);
    }

    [Test]
    public void Cleanse_RemovesHarmfulStates_KeepsTheRest()
    {
        var m = Mon("m");
        m.Hp = 1000;
        m.AddStatus(StatusType.Burn, 3);
        m.AddStatus(StatusType.Poison, 3);
        m.AddStatus(StatusType.Stun, 1);
        m.AddStatus(StatusType.Regen, 3);
        m.AddStatus(StatusType.Cleanse, 1);
        CollectionAssert.AreEquivalent(new[] { StatusType.Regen }, m.Statuses.Keys);
    }

    [Test]
    public void AddingAStateAgain_KeepsTheLongerDuration_AndRegenHeals()
    {
        var p = Mon("p", Guard());
        var e = Mon("e", Guard());
        var b = new Battle(new[] { p }, new[] { e }, 1);
        p.Hp = 500;
        p.AddStatus(StatusType.Regen, 1);
        p.AddStatus(StatusType.Regen, 3);
        p.AddStatus(StatusType.Regen, 2);
        Assert.AreEqual(3, p.Statuses[StatusType.Regen]);

        Round(b, Use(p, Guard()), Use(e, e.Skills[0]));
        Assert.AreEqual(580, p.Hp);
    }

    [Test]
    public void BadStatusValues_AreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Turns = Monster.MaxStatusTurns + 1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Status = (StatusType)99 });
        Assert.Throws<ArgumentOutOfRangeException>(() => Mon("m").AddStatus(StatusType.None, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Mon("m").AddStatus(StatusType.Burn, 0));
    }
}
