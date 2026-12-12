// The rules take their dice through IRandom, so a test can fix every roll (Stub for DIP).
using System.Collections.Generic;
using NUnit.Framework;

public class RandomInjectionTests
{
    // Always returns the same number (clamped into the asked range): a stub for IRandom.
    class FixedRandom : IRandom
    {
        readonly int value;
        public FixedRandom(int value) { this.value = value; }
        public int Next() => value;
        public int Next(int max) => System.Math.Min(value, max - 1);
        public int Next(int min, int max) => System.Math.Max(min, System.Math.Min(value, max - 1));
    }

    static Monster Mon(string name) => new Monster
    {
        Name = name, MaxHp = 100, Atk = 30, Def = 30, Mag = 30, Res = 30, Spd = 50,
        Skills = new List<SkillDef> { new SkillDef { Name = "Strike", Power = 60 } },
    };

    [Test]
    public void Battle_UsesTheDiceItWasGiven()
    {
        var b = new Battle(new List<Monster> { Mon("a") }, new List<Monster> { Mon("b") }, new FixedRandom(2));
        Assert.AreEqual(2, b.Roll(10));
        Assert.AreEqual(0, new Battle(new List<Monster> { Mon("c") }, new List<Monster> { Mon("d") }, new FixedRandom(0)).Roll(10));
    }

    [Test]
    public void Battle_RefusesMissingDice()
    {
        Assert.Throws<System.ArgumentNullException>(() =>
            new Battle(new List<Monster> { Mon("a") }, new List<Monster> { Mon("b") }, (IRandom)null));
    }

    [Test]
    public void Opponent_IsTheSame_WhenTheDiceAreTheSame()
    {
        var species = new[] { "x", "y", "z" };
        var a = Ranks.Opponent(0, species, new FixedRandom(1));
        var b = Ranks.Opponent(0, species, new FixedRandom(1));
        Assert.AreEqual(a.Name, b.Name);
        Assert.AreEqual(a.Team.Count, b.Team.Count);
    }

    [Test]
    public void SystemRandom_SameSeed_SameNumbers()
    {
        var a = new SystemRandom(7);
        var b = new SystemRandom(7);
        for (int i = 0; i < 20; i++) Assert.AreEqual(a.Next(100), b.Next(100));
    }
}
