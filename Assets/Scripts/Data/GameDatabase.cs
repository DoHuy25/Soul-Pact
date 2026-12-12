using UnityEngine;

// Everything the game needs at runtime. Lives at Resources/GameDatabase so any scene can load it.
[CreateAssetMenu(menuName = "Game/Database")]
public class GameDatabase : ScriptableObject
{
    public MonsterData[] monsters = new MonsterData[0];
    public MonsterData[] starters = new MonsterData[0];   // the player's first team

    public MonsterData Find(string id)
    {
        foreach (var m in monsters)
            if (m != null && m.id == id) return m;
        return null;
    }
}
