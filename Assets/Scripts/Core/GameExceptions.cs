// The game's own exceptions. Everything the rules or the save system refuse is one of these, so
// callers can catch exactly what they can handle (and show a polite message) and let real bugs
// surface. Pure C#, shared by Game.Battle and Game.Meta.
//
//   GameException (abstract)
//   ├── SaveCorruptedException   a save file that can't be turned back into a game
//   ├── InvalidBalanceException  a value in balance.json out of its range
//   ├── InvalidContentException  a game content file (relics.json) with a missing or bad entry
//   └── GameRuleException        an action the game rules don't allow
//       └── InvalidActionException   a battle action that breaks the battle rules
using System;

public abstract class GameException : Exception
{
    protected GameException(string message, Exception inner = null) : base(message, inner) { }

    // Short Vietnamese text that can be shown to the player (never the stack trace).
    public abstract string PlayerMessage { get; }
}

public class SaveCorruptedException : GameException
{
    public int Slot { get; }          // 0 when not known (e.g. a snapshot checked on its own)
    public string Reason { get; }

    public SaveCorruptedException(string reason, int slot = 0, Exception inner = null)
        : base(slot > 0 ? $"Save slot {slot} is corrupted: {reason}" : $"Save data is corrupted: {reason}", inner)
    {
        Slot = slot;
        Reason = reason;
    }

    public override string PlayerMessage =>
        Slot > 0 ? $"File {Slot} bị hỏng và không thể tải." : "Dữ liệu lưu bị hỏng.";
}

public class InvalidBalanceException : GameException
{
    public string Field { get; }

    public InvalidBalanceException(string field, string rule)
        : base($"balance.json: {field} {rule}")
    {
        Field = field;
    }

    public override string PlayerMessage => "Tệp cân bằng có giá trị sai, game dùng thông số mặc định.";
}

public class InvalidContentException : GameException
{
    public string File { get; }

    public InvalidContentException(string file, string problem)
        : base($"{file}: {problem}")
    {
        File = file;
    }

    public override string PlayerMessage => $"Tệp dữ liệu {File} có lỗi, game dùng dữ liệu mặc định.";
}

public class GameRuleException : GameException
{
    public GameRuleException(string message) : base(message) { }

    public override string PlayerMessage => "Hành động không hợp lệ.";
}

public class InvalidActionException : GameRuleException
{
    public InvalidActionException(string message) : base(message) { }
}
