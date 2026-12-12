// EditMode tests for the game's exceptions (GameExceptions.cs): broken saves, illegal battle
// actions, the round limit that prevents endless battles, and the save slots with a fake storage.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

public class ErrorHandlingTests
{
    // ---------- Fakes for SaveSlots ----------

    // Files kept in memory; can be told to fail on write (disk full).
    class MemoryStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool FailWrites;

        public bool Exists(string name) => Files.ContainsKey(name);
        public string Read(string name) =>
            Files.TryGetValue(name, out var text) ? text : throw new FileNotFoundException(name);
        public void Write(string name, string text)
        {
            if (FailWrites) throw new IOException("disk full");
            Files[name] = text;
        }
        public void Delete(string name) => Files.Remove(name);
        public void Move(string from, string to)
        {
            if (Files.ContainsKey(to)) throw new IOException($"{to} exists");
            Files[to] = Read(from);
            Files.Remove(from);
        }
    }

    class JsonSerializer : ISnapshotSerializer
    {
        public string ToText(RunSnapshot s) => UnityEngine.JsonUtility.ToJson(s);
        public RunSnapshot FromText(string text) => UnityEngine.JsonUtility.FromJson<RunSnapshot>(text);
    }

    static ArenaRun NewRun() => new ArenaRun(new[] { "a", "b", "c" }) { Gold = 77 };

    // ---------- Exception tree ----------

    [Test]
    public void Exceptions_FormOneTree_AndHavePlayerMessages()
    {
        GameException[] all =
        {
            new SaveCorruptedException("x", 2),
            new InvalidBalanceException("lossPoints", "không được âm"),
            new GameRuleException("x"),
            new InvalidActionException("x"),
        };
        foreach (var e in all) Assert.IsFalse(string.IsNullOrEmpty(e.PlayerMessage), e.GetType().Name);
        Assert.IsInstanceOf<GameRuleException>(new InvalidActionException("x"));
        StringAssert.Contains("File 2", new SaveCorruptedException("x", 2).PlayerMessage);
    }

    // ---------- Broken snapshots ----------

    [Test]
    public void Snapshot_WithNothingUsable_IsCorrupted()
    {
        Assert.Throws<SaveCorruptedException>(() => ArenaRun.FromSnapshot(null));
        Assert.Throws<SaveCorruptedException>(() => ArenaRun.FromSnapshot(new RunSnapshot { roster = null }));

        var newer = NewRun().ToSnapshot();
        newer.version = RunSnapshot.CurrentVersion + 1;
        var e = Assert.Throws<SaveCorruptedException>(() => ArenaRun.FromSnapshot(newer));
        StringAssert.Contains("newer", e.Reason);
    }

    // ---------- Save slots (fake storage) ----------

    [Test]
    public void SaveSlots_RoundTrip()
    {
        var slots = new SaveSlots(new MemoryStorage(), new JsonSerializer());
        slots.Save(2, NewRun());

        var loaded = slots.Load(2);

        Assert.AreEqual(77, loaded.Gold);
        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, loaded.Roster.Select(m => m.Id).ToList());
        Assert.AreEqual(SlotStatus.Empty, slots.Status(1, null, out _));
        Assert.AreEqual(SlotStatus.Ready, slots.Status(2, null, out _));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("{ this is not json")]
    [TestCase("{\"version\": 99, \"roster\": []}")]
    public void SaveSlots_BrokenFile_IsCorrupted_NotACrash(string text)
    {
        var storage = new MemoryStorage();
        storage.Files[SaveSlots.FileName(1)] = text;
        var slots = new SaveSlots(storage, new JsonSerializer());

        var e = Assert.Throws<SaveCorruptedException>(() => slots.Load(1));

        Assert.AreEqual(1, e.Slot);
        Assert.AreEqual(SlotStatus.Corrupted, slots.Status(1, null, out var run));
        Assert.IsNull(run);
    }

    [Test]
    public void SaveSlots_BrokenFile_IsSetAside_AndNotOverwritten()
    {
        var storage = new MemoryStorage();
        storage.Files[SaveSlots.FileName(3)] = "garbage";
        var slots = new SaveSlots(storage, new JsonSerializer());

        slots.SetAside(3);
        slots.Save(3, NewRun());

        Assert.AreEqual("garbage", storage.Files[SaveSlots.CorruptName(3)]);
        Assert.AreEqual(77, slots.Load(3).Gold);
    }

    [Test]
    public void SaveSlots_FailedWrite_KeepsTheOldSave()
    {
        var storage = new MemoryStorage();
        var slots = new SaveSlots(storage, new JsonSerializer());
        slots.Save(1, NewRun());
        storage.FailWrites = true;

        var changed = NewRun();
        changed.Gold = 5;
        Assert.Throws<IOException>(() => slots.Save(1, changed));

        Assert.AreEqual(77, slots.Load(1).Gold);
    }

    [TestCase(0)]
    [TestCase(SaveSlots.Count + 1)]
    public void SaveSlots_OnlyHaveSlotsOneToThree(int slot)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SaveSlots.FileName(slot));
    }

    // ---------- Battle: illegal actions ----------

    static Monster Mon(string name, params SkillDef[] skills) =>
        new Monster
        {
            Name = name, MaxHp = 100, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = 50,
            Skills = skills.Length > 0 ? skills.ToList() : new List<SkillDef> { new SkillDef { Name = "Strike", Power = 60 } },
        };

    static BattleAction Act(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    [Test]
    public void Battle_RejectsActionsAgainstTheRules_WithoutChangingAnything()
    {
        var p = Mon("p");
        var ally = Mon("ally");
        var e = Mon("e");
        var outsider = Mon("outsider");
        var b = new Battle(new List<Monster> { p, ally }, new List<Monster> { e }, 1);
        var heal = new SkillDef { Name = "Heal", Kind = SkillKind.Heal, Target = TargetType.OneAlly, Power = 40 };

        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(p, null, e) }));
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(outsider, p.Skills[0], e) }));
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(p, p.Skills[0], outsider) }));
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(p, p.Skills[0], ally) }));   // attack own team
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(p, heal, e) }));             // heal the enemy
        // a valid action in the same round is not played either: the round is checked before anything happens
        Assert.Throws<InvalidActionException>(() =>
            b.ResolveRound(new List<BattleAction> { Act(e, e.Skills[0], p), Act(p, p.Skills[0], ally) }));

        Assert.AreEqual(100, p.Hp);
        Assert.AreEqual(100, ally.Hp);
        Assert.AreEqual(0, b.Round);
    }

    [Test]
    public void Battle_CannotGoOn_AfterItIsWon()
    {
        var p = Mon("p");
        var e = Mon("e");
        var b = new Battle(new List<Monster> { p }, new List<Monster> { e }, 1);
        e.Hp = 0;

        Assert.AreEqual(0, b.Winner);
        Assert.Throws<InvalidActionException>(() => b.ResolveRound(new List<BattleAction> { Act(p, p.Skills[0], e) }));
    }

    // ---------- Battle: no endless fights ----------

    static readonly SkillDef GuardOnly = new SkillDef { Name = "Guard", Kind = SkillKind.Guard, Target = TargetType.Self };

    static Battle Stalemate(out Monster p, out Monster e)
    {
        p = Mon("p", GuardOnly);
        e = Mon("e", GuardOnly);
        var b = new Battle(new List<Monster> { p }, new List<Monster> { e }, 1);
        return b;
    }

    static void PlayUntilOver(Battle b, Monster p, Monster e)
    {
        int guard = 0;
        while (b.Winner < 0 && guard++ < 1000)
            b.ResolveRound(new List<BattleAction> { Act(p, GuardOnly), Act(e, GuardOnly) });
    }

    [Test]
    public void RoundLimit_EndsAStalemate_MoreHpLeftWins()
    {
        var b = Stalemate(out var p, out var e);
        e.Hp = 60;   // player 100%, enemy 60%

        PlayUntilOver(b, p, e);

        Assert.AreEqual(Battle.MaxRounds, b.Round);
        Assert.IsTrue(b.TimedOut);
        Assert.AreEqual(0, b.Winner);
    }

    [Test]
    public void RoundLimit_TieGoesToTheEnemy()
    {
        var b = Stalemate(out var p, out var e);

        PlayUntilOver(b, p, e);

        Assert.AreEqual(1, b.Winner);
    }

    [Test]
    public void RoundLimit_NotReachedYet_StillFighting()
    {
        var b = Stalemate(out var p, out var e);
        for (int i = 0; i < Battle.MaxRounds - 1; i++)
            b.ResolveRound(new List<BattleAction> { Act(p, GuardOnly), Act(e, GuardOnly) });

        Assert.AreEqual(-1, b.Winner);
        Assert.IsFalse(b.TimedOut);
    }

    // ---------- Dungeon ----------

    [Test]
    public void Dungeon_WithoutMonsters_IsARuleError()
    {
        Assert.Throws<GameRuleException>(() => DungeonRun.Create(new List<OwnedMonster>(), new[] { "x" }));
        Assert.Throws<GameRuleException>(() => DungeonRun.Create(new[] { new OwnedMonster { Id = "a" } }, new string[0]));
    }
}
