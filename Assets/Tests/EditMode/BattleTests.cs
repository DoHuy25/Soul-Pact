// EditMode tests for the pure battle logic (Window > General > Test Runner > EditMode > Run All).
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class BattleTests
{
    static SkillDef Strike(int power = 60, int priority = 0) =>
        new SkillDef { Name = "Strike", Power = power, Priority = priority };

    static readonly SkillDef GuardSkill =
        new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self, Priority = 2 };

    // Default stats: 100 HP, ATK/MAG 30, DEF/RES 30, so Strike(60) deals 60 * 30 / 60 = 30.
    static Monster Mon(string name, int spd = 50, int hp = 100, int atk = 30, int def = 30) =>
        new Monster
        {
            Name = name, MaxHp = hp, Atk = atk, Def = def, Mag = atk, Res = def, Spd = spd,
            Skills = new List<SkillDef> { Strike() },
        };

    // Note: the Battle constructor refills HP, so set Hp after creating it.
    static Battle Fight(Monster[] players, Monster[] enemies, int seed = 1) =>
        new Battle(players.ToList(), enemies.ToList(), seed);

    static BattleAction Act(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    // ---------- Turn order ----------

    [Test]
    public void HigherPriority_ActsFirst_EvenIfSlower()
    {
        var slow = Mon("slow", spd: 10);
        var fast = Mon("fast", spd: 90);
        var b = Fight(new[] { slow }, new[] { fast });

        var order = b.GetTurnOrder(new List<BattleAction>
        {
            Act(fast, Strike(), slow),
            Act(slow, Strike(priority: 1), fast),
        });

        Assert.AreSame(slow, order[0].Actor);
    }

    [Test]
    public void SamePriority_FasterActsFirst()
    {
        var slow = Mon("slow", spd: 10);
        var mid = Mon("mid", spd: 50);
        var fast = Mon("fast", spd: 90);
        var b = Fight(new[] { slow, mid }, new[] { fast });

        var order = b.GetTurnOrder(new List<BattleAction>
        {
            Act(slow, Strike(), fast),
            Act(fast, Strike(), slow),
            Act(mid, Strike(), fast),
        });

        CollectionAssert.AreEqual(new[] { fast, mid, slow }, order.Select(a => a.Actor).ToList());
    }

    [Test]
    public void SpeedTie_IsBrokenRandomly()
    {
        int aFirst = 0;
        for (int seed = 0; seed < 50; seed++)
        {
            var a = Mon("a", spd: 50);
            var c = Mon("c", spd: 50);
            var b = Fight(new[] { a }, new[] { c }, seed);
            var order = b.GetTurnOrder(new List<BattleAction> { Act(a, Strike(), c), Act(c, Strike(), a) });
            if (order[0].Actor == a) aFirst++;
        }

        // Over 50 seeds each side should win the tie at least once.
        Assert.That(aFirst, Is.InRange(1, 49));
    }

    [Test]
    public void SpeedOrder_IsFastestFirst_AndSkipsFainted()
    {
        var p1 = Mon("p1", spd: 20);
        var p2 = Mon("p2", spd: 80);
        var e1 = Mon("e1", spd: 50);
        var e2 = Mon("e2", spd: 99);
        var b = Fight(new[] { p1, p2 }, new[] { e1, e2 });
        e2.Hp = 0;

        CollectionAssert.AreEqual(new[] { p2, e1, p1 }, b.SpeedOrder());
    }

    // ---------- Round resolution ----------

    [Test]
    public void FaintedActor_SkipsItsTurn()
    {
        var weak = Mon("weak", spd: 10, hp: 10);
        var other = Mon("other", spd: 5);           // keeps the player side alive
        var killer = Mon("killer", spd: 90, atk: 100);
        var b = Fight(new[] { weak, other }, new[] { killer });

        var results = b.ResolveRound(b.GetTurnOrder(new List<BattleAction>
        {
            Act(weak, Strike(), killer),
            Act(killer, Strike(), weak),
        }));

        Assert.AreEqual(1, results.Count);
        Assert.AreSame(killer, results[0].Actor);
        Assert.IsFalse(weak.Alive);
        Assert.AreEqual(killer.MaxHp, killer.Hp);
    }

    [Test]
    public void DeadTarget_RetargetsToAnotherLivingEnemy()
    {
        var fast = Mon("fast", spd: 90, atk: 100);
        var slow = Mon("slow", spd: 10);
        var e1 = Mon("e1", hp: 10);
        var e2 = Mon("e2");
        var b = Fight(new[] { fast, slow }, new[] { e1, e2 });

        var results = b.ResolveRound(b.GetTurnOrder(new List<BattleAction>
        {
            Act(slow, Strike(), e1),
            Act(fast, Strike(), e1),
        }));

        Assert.AreEqual(2, results.Count);
        Assert.IsFalse(e1.Alive);
        Assert.AreSame(e2, results[1].Hits[0].Target);
    }

    [Test]
    public void LastEnemyFalls_PlayerWins_AndRemainingActionsAreSkipped()
    {
        var fast = Mon("fast", spd: 90, atk: 100);
        var slow = Mon("slow", spd: 10);
        var foe = Mon("foe", hp: 10);
        var b = Fight(new[] { fast, slow }, new[] { foe });
        Assert.AreEqual(-1, b.Winner);

        var results = b.ResolveRound(b.GetTurnOrder(new List<BattleAction>
        {
            Act(fast, Strike(), foe),
            Act(slow, Strike(), foe),
        }));

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(0, b.Winner);
    }

    [Test]
    public void AllPlayersFall_EnemyWins()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });
        p.Hp = 0;

        Assert.AreEqual(1, b.Winner);
    }

    // ---------- Damage, guard, heal ----------

    [Test]
    public void Damage_UsesRatioFormula()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });

        var r = b.ResolveRound(new List<BattleAction> { Act(p, Strike(60), e) });

        Assert.AreEqual(30, r[0].Hits[0].Amount);   // 60 * 30 / (30 + 30)
        Assert.AreEqual(70, e.Hp);
    }

    [Test]
    public void Damage_IsAtLeastOne()
    {
        var p = Mon("p", atk: 1);
        var e = Mon("e", def: 100);
        var b = Fight(new[] { p }, new[] { e });

        var r = b.ResolveRound(new List<BattleAction> { Act(p, Strike(1), e) });

        Assert.AreEqual(1, r[0].Hits[0].Amount);
    }

    [Test]
    public void MagicSkill_UsesMagAgainstRes()
    {
        var p = Mon("p");
        p.Atk = 1;
        p.Mag = 50;
        var e = Mon("e");
        e.Def = 999;
        e.Res = 50;
        var b = Fight(new[] { p }, new[] { e });
        var bolt = new SkillDef { Name = "Bolt", Power = 60, Magic = true };

        var r = b.ResolveRound(new List<BattleAction> { Act(p, bolt, e) });

        Assert.AreEqual(30, r[0].Hits[0].Amount);   // 60 * 50 / (50 + 50)
    }

    [Test]
    public void Guard_HalvesDamage_ForOneRoundOnly()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });

        var round1 = b.ResolveRound(b.GetTurnOrder(new List<BattleAction>
        {
            Act(p, Strike(60), e),
            Act(e, GuardSkill),                      // priority +2, goes first
        }));
        Assert.AreEqual(15, round1.Last().Hits[0].Amount);

        var round2 = b.ResolveRound(new List<BattleAction> { Act(p, Strike(60), e) });
        Assert.AreEqual(30, round2[0].Hits[0].Amount);
    }

    [Test]
    public void Heal_DoesNotExceedMaxHp()
    {
        var healer = Mon("healer");
        var ally = Mon("ally");
        var e = Mon("e");
        var b = Fight(new[] { healer, ally }, new[] { e });
        ally.Hp = 90;
        var heal = new SkillDef { Name = "Heal", Kind = SkillKind.Heal, Power = 40, Target = TargetType.OneAlly };

        var r = b.ResolveRound(new List<BattleAction> { Act(healer, heal, ally) });

        Assert.AreEqual(100, ally.Hp);
        Assert.AreEqual(10, r[0].Hits[0].Amount);
    }

    [Test]
    public void AllEnemiesSkill_HitsEveryLivingEnemy()
    {
        var p = Mon("p");
        var e1 = Mon("e1");
        var e2 = Mon("e2");
        var e3 = Mon("e3");
        var b = Fight(new[] { p }, new[] { e1, e2, e3 });
        e3.Hp = 0;
        var storm = new SkillDef { Name = "Storm", Power = 40, Target = TargetType.AllEnemies };

        var r = b.ResolveRound(new List<BattleAction> { Act(p, storm) });

        CollectionAssert.AreEquivalent(new[] { e1, e2 }, r[0].Hits.Select(h => h.Target).ToList());
    }

    // ---------- Taunt and stat stages ----------

    static readonly SkillDef TauntSkill =
        new SkillDef { Name = "Taunt", Kind = SkillKind.Taunt, Target = TargetType.Self, Priority = 2 };

    static SkillDef StatSkill(StatType stat, int stages, TargetType target) =>
        new SkillDef { Name = "Stat", Kind = SkillKind.Stat, Stat = stat, Stages = stages, Target = target };

    [Test]
    public void Taunt_PullsSingleTargetAttacksOntoTheTaunter()
    {
        var tank = Mon("tank");
        var mage = Mon("mage");
        var foe = Mon("foe");
        var b = Fight(new[] { tank, mage }, new[] { foe });

        var results = b.ResolveRound(b.GetTurnOrder(new List<BattleAction>
        {
            Act(foe, Strike(), mage),     // aimed at the mage...
            Act(tank, TauntSkill),        // ...but the taunt (+2) goes first
        }));

        Assert.AreSame(tank, results.Last().Hits[0].Target);
        Assert.AreEqual(mage.MaxHp, mage.Hp);
    }

    [Test]
    public void Taunt_LimitsTargetChoices_ForTheNextRoundOnly()
    {
        var tank = Mon("tank");
        var mage = Mon("mage");
        var foe = Mon("foe");
        var b = Fight(new[] { tank, mage }, new[] { foe });

        b.ResolveRound(new List<BattleAction> { Act(tank, TauntSkill) });
        CollectionAssert.AreEqual(new[] { tank }, b.ValidTargets(foe, Strike()));

        b.ResolveRound(new List<BattleAction>());
        CollectionAssert.AreEquivalent(new[] { tank, mage }, b.ValidTargets(foe, Strike()));
    }

    [Test]
    public void Taunt_DoesNotStopAreaAttacks()
    {
        var tank = Mon("tank");
        var mage = Mon("mage");
        var foe = Mon("foe");
        var b = Fight(new[] { tank, mage }, new[] { foe });
        var storm = new SkillDef { Name = "Storm", Power = 40, Target = TargetType.AllEnemies };

        var results = b.ResolveRound(b.GetTurnOrder(new List<BattleAction> { Act(tank, TauntSkill), Act(foe, storm) }));

        CollectionAssert.AreEquivalent(new[] { tank, mage }, results.Last().Hits.Select(h => h.Target).ToList());
    }

    [Test]
    public void AttackStage_RaisesDamage()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });

        b.ResolveRound(new List<BattleAction> { Act(p, StatSkill(StatType.Atk, 2, TargetType.Self)) });
        var r = b.ResolveRound(new List<BattleAction> { Act(p, Strike(60), e) });

        Assert.AreEqual(40, r[0].Hits[0].Amount);   // ATK 30 x2 = 60: 60 * 60 / (60 + 30)
    }

    [Test]
    public void Stages_AreClampedToThree()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = Fight(new[] { p }, new[] { e });
        var up = StatSkill(StatType.Def, 2, TargetType.Self);

        var applied = new List<int>();
        for (int i = 0; i < 3; i++)
            applied.Add(b.ResolveRound(new List<BattleAction> { Act(p, up) })[0].Hits[0].Stages);

        CollectionAssert.AreEqual(new[] { 2, 1, 0 }, applied);
        Assert.AreEqual(3, p.Stage(StatType.Def));
        Assert.AreEqual(75, p.Effective(StatType.Def));   // 30 x 2.5
    }

    [Test]
    public void SpeedDebuff_ChangesTheOrderNextRound()
    {
        var p = Mon("p", spd: 50);
        var e = Mon("e", spd: 60);
        var b = Fight(new[] { p }, new[] { e });

        b.ResolveRound(new List<BattleAction> { Act(p, StatSkill(StatType.Spd, -1, TargetType.OneEnemy), e) });
        var order = b.GetTurnOrder(new List<BattleAction> { Act(e, Strike(), p), Act(p, Strike(), e) });

        Assert.AreEqual(40, e.Effective(StatType.Spd));   // 60 x 2/3
        Assert.AreSame(p, order[0].Actor);
    }

    [Test]
    public void HealAllAllies_HealsEveryLivingAlly()
    {
        var healer = Mon("healer");
        var a = Mon("a");
        var e = Mon("e");
        var b = Fight(new[] { healer, a }, new[] { e });
        healer.Hp = 70;
        a.Hp = 50;
        var rain = new SkillDef { Name = "Rain", Kind = SkillKind.Heal, Power = 25, Target = TargetType.AllAllies };

        b.ResolveRound(new List<BattleAction> { Act(healer, rain) });

        Assert.AreEqual(95, healer.Hp);
        Assert.AreEqual(75, a.Hp);
    }

    // ---------- AI ----------

    [Test]
    public void AI_TargetsLowestHpEnemy()
    {
        var e = Mon("e");
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var b = Fight(new[] { p1, p2 }, new[] { e });
        p2.Hp = 20;

        var action = b.ChooseAI(e);

        Assert.AreSame(p2, action.Target);
    }
}
