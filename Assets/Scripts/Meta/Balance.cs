// Balance numbers in one place, read from StreamingAssets/balance.json at start (GameSession),
// so they can be tuned without recompiling. The defaults below are the shipped values; a missing
// or broken file keeps them. Field names are the JSON keys (Unity's JsonUtility).
using System;
using System.Linq;

[Serializable]
public class BalanceConfig
{
    // ---- Levels and EXP ----
    public double growthPerLevel = 0.08;   // +8% to every stat per level
    public int expBase = 60;               // EXP from level 1 to 2
    public int expPerLevel = 30;           // every level after needs this much more
    public int winExpBase = 30;            // EXP for a win: winExpBase + winExpPerLevel * enemy level
    public int winExpPerLevel = 20;

    // ---- Summons ----
    public int freeSummons = 3;
    public int summonCost = 150;

    // ---- Ranked arena ----
    public int pointsPerSurvivor = 10;     // win: RP per monster still standing
    public int lossPoints = 20;            // loss: RP taken (never below the tier)
    public int enemyStatBase = 95;         // enemy stats at Đồng III, in percent
    public int enemyStatMaxBonus = 40;     // +1% per division, at most this much
    // Enemy AI per tier: Đồng, Bạc, Vàng, Bạch Kim, Kim Cương, Cao Thủ, Huyền Thoại (the last entry
    // also covers anything above). Ids: random, aggressive, tactical.
    public string[] aiByTier = { "random", "aggressive", "aggressive", "tactical", "tactical", "tactical", "tactical" };

    // ---- Dungeon ----
    public double restHeal = 0.6;          // rest node: fraction of max HP back, fainted monsters too
    public int normalStats = 60, eliteStats = 80, bossStats = 85;   // enemy stats in percent
    public int growthPerFloor = 2;         // +2% enemy stats per floor (battles and elites)
    public int bossLeadLevels = 2;         // the boss's lead monster is this many levels above the party
    public int battleWeight = 50, treasureWeight = 20, eliteWeight = 15, restWeight = 25;   // node odds (floor 2+)
    public int eliteExpPercent = 150, bossExpPercent = 200;
    public int battleGold = 20, eliteGold = 60, goldPerFloor = 4, bossGold = 150;
    public string battleAi = "random", eliteAi = "aggressive", bossAi = "tactical";

    public string AiForTier(int tier) =>
        aiByTier[Math.Max(0, Math.Min(tier, aiByTier.Length - 1))];

    // Throws InvalidBalanceException naming the first bad value.
    public void Validate()
    {
        void Check(bool ok, string field, string rule)
        {
            if (!ok) throw new InvalidBalanceException(field, rule);
        }
        Check(growthPerLevel >= 0 && growthPerLevel <= 1, nameof(growthPerLevel), "phải trong 0..1");
        Check(expBase > 0, nameof(expBase), "phải > 0");
        Check(expPerLevel >= 0, nameof(expPerLevel), "không được âm");
        Check(winExpBase >= 0 && winExpPerLevel >= 0, nameof(winExpBase), "winExp không được âm");
        Check(freeSummons >= 0, nameof(freeSummons), "không được âm");
        Check(summonCost >= 0, nameof(summonCost), "không được âm");
        Check(pointsPerSurvivor >= 0, nameof(pointsPerSurvivor), "không được âm");
        Check(lossPoints >= 0, nameof(lossPoints), "không được âm");
        Check(enemyStatBase > 0, nameof(enemyStatBase), "phải > 0");
        Check(enemyStatMaxBonus >= 0, nameof(enemyStatMaxBonus), "không được âm");
        Check(aiByTier != null && aiByTier.Length > 0 && aiByTier.All(a => !string.IsNullOrEmpty(a)), nameof(aiByTier), "cần ít nhất 1 AI, không để trống");
        Check(restHeal >= 0 && restHeal <= 1, nameof(restHeal), "phải trong 0..1");
        Check(normalStats > 0 && eliteStats > 0 && bossStats > 0, nameof(normalStats), "chỉ số địch hầm ngục phải > 0");
        Check(growthPerFloor >= 0 && bossLeadLevels >= 0, nameof(growthPerFloor), "không được âm");
        Check(battleWeight >= 0 && treasureWeight >= 0 && eliteWeight >= 0 && restWeight >= 0, nameof(battleWeight), "tỉ lệ ô không được âm");
        Check(battleWeight + treasureWeight > 0, nameof(battleWeight), "battleWeight + treasureWeight phải > 0");
        Check(eliteExpPercent >= 0 && bossExpPercent >= 0, nameof(eliteExpPercent), "không được âm");
        Check(battleGold >= 0 && eliteGold >= 0 && goldPerFloor >= 0 && bossGold >= 0, nameof(battleGold), "vàng không được âm");
        Check(!string.IsNullOrEmpty(battleAi) && !string.IsNullOrEmpty(eliteAi) && !string.IsNullOrEmpty(bossAi), nameof(battleAi), "AI hầm ngục không được trống");
    }
}

public static class Balance
{
    public static BalanceConfig Config { get; private set; } = new BalanceConfig();

    // Uses a config after checking it (InvalidBalanceException if a value is out of range).
    public static void Use(BalanceConfig config)
    {
        if (config == null) throw new ArgumentNullException(nameof(config));
        config.Validate();
        Config = config;
    }

    public static void Reset() => Config = new BalanceConfig();
}
