// Tools > Build Game Data and Lobby
//   Creates missing game data and the Lobby scene. Existing assets keep your Inspector edits;
//   only the monsters' animations are refreshed from the sprite JSON files.
// Tools > Reset Game Data To Defaults
//   Same, but also overwrites every skill, monster and opponent with the values below
//   (use it after the defaults change, e.g. the M4 balance pass).
//
// Outputs:
//  - Assets/Data/Skills, Monsters
//  - Assets/Resources/GameDatabase.asset (rebuilt every run)
//  - Assets/Scenes/MainMenu.unity, Lobby.unity and Dungeon.unity (created if missing)
//  - Build Settings (MainMenu, Lobby, arena, Dungeon) and the product name shown in the window title
// Monsters from the unit pack (Tools > Import Unit Pack) take their names, stats and skills from
// MonsterCatalog.cs. Any other character folder under Assets/Sprites/Units becomes a monster
// with balanced default stats.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameDataBuilder
{
    const string DataRoot = "Assets/Data";
    const string UnitsRoot = "Assets/Sprites/Units";
    const string DatabasePath = "Assets/Resources/GameDatabase.asset";
    const string MenuPath = "Assets/Scenes/MainMenu.unity";
    const string LobbyPath = "Assets/Scenes/Lobby.unity";
    const string ArenaPath = "Assets/Scenes/SampleScene.unity";
    const string DungeonPath = "Assets/Scenes/Dungeon.unity";

    class SkillSpec
    {
        public string Key, Name, Anim = "cast";
        public SkillKind Kind;
        public TargetType Target;
        public int Power, Priority, Stages;
        public bool Magic;
        public StatType Stat;
    }

    static SkillSpec Damage(string key, string name, TargetType target, int power, bool magic, int priority, string anim) =>
        new SkillSpec { Key = key, Name = name, Kind = SkillKind.Damage, Target = target, Power = power, Magic = magic, Priority = priority, Anim = anim };

    static SkillSpec Support(string key, string name, SkillKind kind, TargetType target, int power, int priority) =>
        new SkillSpec { Key = key, Name = name, Kind = kind, Target = target, Power = power, Magic = true, Priority = priority };

    static SkillSpec StatSkill(string key, string name, TargetType target, StatType stat, int stages) =>
        new SkillSpec { Key = key, Name = name, Kind = SkillKind.Stat, Target = target, Stat = stat, Stages = stages };

    // Balanced with a simulation of 20,000 random 3v3 battles at equal level:
    // every monster wins 48-52% of the battles it takes part in.
    static readonly SkillSpec[] Skills =
    {
        Damage("strike",       "Đánh thường",    TargetType.OneEnemy,   60, false,  0, "attack"),
        Damage("quick",        "Tấn công nhanh", TargetType.OneEnemy,   45, false,  1, "attack"),
        Damage("whirl",        "Chém xoáy",      TargetType.AllEnemies, 32, false, -1, "attack"),
        Damage("bolt",         "Sét đánh",       TargetType.OneEnemy,   62, true,   0, "cast"),
        Damage("thunderstorm", "Bão sét",        TargetType.AllEnemies, 40, true,  -1, "cast"),
        Damage("firewhip",     "Roi lửa",        TargetType.OneEnemy,   56, true,   0, "attack"),
        Damage("firestorm",    "Bão lửa",        TargetType.AllEnemies, 34, true,  -1, "cast"),
        Damage("stomp",        "Dậm đất",        TargetType.AllEnemies, 26, false, -1, "attack"),
        Damage("iceshard",     "Băng tiễn",      TargetType.OneEnemy,   52, true,   0, "cast"),
        Support("guard",       "Phòng thủ",      SkillKind.Guard, TargetType.Self,       0,  2),
        Support("taunt",       "Khiêu khích",    SkillKind.Taunt, TargetType.Self,       0,  2),
        Support("heal",        "Hồi máu",        SkillKind.Heal,  TargetType.OneAlly,   45,  0),
        Support("healrain",    "Mưa hồi phục",   SkillKind.Heal,  TargetType.AllAllies, 28, -1),
        StatSkill("ironwall",  "Giáp sắt",       TargetType.Self,       StatType.Def,  2),
        StatSkill("rage",      "Cuồng nộ",       TargetType.Self,       StatType.Atk,  2),
        StatSkill("focus",     "Tập trung",      TargetType.Self,       StatType.Mag,  2),
        StatSkill("paralyze",  "Tê liệt",        TargetType.OneEnemy,   StatType.Spd, -2),
        StatSkill("meltarmor", "Thiêu giáp",     TargetType.OneEnemy,   StatType.Def, -2),
        StatSkill("roar",      "Gầm thét",       TargetType.AllEnemies, StatType.Atk, -1),
        StatSkill("tailwind",  "Gió băng",       TargetType.AllAllies,  StatType.Spd,  1),
        // Elements for the unit pack (Tools/unit_pack): same strength as firewhip / firestorm.
        Damage("shadowbolt",   "Cầu bóng tối",   TargetType.OneEnemy,   56, true,   0, "cast"),
        Damage("nightfall",    "Màn đêm",        TargetType.AllEnemies, 35, true,  -1, "cast"),
        Damage("holylight",    "Thánh quang",    TargetType.OneEnemy,   56, true,   0, "cast"),
        Damage("radiance",     "Hào quang",      TargetType.AllEnemies, 35, true,  -1, "cast"),
        Damage("thornlash",    "Roi gai",        TargetType.OneEnemy,   56, true,   0, "attack"),
        Damage("blizzard",     "Bão tuyết",      TargetType.AllEnemies, 35, true,  -1, "cast"),
    };

    static readonly (string id, string name, int hp, int atk, int def, int mag, int res, int spd, string[] skills)[] Monsters =
    {
        ("f1_bromemk2",           "Brome Mk II",       140, 32, 30, 10, 22, 38, new[] { "strike", "taunt", "ironwall", "quick" }),
        ("f2_tier2general",       "Reaper General", 105, 34, 20, 14, 16, 52, new[] { "strike", "whirl", "rage", "quick" }),
        ("f3_grandmasternoshrak", "Grandmaster Noshrak",         100, 12, 18, 42, 30, 58, new[] { "bolt", "thunderstorm", "paralyze", "focus" }),
        ("f4_maehvmk2",           "Maehv Mk II",         110, 32, 22, 26, 20, 46, new[] { "firewhip", "firestorm", "meltarmor", "strike" }),
        ("f5_megabrontodon",      "Mega Brontodon",    140, 28, 34,  8, 24, 24, new[] { "strike", "stomp", "taunt", "roar" }),
        ("f6_greatwhitenorth",    "Great White North",        95, 18, 18, 30, 30, 54, new[] { "iceshard", "heal", "healrain", "tailwind" }),
    };

    static readonly string[] Starters = { "f1_bromemk2", "f2_tier2general", "f3_grandmasternoshrak" };

    [MenuItem("Tools/Build Game Data and Lobby")]
    static void BuildKeepEdits() => Build(false);

    [MenuItem("Tools/Reset Game Data To Defaults")]
    static void BuildReset()
    {
        if (EditorUtility.DisplayDialog("Reset game data",
                "Overwrite every skill and monster in Assets/Data with the default values? Inspector edits will be lost.",
                "Reset", "Cancel"))
            Build(true);
    }

    // Copies the display names from the catalog onto the monster assets that already exist.
    // Runs after every script reload (MonsterNameSync), so renaming in the catalog is enough.
    public static void SyncMonsterNames()
    {
        var names = Monsters.Concat(MonsterCatalog.Entries).GroupBy(m => m.id).ToDictionary(g => g.Key, g => g.First().name);
        int changed = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:MonsterData", new[] { DataRoot }))
        {
            var asset = AssetDatabase.LoadAssetAtPath<MonsterData>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null || string.IsNullOrEmpty(asset.id)) continue;
            bool rename = names.TryGetValue(asset.id, out var name) && asset.displayName != name;
            bool setElement = asset.element == Element.None && MonsterElements.ById.ContainsKey(asset.id);
            if (!rename && !setElement) continue;
            if (rename) asset.displayName = name;
            if (setElement) asset.element = MonsterElements.ById[asset.id];
            EditorUtility.SetDirty(asset);
            changed++;
        }
        if (changed > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameDataBuilder] Updated the name or element of {changed} monsters from the catalog.");
        }
    }

    // Soul energy a skill costs: plain single hits and guarding are free, area attacks and team-wide
    // heals cost 2, everything else (single heals, taunt, stat changes) costs 1.
    static readonly Dictionary<string, Element> SkillElements = new Dictionary<string, Element>
    {
        { "firewhip", Element.Fire },        { "firestorm", Element.Fire },
        { "iceshard", Element.Water },       { "blizzard", Element.Water },
        { "thornlash", Element.Wood },
        { "bolt", Element.Lightning },       { "thunderstorm", Element.Lightning },
        { "holylight", Element.Light },      { "radiance", Element.Light },
        { "shadowbolt", Element.Dark },      { "nightfall", Element.Dark },
    };

    // Skills that shoot from afar, so they reach the back row whoever uses them.
    static readonly HashSet<string> RangedSkills = new HashSet<string> { "iceshard", "bolt", "shadowbolt", "holylight" };

    // Timed states the skills leave on their targets (see StatusType).
    static readonly Dictionary<string, (StatusType status, int turns)> Riders = new Dictionary<string, (StatusType, int)>
    {
        { "firewhip", (StatusType.Burn, 3) },   { "firestorm", (StatusType.Burn, 2) },
        { "thornlash", (StatusType.Poison, 4) }, { "nightfall", (StatusType.Poison, 3) },
        { "paralyze", (StatusType.Stun, 1) },    { "ironwall", (StatusType.Shield, 3) },
        { "healrain", (StatusType.Regen, 3) },   { "heal", (StatusType.Cleanse, 1) },
    };

    static int CostOf(SkillSpec s)
    {
        bool area = s.Target == TargetType.AllEnemies || s.Target == TargetType.AllAllies;
        switch (s.Kind)
        {
            case SkillKind.Damage: return area ? 2 : 0;
            case SkillKind.Guard: return 0;
            case SkillKind.Heal: return area ? 2 : 1;
            default: return 1;
        }
    }

    public static void Build(bool reset)
    {
        var skills = new Dictionary<string, SkillData>();
        foreach (var s in Skills)
        {
            var asset = LoadOrCreate<SkillData>($"{DataRoot}/Skills/{s.Key}.asset", out bool created);
            if (created || reset)
            {
                asset.displayName = s.Name;
                asset.kind = s.Kind;
                asset.target = s.Target;
                asset.power = s.Power;
                asset.magic = s.Magic;
                asset.priority = s.Priority;
                asset.stat = s.Stat;
                asset.stages = s.Stages;
                asset.anim = s.Anim;
                asset.cost = CostOf(s);
                Riders.TryGetValue(s.Key, out var rider);
                asset.status = rider.status;
                asset.element = SkillElements.TryGetValue(s.Key, out var el) ? el : Element.None;
                asset.ranged = RangedSkills.Contains(s.Key);
                asset.turns = rider.turns;
                EditorUtility.SetDirty(asset);
            }
            skills[s.Key] = asset;
        }

        var monsters = new Dictionary<string, MonsterData>();
        if (Directory.Exists(UnitsRoot))
        {
            foreach (var json in Directory.GetFiles(UnitsRoot, "*.json", SearchOption.AllDirectories).OrderBy(p => p))
            {
                string id = Path.GetFileNameWithoutExtension(json);
                var clips = UnitBuilder.LoadClips(json);
                if (!clips.Any(c => c.name == "idle"))
                {
                    Debug.LogWarning($"[GameDataBuilder] {id}: no sliced 'idle' animation, skipped. Run Tools > Slice Sprite Sheets From JSON first.");
                    continue;
                }
                var asset = LoadOrCreate<MonsterData>($"{DataRoot}/Monsters/{id}.asset", out bool created);
                if (created || reset)
                {
                    var spec = Monsters.Concat(MonsterCatalog.Entries).FirstOrDefault(m => m.id == id);
                    if (spec.id == null) spec = (id, id, 110, 26, 24, 24, 24, 46, new[] { "strike", "quick", "guard" });
                    asset.id = id;
                    asset.displayName = spec.name;
                    asset.hp = spec.hp;
                    asset.atk = spec.atk;
                    asset.def = spec.def;
                    asset.mag = spec.mag;
                    asset.res = spec.res;
                    asset.spd = spec.spd;
                    asset.skills = spec.skills.Select(k => skills[k]).ToArray();
                }
                var named = Monsters.Concat(MonsterCatalog.Entries).FirstOrDefault(m => m.id == id);
                if (named.id != null) asset.displayName = named.name;   // names always follow the catalog
                asset.clips = clips;   // animations are always refreshed from the sprites
                EditorUtility.SetDirty(asset);
                monsters[id] = asset;
            }
        }

        var db = LoadOrCreate<GameDatabase>(DatabasePath, out _);
        db.monsters = monsters.Values.ToArray();
        db.starters = Starters.Where(monsters.ContainsKey).Select(id => monsters[id]).ToArray();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();

        CreateUiScene(LobbyPath, "Lobby", go => go.AddComponent<LobbyView>());
        CreateUiScene(DungeonPath, "Dungeon", go => go.AddComponent<DungeonView>());
        CreateUiScene(MenuPath, "MainMenu", go => go.AddComponent<MainMenuView>().background = MenuBackground());
        SetBuildScenes();
        SyncMonsterNames();   // elements of new monster assets
        if (PlayerSettings.productName == "turnbasedrpg") PlayerSettings.productName = "Dau Truong Trieu Hoi";
        Debug.Log($"[GameDataBuilder] {(reset ? "Reset: " : "")}{skills.Count} skills, {monsters.Count} monsters. Open {MenuPath} and press Play.");
    }

    static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        created = asset == null;
        if (created)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    // A scene with just a camera and one view component, which builds its UI at runtime.
    static void CreateUiScene(string path, string objectName, System.Action<GameObject> addView)
    {
        if (File.Exists(path)) return;
        EnsureFolder("Assets/Scenes");
        var active = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(16, 18, 32, 255);

        var view = new GameObject(objectName);
        addView(view);

        SceneManager.MoveGameObjectToScene(camGo, scene);
        SceneManager.MoveGameObjectToScene(view, scene);
        EditorSceneManager.SaveScene(scene, path);
        EditorSceneManager.CloseScene(scene, true);
        if (active.IsValid()) SceneManager.SetActiveScene(active);
    }

    // The arena background doubles as the title screen backdrop.
    static Sprite MenuBackground()
    {
        if (!Directory.Exists(UnitBuilder.BackgroundFolder)) return null;
        var file = Directory.GetFiles(UnitBuilder.BackgroundFolder, "*.png").OrderBy(f => f).FirstOrDefault();
        return file == null ? null : UnitBuilder.ImportBackground(file.Replace('\\', '/'));
    }

    static void SetBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(LobbyPath, true),
            new EditorBuildSettingsScene(ArenaPath, true),
            new EditorBuildSettingsScene(DungeonPath, true),
        };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != MenuPath && s.path != LobbyPath && s.path != ArenaPath && s.path != DungeonPath) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
    }
}
