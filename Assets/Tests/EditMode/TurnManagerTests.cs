// EditMode tests for the turn loop (TurnManager.cs): Choosing -> Ready -> Resolve -> Choosing /
// Finished, the guards that refuse moves in the wrong phase, and HP carried between fights.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class TurnManagerTests
{
    static SkillDef Strike(int power = 60) => new SkillDef { Name = "Strike", Power = power };

    // 100 HP, ATK/DEF 30: Strike(60) deals 30.
    static Monster Mon(string name, int spd = 50, params SkillDef[] skills) =>
        new Monster
        {
            Name = name, MaxHp = 100, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = spd,
            Skills = skills.Length > 0 ? skills.ToList() : new List<SkillDef> { Strike() },
        };

    static TurnManager Turn(Monster[] players, Monster[] enemies) =>
        new TurnManager(new Battle(players.ToList(), enemies.ToList(), 3));

    [Test]
    public void StartsChoosing_WithTheFirstPlayerMonster()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var turn = Turn(new[] { p1, p2 }, new[] { Mon("e") });

        Assert.AreEqual(TurnPhase.Choosing, turn.Phase);
        Assert.AreSame(p1, turn.CurrentActor);
    }

    [Test]
    public void EachLivingMonsterChoosesOnce_ThenTheRoundIsReady()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var e = Mon("e");
        var turn = Turn(new[] { p1, p2 }, new[] { e });

        turn.Choose(p1.Skills[0], e);
        Assert.AreSame(p2, turn.CurrentActor);
        turn.Choose(p2.Skills[0], e);

        Assert.AreEqual(TurnPhase.Ready, turn.Phase);
        Assert.IsNull(turn.CurrentActor);
        Assert.AreEqual(2, turn.Chosen.Count);
    }

    [Test]
    public void Choose_RefusesASkillTheMonsterDoesNotKnow_OrABadTarget()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var e = Mon("e");
        var turn = Turn(new[] { p1, p2 }, new[] { e });

        Assert.Throws<InvalidActionException>(() => turn.Choose(Strike(), e));        // not p1's own skill
        Assert.Throws<InvalidActionException>(() => turn.Choose(p1.Skills[0], p2));   // attack an ally
        Assert.Throws<InvalidActionException>(() => turn.Choose(p1.Skills[0], null)); // no target
        Assert.AreEqual(0, turn.Chosen.Count);
        Assert.AreSame(p1, turn.CurrentActor);
    }

    [Test]
    public void Choose_FollowsTheTauntRule()
    {
        var p = Mon("p");
        var tank = Mon("tank");
        var mage = Mon("mage");
        var turn = Turn(new[] { p }, new[] { tank, mage });
        tank.StartTaunt();

        Assert.Throws<InvalidActionException>(() => turn.Choose(p.Skills[0], mage));
        turn.Choose(p.Skills[0], tank);
        Assert.AreEqual(TurnPhase.Ready, turn.Phase);
    }

    [Test]
    public void AreaSkills_IgnoreTheTarget()
    {
        var sweep = new SkillDef { Name = "Sweep", Power = 40, Target = TargetType.AllEnemies };
        var p = Mon("p", 50, sweep);
        var e = Mon("e");
        var turn = Turn(new[] { p }, new[] { e });

        turn.Choose(sweep, e);

        Assert.IsNull(turn.Chosen[0].Target);
    }

    [Test]
    public void Resolve_AddsTheEnemyActions_RunsInTurnOrder_AndStartsTheNextRound()
    {
        var p = Mon("p", spd: 10);
        var e = Mon("e", spd: 90);
        var turn = Turn(new[] { p }, new[] { e });
        turn.Choose(p.Skills[0], e);

        var results = turn.Resolve();

        Assert.AreEqual(2, results.Count);
        Assert.AreSame(e, turn.Order[0].Actor);   // faster enemy first
        Assert.AreEqual(70, p.Hp);
        Assert.AreEqual(70, e.Hp);
        Assert.AreEqual(TurnPhase.Choosing, turn.Phase);
        Assert.AreEqual(1, turn.Battle.Round);
        Assert.AreSame(p, turn.CurrentActor);
    }

    [Test]
    public void FaintedMonsters_DoNotChooseNextRound()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var e = Mon("e");
        var turn = Turn(new[] { p1, p2 }, new[] { e });
        p1.Hp = 0;

        Assert.AreSame(p2, turn.CurrentActor);
        turn.Choose(p2.Skills[0], e);
        Assert.AreEqual(TurnPhase.Ready, turn.Phase);
    }

    [Test]
    public void KnockingOutTheLastEnemy_FinishesTheBattle_AndNothingMoreIsAllowed()
    {
        var p = Mon("p", spd: 90, Strike(300));
        var e = Mon("e", spd: 10);
        var turn = Turn(new[] { p }, new[] { e });
        turn.Choose(p.Skills[0], e);

        turn.Resolve();

        Assert.AreEqual(TurnPhase.Finished, turn.Phase);
        Assert.AreEqual(0, turn.Winner);
        Assert.Throws<InvalidActionException>(() => turn.Choose(p.Skills[0], e));
        Assert.Throws<InvalidActionException>(() => turn.Resolve());
        Assert.Throws<InvalidActionException>(() => turn.Surrender());
    }

    [Test]
    public void Resolve_BeforeEveryoneHasChosen_IsRefused()
    {
        var p1 = Mon("p1");
        var p2 = Mon("p2");
        var e = Mon("e");
        var turn = Turn(new[] { p1, p2 }, new[] { e });
        turn.Choose(p1.Skills[0], e);

        Assert.Throws<InvalidActionException>(() => turn.Resolve());
        Assert.AreEqual(100, e.Hp);
    }

    [Test]
    public void Surrender_IsAnEnemyWin_EvenWithEveryoneStanding()
    {
        var p = Mon("p");
        var e = Mon("e");
        var turn = Turn(new[] { p }, new[] { e });

        turn.Surrender();

        Assert.AreEqual(TurnPhase.Finished, turn.Phase);
        Assert.AreEqual(1, turn.Winner);
        Assert.AreEqual(-1, turn.Battle.Winner);   // the rules alone would still be fighting
    }

    // ---------- HP carried between dungeon fights ----------

    [TestCase(1.0, 100)]
    [TestCase(0.5, 50)]
    [TestCase(0.001, 1)]   // still standing: at least 1 HP
    [TestCase(0.0, 0)]
    [TestCase(1.7, 100)]   // never above max
    public void SetHpFraction_RoundsUp_AndKeepsStandingMonstersAlive(double fraction, int hp)
    {
        var m = Mon("m");
        m.Hp = 100;

        m.SetHpFraction(fraction);

        Assert.AreEqual(hp, m.Hp);
    }

    // Regression: with a plain Ceiling, 7 HP of 25 came back as 8 after a dungeon fight
    // (7 / 25 * 25 = 7.000000000000001). Every HP value of every max HP up to 400 must round-trip.
    [Test]
    public void HpFraction_RoundTrips_ForEveryHpValue()
    {
        for (int max = 1; max <= 400; max++)
            for (int hp = 1; hp <= max; hp++)
            {
                var m = new Monster { Name = "m", MaxHp = max, Hp = hp };
                var copy = new Monster { Name = "copy", MaxHp = max };

                copy.SetHpFraction(m.HpFraction);

                if (copy.Hp != hp) Assert.Fail($"{hp}/{max} came back as {copy.Hp}");
            }
    }
}
