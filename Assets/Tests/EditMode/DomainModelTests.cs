// EditMode tests for the domain model's own rules: the invariants each entity keeps (HP, EXP,
// levels, guard and taunt), the skill value object, and relics read from data (relics.json).
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DomainModelTests
{
    [TearDown]
    public void RestoreRelics() => Relics.Reset();

    static Monster Mon() => new Monster { Name = "m", MaxHp = 100, Hp = 100, Atk = 30, Def = 30 };

    // ---------- Monster ----------

    [TestCase(-5, 0)]
    [TestCase(0, 0)]
    [TestCase(40, 40)]
    [TestCase(100, 100)]
    [TestCase(999, 100)]
    public void Hp_AlwaysStaysBetweenZeroAndMax(int assigned, int expected)
    {
        var m = Mon();

        m.Hp = assigned;

        Assert.AreEqual(expected, m.Hp);
    }

    [Test]
    public void TakeDamage_ReturnsWhatWasReallyLost_AndStopsAtZero()
    {
        var m = Mon();
        m.Hp = 25;

        Assert.AreEqual(25, m.TakeDamage(40));
        Assert.AreEqual(0, m.Hp);
        Assert.IsFalse(m.Alive);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.TakeDamage(-1));
    }

    [Test]
    public void Heal_ReturnsWhatWasReallyHealed_AndNeverRevives()
    {
        var m = Mon();
        m.Hp = 90;

        Assert.AreEqual(10, m.Heal(40));
        Assert.AreEqual(100, m.Hp);

        m.Hp = 0;
        Assert.AreEqual(0, m.Heal(40));   // fainted monsters are not healed
        Assert.AreEqual(0, m.Hp);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.Heal(-1));
    }

    [Test]
    public void Guard_LastsUntilTheNextRoundStarts()
    {
        var m = Mon();

        m.StartGuard();
        Assert.IsTrue(m.Guarding);
        m.EndRound();
        Assert.IsTrue(m.Guarding);    // still on while the round's other actions happen
        m.BeginRound();
        Assert.IsFalse(m.Guarding);
    }

    [Test]
    public void Taunt_CountsDown_AndNeverGoesBelowZero()
    {
        var m = Mon();

        m.StartTaunt();
        Assert.AreEqual(Monster.TauntRounds, m.Taunt);
        for (int i = 0; i < Monster.TauntRounds + 3; i++) m.EndRound();

        Assert.AreEqual(0, m.Taunt);
    }

    // ---------- Skill (value object) ----------

    [TestCase(TargetType.OneEnemy, true, true)]
    [TestCase(TargetType.AllEnemies, false, true)]
    [TestCase(TargetType.Self, false, false)]
    [TestCase(TargetType.OneAlly, true, false)]
    [TestCase(TargetType.AllAllies, false, false)]
    public void Skill_KnowsWhetherItNeedsATarget_AndWhichSide(TargetType target, bool needsTarget, bool aimsAtEnemies)
    {
        var skill = new SkillDef { Name = "s", Target = target };

        Assert.AreEqual(needsTarget, skill.NeedsTarget);
        Assert.AreEqual(aimsAtEnemies, skill.AimsAtEnemies);
    }

    // ---------- Owned monster ----------

    [Test]
    public void OwnedMonster_LevelIsAtLeastOne_AndExpNeverNegative()
    {
        var m = new OwnedMonster { Id = "a", Level = 0, Exp = -10 };

        Assert.AreEqual(1, m.Level);
        Assert.AreEqual(0, m.Exp);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.GainExp(-5));
    }

    [Test]
    public void GainExp_AlwaysLeavesLessThanTheNextLevelNeeds()
    {
        var m = new OwnedMonster { Id = "a" };
        var rng = new Random(5);
        for (int i = 0; i < 200; i++)
        {
            m.GainExp(rng.Next(0, 500));
            Assert.Less(m.Exp, Leveling.ExpToNext(m.Level));
        }
    }

    [Test]
    public void FallAndRevive_DecideWhetherItCanFight()
    {
        var m = new OwnedMonster { Id = "a" };

        m.Fall();
        Assert.IsFalse(m.CanFight);
        m.Revive();
        Assert.IsTrue(m.CanFight);
    }

    // ---------- Dungeon member ----------

    [TestCase(-0.5, 0.0)]
    [TestCase(0.4, 0.4)]
    [TestCase(1.7, 1.0)]
    [TestCase(double.NaN, 0.0)]
    public void DungeonMemberHp_StaysAPartOfMaxHp(double assigned, double expected)
    {
        var p = new DungeonMember { Hp = assigned };

        Assert.AreEqual(expected, p.Hp, 1e-9);
    }

    [Test]
    public void Recover_WakesAFaintedMember_ButNotAboveFull()
    {
        var p = new DungeonMember { Hp = 0.0 };
        Assert.IsTrue(p.Fainted);

        p.Recover(0.6);
        Assert.AreEqual(0.6, p.Hp, 1e-9);
        p.Recover(0.6);
        Assert.AreEqual(1.0, p.Hp, 1e-9);
        Assert.IsFalse(p.Fainted);
    }

    // ---------- Relics from data ----------

    [Test]
    public void DefaultRelics_HaveUniqueIds_AndPassTheirOwnChecks()
    {
        var ids = Relics.All.Select(r => r.Id).ToList();

        Assert.AreEqual(8, ids.Count);
        CollectionAssert.AllItemsAreUnique(ids);
        Assert.DoesNotThrow(() => Relics.Use(Relics.All.ToList()));
    }

    [Test]
    public void RelicsFromJson_ReplaceTheDefaults_AndWorkInTheDungeon()
    {
        const string json = @"{ ""relics"": [
            { ""Id"": ""ice"", ""Name"": ""Băng Tâm"", ""Description"": ""Cả đội +20% Tấn công"", ""Bonus"": { ""Atk"": 20 }, ""HealAfterWin"": 0 } ] }";

        Relics.Use(UnityEngine.JsonUtility.FromJson<RelicList>(json).relics);
        var run = DungeonRun.Create(new[] { new OwnedMonster { Id = "a" } }, new[] { "x" }, 1);
        run.relicIds.Add("ice");

        Assert.AreEqual(1, Relics.All.Count);
        Assert.IsNull(Relics.Find("fang"));
        Assert.AreEqual(20, run.TeamBonus().Atk);
    }

    static RelicDef Relic(string id, string name = "Tên", int atk = 10, int heal = 0) =>
        new RelicDef { Id = id, Name = name, Description = "Mô tả", Bonus = new StatBonus { Atk = atk }, HealAfterWin = heal };

    [Test]
    public void BadRelicData_IsRejected_AndTheRelicsInUseStay()
    {
        Assert.Throws<InvalidContentException>(() => Relics.Use(null));
        Assert.Throws<InvalidContentException>(() => Relics.Use(new RelicDef[0]));
        Assert.Throws<InvalidContentException>(() => Relics.Use(new[] { Relic("a"), Relic("a") }));          // same Id twice
        Assert.Throws<InvalidContentException>(() => Relics.Use(new[] { Relic("") }));                       // no Id
        Assert.Throws<InvalidContentException>(() => Relics.Use(new[] { Relic("a", name: " ") }));           // no name
        Assert.Throws<InvalidContentException>(() => Relics.Use(new[] { Relic("a", atk: Relics.MaxBonus + 1) }));
        Assert.Throws<InvalidContentException>(() => Relics.Use(new[] { Relic("a", heal: -1) }));

        Assert.AreEqual(8, Relics.All.Count);
        Assert.IsNotNull(Relics.Find("fang"));
    }

    [Test]
    public void ARelicWithoutABonus_GetsAnEmptyOne()
    {
        Relics.Use(new[] { new RelicDef { Id = "a", Name = "A", Description = "Không gì cả", Bonus = null } });

        Assert.IsNotNull(Relics.Find("a").Bonus);
    }
}
