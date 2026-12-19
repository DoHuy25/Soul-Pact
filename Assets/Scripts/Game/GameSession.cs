using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// State that lives across scene loads: the game database and the current arena run.
// There are 3 save slots (SaveSlots), <persistentDataPath>/save_1.json .. save_3.json; the run in play
// is saved to its slot after every change. (An old single save.json becomes slot 1.)
public static class GameSession
{
    public const string MenuScene = "MainMenu";
    public const string LobbyScene = "Lobby";
    public const string ArenaScene = "SampleScene";
    public const string DungeonScene = "Dungeon";

    public enum BattleMode { Arena, Dungeon }
    public static BattleMode Mode = BattleMode.Arena;   // what the battle scene plays next
    public static DungeonFightResult LastDungeonFight;  // set by a dungeon fight, shown by the dungeon map

    public static GameDatabase Db { get; private set; }
    public static ArenaRun Run { get; private set; }
    public static BattleOutcome LastOutcome;   // set by the arena, shown and cleared by the lobby

    public static bool Ready => Db != null && Run != null;

    // Something went wrong but the game goes on (broken save, save not written, bad balance data).
    // The text is for the player; the Notice screen shows it. Details go to the log.
    public static event Action<string> ProblemReported;

    static void Report(string playerMessage, string logDetail)
    {
        Debug.LogWarning($"[GameSession] {logDetail}");
        ProblemReported?.Invoke(playerMessage);
    }

    // File errors we can live with: the disk is full, the file is locked or read-only...
    static bool IsFileProblem(Exception e) => e is IOException || e is UnauthorizedAccessException;

    public const int Slots = SaveSlots.Count;
    const string SlotKey = "save_slot";

    // Composition root of the save system: real files in persistentDataPath, JSON by JsonUtility.
    // (Tests build SaveSlots with an in-memory storage instead.)
    static SaveSlots saves;
    static SaveSlots Saves
    {
        get
        {
            if (saves == null)
            {
                saves = new SaveSlots(new FileSaveStorage(Application.persistentDataPath), new UnityJsonSnapshotSerializer());
                MoveOldSave();
            }
            return saves;
        }
    }

