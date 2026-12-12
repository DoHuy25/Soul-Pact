// Placeholder 3v3 line-up for testing. Replace with MonsterData / SkillData ScriptableObjects later.
using System.Collections.Generic;

public static class SampleRoster
{
    static readonly SkillDef Strike = new SkillDef { Name = "Đánh thường", Power = 60 };
    static readonly SkillDef Quick  = new SkillDef { Name = "Tấn công nhanh", Power = 45, Priority = 1 };
    static readonly SkillDef Storm  = new SkillDef { Name = "Bão lửa", Power = 40, Magic = true, Priority = -1, Target = TargetType.AllEnemies, Anim = "cast" };
    static readonly SkillDef Mend   = new SkillDef { Name = "Hồi máu", Kind = SkillKind.Heal, Power = 40, Target = TargetType.OneAlly, Anim = "cast" };
    static readonly SkillDef Guard  = new SkillDef { Name = "Phòng thủ", Kind = SkillKind.Guard, Priority = 2, Target = TargetType.Self, Anim = "cast" };

    static Monster Warrior(string name, int spd) => new Monster
    { Name = name, MaxHp = 120, Atk = 30, Def = 25, Mag = 10, Res = 15, Spd = spd, Skills = new List<SkillDef> { Strike, Quick, Guard } };

    static Monster Mage(string name, int spd) => new Monster
    { Name = name, MaxHp = 80, Atk = 12, Def = 12, Mag = 35, Res = 25, Spd = spd, Skills = new List<SkillDef> { Strike, Storm, Guard } };

    static Monster Priest(string name, int spd) => new Monster
    { Name = name, MaxHp = 90, Atk = 18, Def = 18, Mag = 28, Res = 28, Spd = spd, Skills = new List<SkillDef> { Strike, Mend, Guard } };

    public static Battle Create() => new Battle(
        new List<Monster> { Warrior("Chiến Binh", 40), Mage("Pháp Sư", 55), Priest("Tư Tế", 50) },
        new List<Monster> { Warrior("Đấu Sĩ địch", 42), Mage("Phù Thủy địch", 52), Priest("Thầy Tu địch", 48) });
}
