// EditMode tests for the formation rule: the first two monsters of a team stand in front, the third
// behind; a single-target skill on the enemy reaches the back row while the front stands only if the
// attacker is a ranged monster or the skill is a ranged one (physical or magic does not matter).
using System.Collections.Generic;
using NUnit.Framework;

public class RowTests
{
    static readonly SkillDef Slash = new SkillDef { Name = "Slash", Power = 30 };
    static readonly SkillDef Spell = new SkillDef { Name = "Spell", Power = 30, Magic = true };
    static readonly SkillDef Arrow = new SkillDef { Name = "Arrow", Power = 30, Ranged = true };
    static readonly SkillDef Sweep = new SkillDef { Name = "Sweep", Power = 30, Target = TargetType.AllEnemies };

    static Monster Mon(string name, bool ranged = false) => new Monster
    {
        Name = name, MaxHp = 1000, Atk = 10, Def = 10, Mag = 10, Res = 10, Spd = 10, Ranged = ranged,
        Skills = new List<SkillDef> { Slash, Spell, Arrow, Sweep },
    };

    static (Battle b, Monster p, Monster f1, Monster f2, Monster back) Setup(bool rangedAttacker = false)
    {
        var p = Mon("p", rangedAttacker); var f1 = Mon("f1"); var f2 = Mon("f2"); var back = Mon("back");
        return (new Battle(new[] { p }, new[] { f1, f2, back }, 1), p, f1, f2, back);
    }

    [Test]
    public void ThirdMonster_StandsInTheBackRow()
    {
        var (_, p, f1, f2, back) = Setup();
        Assert.IsFalse(p.BackRow);
        Assert.IsFalse(f1.BackRow);
        Assert.IsFalse(f2.BackRow);
        Assert.IsTrue(back.BackRow);
    }

    [Test]
    public void AMeleeMonster_ReachesOnlyTheFrontRow_WithPhysicalAndMagicSkillsAlike()
    {
        var (b, p, f1, f2, back) = Setup();
        CollectionAssert.AreEquivalent(new[] { f1, f2 }, b.ValidTargets(p, Slash));
        CollectionAssert.AreEquivalent(new[] { f1, f2 }, b.ValidTargets(p, Spell));
        Assert.Throws<InvalidActionException>(() => new TurnManager(b).Choose(Slash, back));
    }

    [Test]
    public void ARangedSkill_OrARangedMonster_ReachesTheBackRow()
    {
        var (b, p, f1, f2, back) = Setup();
        CollectionAssert.AreEquivalent(new[] { f1, f2, back }, b.ValidTargets(p, Arrow));

        var (b2, archer, g1, g2, gBack) = Setup(rangedAttacker: true);
        CollectionAssert.AreEquivalent(new[] { g1, g2, gBack }, b2.ValidTargets(archer, Slash));
    }

    [Test]
    public void AreaSkills_HitEveryone()
    {
        var (b, p, f1, f2, back) = Setup();
        CollectionAssert.AreEquivalent(new[] { f1, f2, back }, b.ValidTargets(p, Sweep));
    }

    [Test]
    public void BackRow_OpensUp_WhenTheFrontRowFalls()
    {
        var (b, p, f1, f2, back) = Setup();
        f1.Hp = 0;
        CollectionAssert.AreEquivalent(new[] { f2 }, b.ValidTargets(p, Slash));
        f2.Hp = 0;
        CollectionAssert.AreEquivalent(new[] { back }, b.ValidTargets(p, Slash));
    }

    [Test]
    public void ATauntingBackRowMonster_PullsOnlyAttacksThatReachIt()
    {
        var (b, p, f1, f2, back) = Setup();
        back.StartTaunt();
        CollectionAssert.AreEquivalent(new[] { f1, f2 }, b.ValidTargets(p, Slash));
        CollectionAssert.AreEqual(new[] { back }, b.ValidTargets(p, Arrow));
    }

    [Test]
    public void AMeleeHitAimedAtTheBack_IsRetargetedToTheFront()
    {
        var (b, p, f1, f2, back) = Setup();
        var r = b.ResolveRound(new List<BattleAction> { new BattleAction { Actor = p, Skill = Slash, Target = back } });
        Assert.IsFalse(r[0].Hits[0].Target.BackRow);
        Assert.AreEqual(back.MaxHp, back.Hp);
    }
}