    // The slot being played (the last one picked in the menu).
    public static int Slot
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 1), 1, Slots);
        private set { PlayerPrefs.SetInt(SlotKey, value); PlayerPrefs.Save(); }
    }

    public static bool HasSave => SlotUsed(Slot);

    public static bool SlotUsed(int slot)
    {
        try { return Saves.Used(slot); }
        catch (Exception e) when (IsFileProblem(e)) { Debug.LogWarning($"[GameSession] {e.Message}"); return false; }
    }

    // An old single save.json becomes slot 1.
    static void MoveOldSave()
    {
        string old = Path.Combine(Application.persistentDataPath, "save.json");
        string first = Path.Combine(Application.persistentDataPath, SaveSlots.FileName(1));
        try { if (File.Exists(old) && !File.Exists(first)) File.Move(old, first); }
        catch (Exception e) when (IsFileProblem(e)) { Debug.LogWarning($"[GameSession] Could not move the old save: {e.Message}"); }
    }

    static bool IsKnown(string id) => Db.Find(id) != null;

    // The run saved in a slot, read without playing it (for the slot list). Null when the slot is
    // empty or broken; status tells which.
    public static ArenaRun Peek(int slot, out SlotStatus status)
    {
        status = SlotStatus.Empty;
        if (!EnsureDatabase()) return null;
        try
        {
            status = Saves.Status(slot, IsKnown, out var run);
            return run;
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogWarning($"[GameSession] Could not read slot {slot}: {e.Message}");
            status = SlotStatus.Corrupted;
            return null;
        }
    }

    // Moves a broken save aside so it is kept and never overwritten.
    static void SetAsideCorrupted(int slot)
    {
        try { Saves.SetAside(slot); }
        catch (Exception e) when (IsFileProblem(e)) { Debug.LogWarning($"[GameSession] Could not set the broken save aside: {e.Message}"); }
    }

    // Plays the run saved in a slot. False if it can't be read.
    public static bool LoadSlot(int slot)
    {
        int before = Slot;
        Slot = slot;
        var keep = Run;
        Run = null;
        if (TryLoad()) { LastOutcome = null; LastDungeonFight = null; return true; }
        Slot = before;
        Run = keep;
        return false;
    }

    // A new game in a slot (anything saved there is replaced; a broken file is kept aside first).
    public static void NewGame(int slot, Difficulty difficulty)
    {
        Peek(slot, out var status);
        if (status == SlotStatus.Corrupted) SetAsideCorrupted(slot);
        Slot = slot;
        NewRun(difficulty);
    }

    public static void DeleteSlot(int slot)
    {
        try { Saves.Delete(slot); }
        catch (Exception e) when (IsFileProblem(e)) { Report("Không xóa được file lưu.", $"Could not delete the save: {e.Message}"); }
        if (slot == Slot) Run = null;
    }

    public static bool EnsureDatabase()
    {
        if (Db == null)
        {
            LoadBalance();
            LoadRelics();
            Db = Resources.Load<GameDatabase>("GameDatabase");
        }
        if (Db == null)
            Debug.LogWarning("[GameSession] Resources/GameDatabase not found - run Tools > Build Game Data and Lobby.");
        return Db != null;
    }

    // Balance numbers (EXP, RP, dungeon odds, enemy AI per rank...) from StreamingAssets/balance.json,
    // editable without recompiling. Missing file: the built-in defaults. Broken file or a value out of
    // range: a warning and the defaults, so a bad edit never stops the game.
    public static string BalancePath => Path.Combine(Application.streamingAssetsPath, "balance.json");

    public static void LoadBalance()
    {
        Balance.Reset();
        if (!File.Exists(BalancePath)) return;
        try
        {
            var config = new BalanceConfig();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(BalancePath), config);
            Balance.Use(config);
        }
        catch (InvalidBalanceException e)
        {
            Report(e.PlayerMessage, $"{e.Message} - using the defaults.");
        }
        catch (ArgumentException e)   // not valid JSON
        {
            Report("Tệp cân bằng bị hỏng, game dùng thông số mặc định.", $"balance.json is not valid JSON ({e.Message}) - using the defaults.");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Report("Không đọc được tệp cân bằng, game dùng thông số mặc định.", $"balance.json can't be read ({e.Message}) - using the defaults.");
        }
    }

    // Dungeon relics from StreamingAssets/relics.json: a new relic is one more entry there (plus its
    // picture dlg_r_<Id> in Resources/Castle, optional). Missing file: the built-in relics; a broken
    // file or entry: a warning and the built-in relics.
    public static string RelicsPath => Path.Combine(Application.streamingAssetsPath, "relics.json");

    public static void LoadRelics()
    {
        Relics.Reset();
        if (!File.Exists(RelicsPath)) return;
        try
        {
            var list = JsonUtility.FromJson<RelicList>(File.ReadAllText(RelicsPath));
            Relics.Use(list?.relics);
        }
        catch (InvalidContentException e)
        {
            Report(e.PlayerMessage, $"{e.Message} - using the built-in relics.");
        }
        catch (ArgumentException e)   // not valid JSON
        {
            Report("Tệp dữ liệu relics.json bị hỏng, game dùng dữ liệu mặc định.", $"relics.json is not valid JSON ({e.Message}).");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Report("Không đọc được relics.json, game dùng dữ liệu mặc định.", $"relics.json can't be read ({e.Message}).");
        }
    }

    // Makes sure there is a run: the one in memory, else the saved one, else a new one.
    public static void EnsureStarted()
    {
        if (!EnsureDatabase()) return;
        if (Run == null && !TryLoad()) NewRun();
    }

    // A new game has no monsters yet: the free summons in the summoning hall give the team.
    // On easy every monster is there from the start.
    public static void NewRun(Difficulty difficulty = Difficulty.Normal)
    {
        if (!EnsureDatabase()) return;
        Run = new ArenaRun(new string[0], difficulty);
        if (difficulty == Difficulty.Easy) Run.UnlockAll(Species().OrderBy(_ => UnityEngine.Random.value));
        LastOutcome = null;
        LastDungeonFight = null;
        Save();
    }

    public static bool TryLoad()
    {
        if (!EnsureDatabase() || !HasSave) return false;
        try
        {
            Run = Saves.Load(Slot, IsKnown);
            return true;
        }
        catch (SaveCorruptedException e)
        {
            SetAsideCorrupted(Slot);
            Report($"{e.PlayerMessage} Bản hỏng được giữ lại thành {SaveSlots.CorruptName(Slot)}.", e.Message);
            return false;
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Report($"Không đọc được file {Slot}.", $"Could not read the save: {e.Message}");
            return false;
        }
    }

    public static void Save()
    {
        if (Run == null) return;
        try { Saves.Save(Slot, Run); }
        catch (Exception e) when (IsFileProblem(e))
        {
            Report("Không lưu được game (ổ đĩa đầy hoặc không có quyền ghi).", $"Could not save: {e.Message}");
        }
    }

    // The next ranked arena opponent: a random summoner for the player's rank, kept until played.
    public static ArenaMatch CurrentMatch()
    {
        if (!Ready) return null;
        bool fresh = Run.Match == null;
        var match = Run.NextMatch(Species(), new SystemRandom());
        if (fresh) Save();
        return match;
    }

    public static string NameOf(string id)
    {
        var data = Db != null ? Db.Find(id) : null;
        return data != null ? data.displayName : id;
    }

    // Starts a dungeon run with the current team (or keeps the one in progress) and saves.
    public static DungeonRun StartDungeon()
    {
        if (!Ready || (Run.Dungeon == null && Run.Team.Count == 0)) return null;
        var species = Species();
        if (species.Count == 0) return null;
        var d = Run.StartDungeon(species);
        Save();
        return d;
    }

    static System.Collections.Generic.List<string> Species() =>
        Db.monsters.Where(m => m != null && !string.IsNullOrEmpty(m.id)).Select(m => m.id).ToList();

    // Summons in the summoning hall (free the first times, then gold) and saves. Returns what it gave.
    public static System.Collections.Generic.List<SummonResult> Summon()
    {
        if (!Ready) return new System.Collections.Generic.List<SummonResult>();
        var got = Run.Summon(Species(), new SystemRandom());
        if (got.Count > 0) Save();
        return got;
    }

    // Saves the fight as it is between two rounds.
    public static void SaveBattle(Battle battle, bool dungeon)
    {
        var snapshot = battle.ToSnapshot();
        snapshot.dungeon = dungeon;
        Run.KeepBattle(snapshot);
        Save();
    }

    // From the menu into the loaded game: back into the fight that was going on, else the lobby.
    public static void Continue()
    {
        if (Run == null || Run.SavedBattle == null) GoToLobby();
        else if (Run.SavedBattle.dungeon) GoToDungeonFight();
        else GoToArena();
    }

    public static void GoToMenu() => SceneManager.LoadScene(MenuScene);
    public static void GoToLobby() => SceneManager.LoadScene(LobbyScene);
    public static void GoToDungeon() => SceneManager.LoadScene(DungeonScene);

    public static void GoToArena()
    {
        if (Run == null || Run.Team.Count == 0) return;   // no monsters yet: summon first
        Mode = BattleMode.Arena;
        SceneManager.LoadScene(ArenaScene);
    }

    public static void GoToDungeonFight()
    {
        Mode = BattleMode.Dungeon;
        SceneManager.LoadScene(ArenaScene);
    }
}
