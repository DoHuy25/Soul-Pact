// The save files: three slots, each a JSON snapshot of an ArenaRun. Pure C#: where the text is
// kept (ISaveStorage) and how a snapshot becomes text (ISnapshotSerializer) are passed in, so the
// game uses real files and Unity's JsonUtility while the tests use memory and a fake.
using System;

// Named text files. Implementations throw IOException / UnauthorizedAccessException on file errors.
public interface ISaveStorage
{
    bool Exists(string name);
    string Read(string name);
    void Write(string name, string text);
    void Delete(string name);
    void Move(string from, string to);       // replaces nothing: "to" must not exist
}

public interface ISnapshotSerializer
{
    string ToText(RunSnapshot snapshot);
    RunSnapshot FromText(string text);      // ArgumentException / FormatException when it is not valid
}

public enum SlotStatus { Empty, Ready, Corrupted }

public class SaveSlots
{
    public const int Count = 3;

    readonly ISaveStorage storage;
    readonly ISnapshotSerializer serializer;

    public SaveSlots(ISaveStorage storage, ISnapshotSerializer serializer)
    {
        this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        this.serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    }

    public static string FileName(int slot) => $"save_{Check(slot)}.json";
    public static string CorruptName(int slot) => $"save_{Check(slot)}.corrupt.json";
    static string TempName(int slot) => FileName(slot) + ".tmp";

    static int Check(int slot)
    {
        if (slot < 1 || slot > Count) throw new ArgumentOutOfRangeException(nameof(slot), $"Save slots are 1..{Count}.");
        return slot;
    }

    // A save stopped right before its last step (the old file is gone, the new one still has its temp
    // name) is finished here, so the game is not lost.
    public bool Used(int slot)
    {
        if (storage.Exists(FileName(slot))) return true;
        if (!storage.Exists(TempName(slot))) return false;
        storage.Move(TempName(slot), FileName(slot));
        return true;
    }

    // Reads a slot. Throws SaveCorruptedException when the text is empty, not valid, or can't make a
    // game (ArenaRun.FromSnapshot). File errors (IOException...) are left to the caller.
    public ArenaRun Load(int slot, Func<string, bool> isKnown = null)
    {
        string text = storage.Read(FileName(slot));
        if (string.IsNullOrWhiteSpace(text)) throw new SaveCorruptedException("the file is empty", slot);

        RunSnapshot snapshot;
        try { snapshot = serializer.FromText(text); }
        catch (ArgumentException e) { throw BadJson(slot, e); }
        catch (FormatException e) { throw BadJson(slot, e); }

        try { return ArenaRun.FromSnapshot(snapshot, isKnown); }
        catch (SaveCorruptedException e) when (e.Slot != slot)
        {
            throw new SaveCorruptedException(e.Reason, slot, e);
        }
    }

    static SaveCorruptedException BadJson(int slot, Exception e) =>
        new SaveCorruptedException("not a valid save (bad JSON)", slot, e);

    // Empty, ready to play, or corrupted - without throwing.
    public SlotStatus Status(int slot, Func<string, bool> isKnown, out ArenaRun run)
    {
        run = null;
        if (!Used(slot)) return SlotStatus.Empty;
        try
        {
            run = Load(slot, isKnown);
            return SlotStatus.Ready;
        }
        catch (SaveCorruptedException)
        {
            return SlotStatus.Corrupted;   // the caller decides what to tell the player
        }
    }

    // Writes to a temp file first, then swaps it in, so a crash mid-write never leaves a half save.
    public void Save(int slot, ArenaRun run)
    {
        if (run == null) throw new ArgumentNullException(nameof(run));
        string name = FileName(slot), temp = TempName(slot);
        storage.Write(temp, serializer.ToText(run.ToSnapshot()));
        if (storage.Exists(name)) storage.Delete(name);
        storage.Move(temp, name);
    }

    public void Delete(int slot)
    {
        if (storage.Exists(TempName(slot))) storage.Delete(TempName(slot));   // or Used would bring it back
        if (storage.Exists(FileName(slot))) storage.Delete(FileName(slot));
    }

    // Moves a broken save to save_N.corrupt.json (replacing an older one): it is kept for a look
    // and the next save can't overwrite it by accident.
    public void SetAside(int slot)
    {
        if (!Used(slot)) return;
        string aside = CorruptName(slot);
        if (storage.Exists(aside)) storage.Delete(aside);
        storage.Move(FileName(slot), aside);
    }
}
