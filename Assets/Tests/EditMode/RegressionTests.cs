// EditMode regression tests: one per bug of the Bug Log (Docs/5.1-5.3-KiemThu.md), each failing on the
// code before its fix. (B-01 is TurnManagerTests.HpFraction_RoundTrips_ForEveryHpValue.)
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

public class RegressionTests
{
    class MemoryStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool FailMoves;

        public bool Exists(string name) => Files.ContainsKey(name);
        public string Read(string name) => Files[name];
        public void Write(string name, string text) => Files[name] = text;
        public void Delete(string name) => Files.Remove(name);
        public void Move(string from, string to)
        {
            if (FailMoves) throw new IOException("stopped before the swap");
            Files.Add(to, Files[from]);
            Files.Remove(from);
        }
    }

    class JsonSerializer : ISnapshotSerializer
    {
        public string ToText(RunSnapshot s) => UnityEngine.JsonUtility.ToJson(s);
        public RunSnapshot FromText(string text) => UnityEngine.JsonUtility.FromJson<RunSnapshot>(text);
    }

    // B-02: hard mode, every monster fallen, no gold and no free summon: nothing could be done any more.
    [Test]
    public void B02_Hard_WithEveryMonsterFallen_AndNoGold_StillGetsASummon()
    {
        var run = new ArenaRun(new[] { "a", "b" }, Difficulty.Hard);

        run.MarkFallen(run.Roster.ToList());

        Assert.IsTrue(run.CanSummon);
        run.Summon(new[] { "c" }, new SystemRandom(1));
        Assert.AreEqual("c", run.Team.Single().Id);
        Assert.IsFalse(run.CanSummon, "only one summon is given");
    }

    [Test]
    public void B02_Hard_NoGift_WhileAMonsterStands_OrASummonCanBePaid()
    {
        var standing = new ArenaRun(new[] { "a", "b" }, Difficulty.Hard);
        standing.MarkFallen(new[] { standing.Roster[0] });
        Assert.AreEqual(0, standing.FreeSummonsLeft);

        var rich = new ArenaRun(new[] { "a" }, Difficulty.Hard) { Gold = ArenaRun.SummonCost };
        rich.MarkFallen(rich.Roster.ToList());
        Assert.AreEqual(0, rich.FreeSummonsLeft);
    }

    // B-03: dungeon HP went through a float in the save, so 7/25 HP came back as 8/25.
    [Test]
    public void B03_DungeonHp_IsTheSame_AfterSaveAndLoad()
    {
        var run = new ArenaRun(new[] { "a" });
        var member = run.StartDungeon(new[] { "x" }, 1).Party[0];
        var json = new JsonSerializer();
        for (int maxHp = 2; maxHp <= 120; maxHp++)
        {
            var m = new Monster { MaxHp = maxHp, Hp = maxHp - 1 };
            member.Hp = m.HpFraction;

            var loaded = ArenaRun.FromSnapshot(json.FromText(json.ToText(run.ToSnapshot())));
            var after = new Monster { MaxHp = maxHp };
            after.SetHpFraction(loaded.Dungeon.Party[0].Hp);

            Assert.AreEqual(maxHp - 1, after.Hp, $"max HP {maxHp}");
        }
    }

    // B-04: a save stopped between deleting the old file and renaming the new one left only the temp
    // file, and the slot showed as empty.
    [Test]
    public void B04_SaveStoppedBeforeTheSwap_IsStillThere()
    {
        var storage = new MemoryStorage();
        var slots = new SaveSlots(storage, new JsonSerializer());
        slots.Save(1, new ArenaRun(new[] { "a" }) { Gold = 10 });
        storage.FailMoves = true;
        Assert.Throws<IOException>(() => slots.Save(1, new ArenaRun(new[] { "a" }) { Gold = 20 }));
        storage.FailMoves = false;

        Assert.AreEqual(SlotStatus.Ready, slots.Status(1, null, out var run));
        Assert.AreEqual(20, run.Gold);
    }

    [Test]
    public void B04_DeletedSlot_DoesNotComeBackFromATempFile()
    {
        var storage = new MemoryStorage();
        var slots = new SaveSlots(storage, new JsonSerializer());
        slots.Save(1, new ArenaRun(new[] { "a" }));
        storage.Files[SaveSlots.FileName(1) + ".tmp"] = storage.Files[SaveSlots.FileName(1)];

        slots.Delete(1);

        Assert.AreEqual(SlotStatus.Empty, slots.Status(1, null, out _));
    }
}
