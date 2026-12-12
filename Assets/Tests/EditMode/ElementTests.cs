// EditMode tests for elements: the matchup wheel, the x1.5 / x0.75 damage, and the extra effect of a
// strong hit. Neutral (None) never changes anything.
using System.Collections.Generic;
using NUnit.Framework;

public class ElementTests
{
    static Monster Mon(string name, Element element) => new Monster
    {
        Name = name, MaxHp = 1000, Atk = 50, Def = 50, Mag = 50, Res = 50, Spd = 10, Element = element,
        Skills = new List<SkillDef> { new SkillDef { Name = "Hit", Power = 100 } },
    };

    static SkillDef Spell(Element e) => new SkillDef { Name = e.ToString(), Power = 100, Magic = true, Element = e };

    [TestCase(Element.Fire, Element.Wood)]
    [TestCase(Element.Wood, Element.Lightning)]
    [TestCase(Element.Lightning, Element.Water)]
    [TestCase(Element.Water, Element.Fire)]
    [TestCase(Element.Light, Element.Dark)]
    [TestCase(Element.Dark, Element.Light)]
    public void TheWheel(Element attack, Element defend)
    {
        Assert.AreEqual(Elements.Strong, Elements.Factor(attack, defend));
        if (attack != Element.Light && attack != Element.Dark)
            Assert.AreEqual(Elements.Weak, Elements.Factor(defend, attack));
    }

    [Test]
    public void Neutral_AndUnrelatedElements_DealNormalDamage()
    {
        Assert.AreEqual(1.0, Elements.Factor(Element.None, Element.Fire));
        Assert.AreEqual(1.0, Elements.Factor(Element.Fire, Element.None));
        Assert.AreEqual(1.0, Elements.Factor(Element.Fire, Element.Fire));
        Assert.AreEqual(1.0, Elements.Factor(Element.Fire, Element.Lightning));
    }

    [Test]
    public void Damage_IsScaledByTheMatchup()
    {
        var p = Mon("p", Element.None);
        var wood = Mon("wood", Element.Wood);
        var water = Mon("water", Element.Water);
        var plain = Mon("plain", Element.None);
        var b = new Battle(new[] { p }, new[] { wood, water, plain }, 1);
        int normal = b.PreviewDamage(p, Spell(Element.Fire), plain);   // 100 * 50 / 100 = 50
        Assert.AreEqual(50, normal);
        Assert.AreEqual(75, b.PreviewDamage(p, Spell(Element.Fire), wood));
        Assert.AreEqual(37, b.PreviewDamage(p, Spell(Element.Fire), water));
    }

    [Test]
    public void AStrongHit_LeavesItsExtraEffect_AndShowsTheFactor()
    {
        var p = Mon("p", Element.None);
        var wood = Mon("wood", Element.Wood);
        var b = new Battle(new[] { p }, new[] { wood }, 1);
        var r = b.ResolveRound(new List<BattleAction> { new BattleAction { Actor = p, Skill = Spell(Element.Fire), Target = wood } });
        Assert.AreEqual(Elements.Strong, r[0].Hits[0].Factor);
        Assert.IsTrue(wood.Has(StatusType.Burn));

        var water = Mon("water", Element.Water);
        var p2 = Mon("p2", Element.None);
        var b2 = new Battle(new[] { p2 }, new[] { water }, 1);
        b2.ResolveRound(new List<BattleAction> { new BattleAction { Actor = p2, Skill = Spell(Element.Lightning), Target = water } });
        Assert.AreEqual(-1, water.Stage(StatType.Def));
    }

    [Test]
    public void AWeakHit_LeavesNoExtraEffect()
    {
        var p = Mon("p", Element.None);
        var water = Mon("water", Element.Water);
        var b = new Battle(new[] { p }, new[] { water }, 1);
        b.ResolveRound(new List<BattleAction> { new BattleAction { Actor = p, Skill = Spell(Element.Fire), Target = water } });
        Assert.IsFalse(water.Has(StatusType.Burn));
    }
}
