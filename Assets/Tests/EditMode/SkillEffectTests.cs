// EditMode tests for the skill effects (Strategy pattern, SkillEffects.cs): every SkillKind has its
// own effect, the battle only talks to ISkillEffect, and a new effect plugs in without changing
// Battle (open/closed). Also checks the contract every effect keeps (Liskov substitution).
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class SkillEffectTests
{
    static Monster Mon(string name, int hp = 100) => new Monster
    {
        Name = name, MaxHp = hp, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = 50,
        Skills = new List<SkillDef> { new SkillDef { Name = "Strike", Power = 60 } },
    };

    static BattleAction Act(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    // ---------- Test doubles ----------

    // Spy: records every call the battle makes, and changes nothing.
    class SpyEffect : ISkillEffect
    {
        public readonly List<(Monster actor, SkillDef skill, Monster target)> Calls = new List<(Monster, SkillDef, Monster)>();

        public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
        {
            Calls.Add((actor, skill, target));
            return null;
        }
    }

    // A new kind of effect written only here (the "live OCP" exercise): damage, then the user gets
    // half of the HP really taken back. Battle and SkillEffects are not changed for it.
    class DrainEffect : ISkillEffect
    {
        public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
        {
            int damage = battle.PreviewDamage(actor, skill, target);
            int lost = target.TakeDamage(damage);
            actor.Heal(lost / 2);
            return new Hit { Target = target, Amount = damage, HpAfter = target.Hp, Fainted = !target.Alive };
        }
    }

    // ---------- Factory ----------

    [Test]
    public void EveryKind_HasItsOwnEffect()
    {
        Assert.IsInstanceOf<DamageEffect>(SkillEffects.For(SkillKind.Damage));
        Assert.IsInstanceOf<HealEffect>(SkillEffects.For(SkillKind.Heal));
        Assert.IsInstanceOf<GuardEffect>(SkillEffects.For(SkillKind.Guard));
        Assert.IsInstanceOf<TauntEffect>(SkillEffects.For(SkillKind.Taunt));
        Assert.IsInstanceOf<StatChangeEffect>(SkillEffects.For(SkillKind.Stat));
        foreach (SkillKind kind in Enum.GetValues(typeof(SkillKind)))
            Assert.IsTrue(SkillEffects.Has(kind), $"{kind} has no effect");
    }

    [Test]
    public void ASkill_UsesTheEffectOfItsKind_UnlessGivenAnother()
    {
        var skill = new SkillDef { Name = "Heal", Kind = SkillKind.Heal };
        Assert.AreSame(SkillEffects.For(SkillKind.Heal), skill.Effect);

        var custom = new DrainEffect();
        skill.Effect = custom;
        Assert.AreSame(custom, skill.Effect);

        skill.Effect = null;   // back to the kind's effect
        Assert.AreSame(SkillEffects.For(SkillKind.Heal), skill.Effect);
    }

    // ---------- The battle only talks to ISkillEffect ----------

    [Test]
    public void Battle_CallsTheEffectOncePerTarget_InTargetOrder()
    {
        var p = Mon("p");
        var e1 = Mon("e1");
        var e2 = Mon("e2");
        var b = new Battle(new List<Monster> { p }, new List<Monster> { e1, e2 }, 1);
        var spy = new SpyEffect();
        var sweep = new SkillDef { Name = "Sweep", Power = 40, Target = TargetType.AllEnemies, Effect = spy };

        var results = b.ResolveRound(new List<BattleAction> { Act(p, sweep) });

        Assert.AreEqual(2, spy.Calls.Count);
        Assert.AreSame(e1, spy.Calls[0].target);
        Assert.AreSame(e2, spy.Calls[1].target);
        Assert.IsTrue(spy.Calls.All(c => c.actor == p && c.skill == sweep));
        Assert.IsEmpty(results[0].Hits);                 // the effect showed nothing
        Assert.AreEqual(e1.MaxHp, e1.Hp);                // and the battle itself did nothing
    }

    [Test]
    public void ANewEffect_WorksWithoutChangingBattle()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = new Battle(new List<Monster> { p }, new List<Monster> { e }, 1);
        p.Hp = 50;
        var drain = new SkillDef { Name = "Drain", Power = 60, Effect = new DrainEffect() };

        var hit = b.ResolveRound(new List<BattleAction> { Act(p, drain, e) })[0].Hits[0];

        Assert.AreEqual(30, hit.Amount);                 // 60 * 30 / (30 + 30)
        Assert.AreEqual(70, e.Hp);
        Assert.AreEqual(65, p.Hp);                       // 50 + 30 / 2
    }

    // ---------- Each built-in effect ----------

    [Test]
    public void BuiltInEffects_DoWhatTheirKindSays()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = new Battle(new List<Monster> { p }, new List<Monster> { e }, 1);
        p.Hp = 80;

        var dmg = new DamageEffect().Apply(b, p, new SkillDef { Power = 60 }, e);
        Assert.AreEqual(30, dmg.Amount);
        Assert.AreEqual(70, e.Hp);

        var heal = new HealEffect().Apply(b, p, new SkillDef { Kind = SkillKind.Heal, Power = 50 }, p);
        Assert.AreEqual(20, heal.Amount);                // only up to max HP
        Assert.IsTrue(heal.Heal);

        Assert.IsNull(new GuardEffect().Apply(b, p, new SkillDef { Kind = SkillKind.Guard }, p));
        Assert.IsTrue(p.Guarding);

        Assert.IsNull(new TauntEffect().Apply(b, p, new SkillDef { Kind = SkillKind.Taunt }, p));
        Assert.AreEqual(Monster.TauntRounds, p.Taunt);

        var stat = new StatChangeEffect().Apply(b, p, new SkillDef { Kind = SkillKind.Stat, Stat = StatType.Spd, Stages = 2 }, e);
        Assert.IsTrue(stat.IsStat);
        Assert.AreEqual(2, stat.Stages);
        Assert.AreEqual(2, e.Stage(StatType.Spd));
    }

    // Liskov: whatever effect a skill has, and whatever state the target is in (full, hurt,
    // fainted, stats at the limit), the call never throws and the monsters keep their invariants.
    [Test]
    public void EveryEffect_KeepsTheContract_InAnyState()
    {
        var rng = new Random(11);
        foreach (SkillKind kind in Enum.GetValues(typeof(SkillKind)))
            for (int i = 0; i < 200; i++)
            {
                var p = Mon("p");
                var e = Mon("e", hp: 1 + rng.Next(200));
                var b = new Battle(new List<Monster> { p }, new List<Monster> { e }, i);
                e.Hp = rng.Next(e.MaxHp + 1);
                e.ChangeStage(StatType.Def, rng.Next(-5, 6));
                var skill = new SkillDef
                {
                    Kind = kind, Power = rng.Next(0, 500), Stat = (StatType)rng.Next(5),
                    Stages = rng.Next(-Monster.MaxStage, Monster.MaxStage + 1),
                };

                Hit hit = null;
                Assert.DoesNotThrow(() => hit = skill.Effect.Apply(b, p, skill, e));

                Assert.That(e.Hp, Is.InRange(0, e.MaxHp));
                foreach (StatType s in Enum.GetValues(typeof(StatType)))
                    Assert.That(e.Stage(s), Is.InRange(-Monster.MaxStage, Monster.MaxStage));
                if (hit != null)
                {
                    Assert.AreSame(e, hit.Target);
                    Assert.AreEqual(e.Hp, hit.HpAfter);
                }
            }
    }

    // ---------- The skill value object checks its values ----------

    [Test]
    public void SkillDef_RefusesValuesTheRulesDoNotHave()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Power = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Priority = SkillDef.MaxPriority + 1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Stages = -Monster.MaxStage - 1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Kind = (SkillKind)99 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Target = (TargetType)99 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDef { Stat = (StatType)99 });
        Assert.DoesNotThrow(() => new SkillDef { Power = 0, Priority = -SkillDef.MaxPriority, Stages = Monster.MaxStage });
    }
}
