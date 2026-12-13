using UnityEngine;

// One skill, editable in the Inspector. Converted to the battle logic's SkillDef at fight time.
[CreateAssetMenu(menuName = "Game/Skill")]
public class SkillData : ScriptableObject
{
    public string displayName = "Đánh thường";
    public SkillKind kind = SkillKind.Damage;
    public TargetType target = TargetType.OneEnemy;
    public int power = 60;            // damage or healing
    public bool magic;                // damage: true = MAG vs RES, false = ATK vs DEF
    [Range(-3, 3)] public int priority;
    [Header("Stat skills only")]
    public StatType stat;
    [Range(-3, 3)] public int stages; // + raises, - lowers
    public string anim = "attack";    // animation clip to play ("attack" or "cast")
    [Range(0, Monster.MaxEnergy)] public int cost;   // soul energy it spends
    public Element element;           // damage: element matchup (None = neutral)
    public bool ranged;               // reaches the back row even from a melee monster
    [Header("Timed state left on targets")]
    public StatusType status;
    [Range(0, Monster.MaxStatusTurns)] public int turns;

    public SkillDef ToDef() => new SkillDef
    {
        Name = displayName,
        Kind = kind,
        Target = target,
        Power = power,
        Magic = magic,
        Priority = priority,
        Stat = stat,
        Stages = stages,
        Anim = anim,
        Cost = cost,
        Element = element,
        Ranged = ranged,
        Status = status,
        Turns = turns,
    };
}
