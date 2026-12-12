// EditMode tests for encapsulation (rubric 4.4): what other code can't do to an entity. Every
// collection handed out is read-only, values are checked when set, and the rules of an aggregate
// can only be changed through its methods.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class EncapsulationTests
{
    static Monster Mon(string name) => new Monster
    {
        Name = name, MaxHp = 100, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = 50,
        Skills = new List<SkillDef> { new SkillDef { Name = "Strike", Power = 60 } },
    };

    // ---------- Monster ----------

    [Test]
    public void LoweringMaxHp_LowersHpWithIt()
    {
        var m = Mon("m");
        m.Hp = 90;

        m.MaxHp = 40;

        Assert.AreEqual(40, m.Hp);
    }

    [Test]
    public void MaxHpAndStats_MustBeAtLeastOne()
    {
        var m = Mon("m");

        Assert.Throws<ArgumentOutOfRangeException>(() => m.MaxHp = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.Atk = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.Def = -3);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.Spd = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.Level = 0);
        Assert.AreEqual(100, m.MaxHp);   // nothing changed
    }

    [Test]
    public void Skills_CanOnlyBeReadFromOutside()
    {
        var list = new List<SkillDef> { new SkillDef { Name = "A" } };
        var m = new Monster { Name = "m", Skills = list };

        list.Add(new SkillDef { Name = "B" });   // the list given is copied

        Assert.AreEqual(1, m.Skills.Count);
        Assert.Throws<NotSupportedException>(() => ((IList<SkillDef>)m.Skills).Add(new SkillDef()));
        Assert.Throws<ArgumentNullException>(() => m.Skills = null);
        Assert.Throws<ArgumentException>(() => m.Skills = new List<SkillDef> { null });
    }

    // ---------- Battle ----------

    [Test]
    public void BattleTeams_AreFixedWhenTheBattleStarts()
    {
        var p = Mon("p");
        var e = Mon("e");
        var players = new List<Monster> { p };
        var b = new Battle(players, new List<Monster> { e }, 1);

        players.Add(Mon("late"));                // too late to join

        Assert.AreEqual(1, b.Teams[0].Count);
        Assert.Throws<NotSupportedException>(() => ((IList<Monster>)b.Teams[1]).Add(Mon("x")));
        Assert.Throws<NotSupportedException>(() => ((IList<IReadOnlyList<Monster>>)b.Teams)[0] = new List<Monster>());
    }

    [Test]
    public void ABattle_RefusesBadTeams_AndANullAI()
    {
        var p = Mon("p");

        Assert.Throws<ArgumentNullException>(() => new Battle(null, new List<Monster> { Mon("e") }));
        Assert.Throws<ArgumentException>(() => new Battle(new List<Monster> { p }, new List<Monster> { null }));
        Assert.Throws<ArgumentException>(() => new Battle(new List<Monster> { p }, new List<Monster> { p }));   // on both sides
        var b = new Battle(new List<Monster> { p }, new List<Monster> { Mon("e") });
        Assert.Throws<ArgumentNullException>(() => b.EnemyAI = null);
    }

    // ---------- Arena run ----------

    [Test]
    public void RosterAndTeam_ChangeOnlyThroughTheRun()
    {
        var run = new ArenaRun(new[] { "a", "b", "c", "d" });

        Assert.Throws<NotSupportedException>(() => ((IList<OwnedMonster>)run.Team).Add(run.Roster[3]));
        Assert.Throws<NotSupportedException>(() => ((IList<OwnedMonster>)run.Roster).Clear());
        Assert.AreEqual(ArenaRun.TeamSize, run.Team.Count);
        Assert.IsFalse(run.ToggleTeam(run.Roster[3]));      // the rule: at most 3
        Assert.IsFalse(run.ToggleTeam(null));
    }

    [Test]
    public void RecruitingAnOwnedSpecies_AddsNoCopy_ButGivesExp()
    {
        var run = new ArenaRun(new[] { "a", "b", "c" });
        var a = run.Roster[0];

        var got = run.AddToRoster(new Recruit { Id = "a", Level = 9 });

        Assert.AreSame(a, got);
        Assert.AreEqual(3, run.Roster.Count);
        Assert.AreEqual(1, run.Roster.Count(m => m.Id == "a"));
        Assert.AreEqual(2, a.Level);                         // DuplicateExp: a whole level's worth
    }

    [Test]
    public void RecruitingAFallenSpecies_BringsItBack()
    {
        var run = new ArenaRun(new[] { "a", "b", "c" }, Difficulty.Hard);
        var a = run.Roster[0];
        run.MarkFallen(new[] { a });
        Assert.IsFalse(run.Team.Contains(a));

        run.AddToRoster(new Recruit { Id = "a" });

        Assert.IsTrue(a.CanFight);
        Assert.IsTrue(run.Team.Contains(a));
        Assert.AreEqual(3, run.Roster.Count);
    }

    // ---------- Dungeon ----------

    [Test]
    public void DungeonLists_AreReadOnly()
    {
        var d = new ArenaRun(new[] { "a", "b", "c" }).StartDungeon(new[] { "x" }, 1);

        Assert.Throws<NotSupportedException>(() => ((IList<DungeonMember>)d.Party).RemoveAt(0));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)d.RelicIds).Add("fang"));
        Assert.Throws<NotSupportedException>(() => ((IList<DungeonNode>)d.Map[0]).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<int>)d.Map[0][0].Next).Add(99));
        Assert.IsFalse(d.Enter(d.Boss));                    // the rule: only linked nodes
    }
}
