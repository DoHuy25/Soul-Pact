// EditMode tests for the Pact (Khế Ước): the gauge fills when a team is hit (faster while behind),
// the Pact skill is refused until it is full, works once a battle, one monster per round, and the
// enemy spends a full gauge by itself.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class PactTests
{
    static readonly SkillDef Hit = new SkillDef { Name = "Hit", Power = 10 };
    static readonly SkillDef Guard = new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self };

    static Monster Mon(string name, Element e = Element.None)
    {
        var m = new Monster { Name = name, MaxHp = 1000, Atk = 10, Def = 10, Mag = 10, Res = 10, Spd = 10, Element = e,
                              Skills = new List<SkillDef> { Hit, Guard } };
        m.PactSkill = PactSkills.For(e, false);
        return m;
    }

    static BattleAction Use(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    [Test]
    public void BeingHit_FillsTheGauge_FasterWhileBehind()
    {
        var p = Mon("p"); var e = Mon("e");
        var b = new Battle(new[] { p }, new[] { e }, 1);
        b.ResolveRound(new List<BattleAction> { Use(e, Hit, p), Use(p, Guard) });
        Assert.AreEqual(Battle.PactPerHit + Battle.PactUnderdogBonus, b.Pact(0));   // p is behind once hit
        Assert.AreEqual(0, b.Pact(1));
    }

    [Test]
    public void ThePact_IsRefusedUntilFull_ThenWorksOnce()
    {
        var p = Mon("p", Element.Fire); var e = Mon("e");
        var b = new Battle(new[] { p }, new[] { e }, 1);
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Use(p, p.PactSkill) }));

        while (!b.CanPact(0)) b.ResolveRound(new List<BattleAction> { Use(e, Hit, p) });
        int before = e.Hp;
        b.ResolveRound(new List<BattleAction> { Use(p, p.PactSkill) });
        Assert.Less(e.Hp, before);
        Assert.IsTrue(e.Has(StatusType.Burn));
        Assert.IsTrue(b.PactUsed(0));
        Assert.AreEqual(0, b.Pact(0));

        b.ResolveRound(new List<BattleAction> { Use(e, Hit, p) });   // no refill after use
        Assert.AreEqual(0, b.Pact(0));
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Use(p, p.PactSkill) }));
    }

    [Test]
    public void OnlyOneMonsterOfATeam_CanUseThePactInARound()
    {
        var p1 = Mon("p1"); var p2 = Mon("p2"); var e = Mon("e");
        var b = new Battle(new[] { p1, p2 }, new[] { e }, 1);
        while (!b.CanPact(0)) b.ResolveRound(new List<BattleAction> { Use(e, Hit, p1) });

        var turn = new TurnManager(b);
        Assert.IsTrue(turn.CanPactNow);
        turn.Choose(p1.PactSkill);
        Assert.IsFalse(turn.CanPactNow);
        Assert.Throws<InvalidActionException>(() => turn.Choose(p2.PactSkill));
    }

    [Test]
    public void TheEnemy_SpendsAFullGauge_ByItself()
    {
        var p = Mon("p"); var e = Mon("e", Element.Lightning);
        var b = new Battle(new[] { p }, new[] { e }, 1);
        while (!b.CanPact(1)) b.ResolveRound(new List<BattleAction> { Use(p, Hit, e) });

        var turn = new TurnManager(b);
        turn.Choose(Guard);
        turn.Resolve();
        Assert.IsTrue(turn.Order.Any(a => a.Actor == e && a.Skill == e.PactSkill));
        Assert.IsTrue(b.PactUsed(1));
    }

    [Test]
    public void EveryElement_HasAPactSkill()
    {
        foreach (Element el in System.Enum.GetValues(typeof(Element)))
        {
            var s = PactSkills.For(el, true);
            StringAssert.StartsWith("Khế Ước", s.Name);
            Assert.IsFalse(s.NeedsTarget);
            Assert.AreEqual(0, s.Cost);
        }
    }
}
