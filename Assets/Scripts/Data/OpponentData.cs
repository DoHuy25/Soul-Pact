using UnityEngine;

// An AI summoner on the arena ladder and the monsters they bring.
[CreateAssetMenu(menuName = "Game/Opponent")]
public class OpponentData : ScriptableObject
{
    [System.Serializable]
    public class Member
    {
        public MonsterData monster;
        [Min(1)] public int level = 1;
    }

    public string summonerName;
    public Member[] team = new Member[0];

    public int MaxLevel
    {
        get
        {
            int max = 1;
            foreach (var m in team) if (m != null && m.level > max) max = m.level;
            return max;
        }
    }
}
