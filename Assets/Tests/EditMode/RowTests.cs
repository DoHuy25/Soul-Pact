// EditMode tests for the formation rule: the first two monsters of a team stand in front, the third
// behind; plain weapon hits (physical, one enemy) can't reach the back row while the front stands.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class RowTests
{
    static readonly SkillDef Slash = new SkillDef { Name = "Slash", Power = 30 };
    static readonly SkillDef Bolt = new SkillDef { Name = "Bolt", Power = 30, Magic = true };

    static Monster Mon(string name) => new Monster
    {
        Name = name, MaxHp = 1000, Atk = 10, Def = 10, Mag = 10, Res = 10, Spd = 10, Skills = new List<SkillDef> { Slash, Bolt },
    };

    [Test]
    public void ThirdMonster_StandsInTheBackRow()
    {
        var p = Mon("p"); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        new Battle(new[] { p }, new[] { f1, f2, back }, 1);
        Assert.IsFalse(p.BackRow);
        Assert.IsFalse(f1.BackRow);
        Assert.IsFalse(f2.BackRow);
        Assert.IsTrue(back.BackRow);
    }

    [Test]
    public void WeaponHits_ReachOnlyTheFrontRow_MagicReachesEveryone()
    {
        var p = Mon("p"); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        var b = new Battle(new[] { p }, new[] { f1, f2, back }, 1);

        CollectionAssert.AreEquivalent(new[] { f1, f2 }, b.ValidTargets(p, Slash));
        CollectionAssert.AreEquivalent(new[] { f1, f2, back }, b.ValidTargets(p, Bolt));
        Assert.Throws<InvalidActionException>(() => new TurnManager(b).Choose(Slash, back));
    }

    [Test]
    public void BackRow_OpensUp_WhenTheFrontRowFalls()
    {
        var p = Mon("p"); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        var b = new Battle(new[] { p }, new[] { f1, f2, back }, 1);
        f1.Hp = 0;
        CollectionAssert.AreEquivalent(new[] { f2 }, b.ValidTargets(p, Slash));
        f2.Hp = 0;
        CollectionAssert.AreEquivalent(new[] { back }, b.ValidTargets(p, Slash));
    }

    [Test]
    public void ATauntingBackRowMonster_DoesNotPullWeaponHitsPastTheFront()
    {
        var p = Mon("p"); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        var b = new Battle(new[] { p }, new[] { f1, f2, back }, 1);
        back.StartTaunt();
        CollectionAssert.AreEquivalent(new[] { f1, f2 }, b.ValidTargets(p, Slash));
        CollectionAssert.AreEqual(new[] { back }, b.ValidTargets(p, Bolt));
    }

    [Test]
    public void AWeaponHitAimedAtTheBack_IsRetargetedToTheFront()
    {
        var p = Mon("p"); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        var b = new Battle(new[] { p }, new[] { f1, f2, back }, 1);
        var r = b.ResolveRound(new List<BattleAction> { new BattleAction { Actor = p, Skill = Slash, Target = back } });
        Assert.IsFalse(r[0].Hits[0].Target.BackRow);
        Assert.AreEqual(back.MaxHp, back.Hp);
    }
}
