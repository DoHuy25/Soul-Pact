// EditMode tests for the enemy AIs (BattleAI.cs): each rule of each behaviour, and the factory.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class AITests
{
    static SkillDef Strike(int power = 60) => new SkillDef { Name = "Strike", Power = power };
    static SkillDef Sweep(int power = 40) => new SkillDef { Name = "Sweep", Power = power, Target = TargetType.AllEnemies };
    static SkillDef HealOne() => new SkillDef { Name = "Heal", Kind = SkillKind.Heal, Target = TargetType.OneAlly, Power = 40 };
    static SkillDef HealAll() => new SkillDef { Name = "Heal rain", Kind = SkillKind.Heal, Target = TargetType.AllAllies, Power = 25 };
    static SkillDef GuardSkill() => new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self };
    static SkillDef TauntSkill() => new SkillDef { Name = "Taunt", Kind = SkillKind.Taunt, Target = TargetType.Self };
    static SkillDef Rage() => new SkillDef { Name = "Rage", Kind = SkillKind.Stat, Target = TargetType.Self, Stat = StatType.Atk, Stages = 1 };
    static SkillDef Roar() => new SkillDef { Name = "Roar", Kind = SkillKind.Stat, Target = TargetType.AllEnemies, Stat = StatType.Atk, Stages = -1 };

    // 100 HP, ATK/MAG 30, DEF/RES 30: Strike(60) deals 60 * 30 / 60 = 30, Sweep(40) deals 20.
    static Monster Mon(string name, params SkillDef[] skills) =>
        new Monster
        {
            Name = name, MaxHp = 100, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = 50,
            Skills = skills.Length > 0 ? skills.ToList() : new List<SkillDef> { Strike() },
        };

    // The enemy team (team 1) is the AI's side. Battle refills HP, so set Hp afterwards.
    static Battle Fight(Monster[] players, Monster[] enemies) =>
        new Battle(players.ToList(), enemies.ToList(), 7);

    // ---------- Factory ----------

    [Test]
    public void Factory_MakesEachStyle_AndUnknownIdsFallBackToRandom()
    {
        Assert.IsInstanceOf<RandomAI>(BattleAIs.Create("random"));
        Assert.IsInstanceOf<AggressiveAI>(BattleAIs.Create("aggressive"));
        Assert.IsInstanceOf<TacticalAI>(BattleAIs.Create("TACTICAL"));
        Assert.IsInstanceOf<RandomAI>(BattleAIs.Create("no-such-ai"));
        Assert.IsInstanceOf<RandomAI>(BattleAIs.Create(null));
    }

    [Test]
    public void Battle_AsksItsEnemyAI()
    {
        var p = Mon("p");
        var e = Mon("e", GuardSkill(), Strike());
        var b = Fight(new[] { p }, new[] { e });
        b.EnemyAI = new AggressiveAI();

        Assert.AreSame(e.Skills[1], b.ChooseAI(e).Skill);   // aggressive never guards at full HP
    }

    // ---------- Aggressive ----------

    [Test]
    public void Aggressive_TakesTheStrongestAttack()
    {
        var p = Mon("p");
        var e = Mon("e", Strike(30), Strike(90), GuardSkill());
        var b = Fight(new[] { p }, new[] { e });

        var action = new AggressiveAI().Choose(b, e);

        Assert.AreEqual(90, action.Skill.Power);
        Assert.AreSame(p, action.Target);
    }

    [Test]
    public void Aggressive_PrefersAKnockOut_OverMoreDamageElsewhere()
    {
        var weak = Mon("weak");
        var tank = Mon("tank");
        var e = Mon("e");
        var b = Fight(new[] { tank, weak }, new[] { e });
        weak.Hp = 25;   // Strike deals 30: a knock-out

        Assert.AreSame(weak, new AggressiveAI().Choose(b, e).Target);
    }

    // A knock-out wins even when the other target has so much HP that the damage there is bigger
    // than any fixed "knock-out bonus" (the attacks are compared knock-outs first).
    [Test]
    public void Aggressive_PrefersAKnockOut_EvenOverHugeDamageOnABigTarget()
    {
        var giant = Mon("giant");
        giant.MaxHp = 5000;
        var weak = Mon("weak");
        var e = Mon("e", Strike(6000));                 // 6000 * 30 / 60 = 3000 damage
        var b = Fight(new[] { giant, weak }, new[] { e });
        weak.Hp = 25;

        Assert.AreSame(weak, new AggressiveAI().Choose(b, e).Target);
        Assert.AreEqual((1, 25L), AggressiveAI.Score(b, e, e.Skills[0], new[] { weak }));
        Assert.AreEqual((0, 3000L), AggressiveAI.Score(b, e, e.Skills[0], new[] { giant }));
    }

    [Test]
    public void Aggressive_UsesTheAreaAttack_WhenItDealsMoreInTotal()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var p3 = Mon("p3");
        var e = Mon("e", Strike(), Sweep());   // 30 on one vs 20 x 3 = 60
        var b = Fight(new[] { p1, p2, p3 }, new[] { e });

        Assert.AreEqual("Sweep", new AggressiveAI().Choose(b, e).Skill.Name);
    }

    [Test]
    public void Aggressive_CountsOnlyTheHpLeft_SoOverkillIsNotRewarded()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var e = Mon("e", Strike(300), Sweep(40));
        var b = Fight(new[] { p1, p2 }, new[] { e });
        p1.Hp = 10;
        p2.Hp = 10;   // both die to either skill: Sweep knocks out two

        Assert.AreEqual("Sweep", new AggressiveAI().Choose(b, e).Skill.Name);
    }

    // ---------- Tactical ----------

    [Test]
    public void Tactical_HealsTheMostHurtAlly()
    {
        var p = Mon("p");
        var healer = Mon("healer", Strike(), HealOne());
        var hurt = Mon("hurt");
        var b = Fight(new[] { p }, new[] { healer, hurt });
        hurt.Hp = 30;

        var action = new TacticalAI().Choose(b, healer);

        Assert.AreEqual(SkillKind.Heal, action.Skill.Kind);
        Assert.AreSame(hurt, action.Target);
    }

    [Test]
    public void Tactical_HealsEveryone_WhenSeveralAreHurt()
    {
        var p = Mon("p");
        var healer = Mon("healer", Strike(), HealOne(), HealAll());
        var a = Mon("a");
        var b2 = Mon("b");
        var b = Fight(new[] { p }, new[] { healer, a, b2 });
        a.Hp = 30;
        b2.Hp = 40;

        Assert.AreEqual(TargetType.AllAllies, new TacticalAI().Choose(b, healer).Skill.Target);
    }

    [Test]
    public void Tactical_DoesNotHeal_AtTheBoundary()
    {
        var p = Mon("p");
        var healer = Mon("healer", Strike(), HealOne());
        var ally = Mon("ally");
        var b = Fight(new[] { p }, new[] { healer, ally });
        ally.Hp = 50;   // exactly HealBelow (50%): not hurt enough

        Assert.AreEqual(SkillKind.Damage, new TacticalAI().Choose(b, healer).Skill.Kind);
    }

    [Test]
    public void Tactical_Guards_WhenLowAndNotGuarding()
    {
        var p = Mon("p");
        var e = Mon("e", Strike(), GuardSkill());
        var b = Fight(new[] { p }, new[] { e });
        e.Hp = 20;

        Assert.AreEqual(SkillKind.Guard, new TacticalAI().Choose(b, e).Skill.Kind);

        e.StartGuard();
        Assert.AreEqual(SkillKind.Damage, new TacticalAI().Choose(b, e).Skill.Kind);
    }

    [Test]
    public void Tactical_Taunts_ToProtectAHurtAlly()
    {
        var p = Mon("p");
        var tank = Mon("tank", Strike(), TauntSkill());
        var ally = Mon("ally");
        var b = Fight(new[] { p }, new[] { tank, ally });
        ally.Hp = 30;

        Assert.AreEqual(SkillKind.Taunt, new TacticalAI().Choose(b, tank).Skill.Kind);

        tank.StartTaunt();   // already taunting: attack instead
        Assert.AreEqual(SkillKind.Damage, new TacticalAI().Choose(b, tank).Skill.Kind);
    }

    [Test]
    public void Tactical_Buffs_OnlyOnce()
    {
        var p = Mon("p");
        var e = Mon("e", Strike(), Rage());
        var b = Fight(new[] { p }, new[] { e });

        Assert.AreEqual(SkillKind.Stat, new TacticalAI().Choose(b, e).Skill.Kind);

        e.ChangeStage(StatType.Atk, 1);
        Assert.AreEqual(SkillKind.Damage, new TacticalAI().Choose(b, e).Skill.Kind);
    }

    [Test]
    public void Tactical_Debuffs_EnemiesNotLoweredYet()
    {
        var p = Mon("p");
        var e = Mon("e", Strike(), Roar());
        var b = Fight(new[] { p }, new[] { e });
        e.Hp = 60;   // under BuffAbove, so no buff rule; the debuff still applies

        Assert.AreEqual("Roar", new TacticalAI().Choose(b, e).Skill.Name);

        p.ChangeStage(StatType.Atk, -1);
        Assert.AreEqual("Strike", new TacticalAI().Choose(b, e).Skill.Name);
    }

    [Test]
    public void Tactical_Attacks_WhenNoSupportIsNeeded()
    {
        var p = Mon("p");
        var e = Mon("e", Strike(), HealOne(), GuardSkill(), TauntSkill());
        var b = Fight(new[] { p }, new[] { e });

        var action = new TacticalAI().Choose(b, e);

        Assert.AreEqual(SkillKind.Damage, action.Skill.Kind);
        Assert.AreSame(p, action.Target);
    }

    // ---------- Same damage formula for the AI's preview and the real hit ----------

    [Test]
    public void PreviewDamage_MatchesTheDamageDealt()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });
        int preview = b.PreviewDamage(e, e.Skills[0], p);

        var results = b.ResolveRound(new List<BattleAction> { new BattleAction { Actor = e, Skill = e.Skills[0], Target = p } });

        Assert.AreEqual(30, preview);
        Assert.AreEqual(preview, results[0].Hits[0].Amount);
    }
}
