using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One monster species: name, level-1 stats, skills and animations.
// Stats grow 8% per level (see Leveling).
[CreateAssetMenu(menuName = "Game/Monster")]
public class MonsterData : ScriptableObject
{
    public string id;                 // same as the sprite folder, e.g. "f1_bromemk2"
    public string displayName;

    [Header("Level 1 stats")]
    public int hp = 100;
    public int atk = 25;
    public int def = 25;
    public int mag = 25;
    public int res = 25;
    [Range(1, 100)] public int spd = 50;

    public Element element;           // None = neutral
    public SkillData[] skills = new SkillData[0];

    [Header("Animations (filled by Tools > Build Game Data and Lobby)")]
    public List<UnitSpriteAnimator.Clip> clips = new List<UnitSpriteAnimator.Clip>();

    public Sprite IdleFrame
    {
        get
        {
            var idle = clips.Find(c => c.name == "idle");
            return idle != null && idle.frames != null && idle.frames.Length > 0 ? idle.frames[0] : null;
        }
    }

    // statPercent scales HP/ATK/DEF/MAG/RES (dungeon monsters are weaker than summoners' ones);
    // bonus is the dungeon party's relic bonus, in percent per stat.
    public Monster CreateMonster(int level, StatBonus bonus = null, int statPercent = 100)
    {
        level = Mathf.Max(1, level);
        var b = bonus ?? new StatBonus();
        var skillDefs = skills.Where(s => s != null).Select(s => s.ToDef()).ToList();
        if (skillDefs.Count == 0) skillDefs.Add(new SkillDef { Name = "Đánh thường", Power = 60 });
        int Stat(int baseStat, int relic) =>
            Mathf.Max(1, StatBonus.Apply(StatBonus.Apply(Leveling.Scale(baseStat, level), statPercent - 100), relic));
        var m = new Monster
        {
            Name = displayName,
            Level = level,
            MaxHp = Stat(hp, b.Hp),
            Atk = Stat(atk, b.Atk),
            Def = Stat(def, b.Def),
            Mag = Stat(mag, b.Mag),
            Res = Stat(res, b.Res),
            Spd = Mathf.Min(Leveling.MaxSpeed, Mathf.Max(1, StatBonus.Apply(Leveling.Scale(spd, level), b.Spd))),
            Skills = skillDefs,
            Element = element,
        };
        m.Hp = m.MaxHp;
        m.PactSkill = PactSkills.For(element, m.Mag >= m.Atk);
        return m;
    }
}
