using System;

// Where the rules get their dice. The rules ask for numbers through this interface, so a test can
// hand in a fixed sequence and the game hands in the real thing (SystemRandom).
public interface IRandom
{
    int Next();
    int Next(int max);                  // 0 <= n < max
    int Next(int min, int max);         // min <= n < max
}

public sealed class SystemRandom : IRandom
{
    readonly Random random;

    public SystemRandom() { random = new Random(); }
    public SystemRandom(int seed) { random = new Random(seed); }

    public int Next() => random.Next();
    public int Next(int max) => random.Next(max);
    public int Next(int min, int max) => random.Next(min, max);
}
