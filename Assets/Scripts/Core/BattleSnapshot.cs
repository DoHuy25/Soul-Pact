// A fight in progress, as plain data for the save file: written by Battle, kept by ArenaRun. It lives
// in Core because Game.Battle and Game.Meta don't know each other. Public fields: Unity's JsonUtility.
using System;
using System.Collections.Generic;

[Serializable]
public class BattleSnapshot
{
    public bool active;     // false = no fight in progress (JsonUtility can't save a null)
    public bool dungeon;    // a dungeon fight, else a ranked one
    public int round;
    public List<SavedFighter> players = new List<SavedFighter>();
    public List<SavedFighter> enemies = new List<SavedFighter>();
}

[Serializable]
public class SavedFighter
{
    public string name;     // name and max HP tell whether it is still the same monster
    public int maxHp;
    public int hp, energy, taunt, shield;
    public int[] stages = new int[0];                              // by StatType
    public List<SavedStatus> statuses = new List<SavedStatus>();
}

[Serializable]
public class SavedStatus
{
    public int type, turns;   // StatusType
}
