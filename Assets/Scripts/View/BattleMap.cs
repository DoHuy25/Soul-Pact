// The scenery of one fight: a prefab under Resources/BattleMaps/<Arena|Dungeon> built from Tilemaps
// (water, ground, plateau, cliffs) and sprite props. BattleView puts one at the camera, picked at random
// from the mode's folder, and stands the monsters on its slots.
// To edit a map, open its prefab: paint the Tilemaps with a TinySwords palette (Window > 2D > Tile Palette),
// move or add props, and drag the P1-P3 / E1-E3 markers to change where the monsters stand.
// Tools > Battle Maps > Build Default Maps rebuilds the two shipped maps (and overwrites edits to them).
using UnityEngine;

public class BattleMap : MonoBehaviour
{
    public const string Folder = "BattleMaps";

    // Feet of the monsters, in the same order as BattleView's units: 0 and 1 the front row (upper,
    // lower), 2 the back row.
    public Transform[] playerSlots = new Transform[3];
    public Transform[] enemySlots = new Transform[3];

    // A random map from Resources/BattleMaps/<mode>, centred on `at`; null when the folder is empty.
    public static BattleMap Spawn(string mode, Vector3 at)
    {
        var maps = Resources.LoadAll<BattleMap>(Folder + "/" + mode);
        if (maps.Length == 0) return null;
        var map = Instantiate(maps[Random.Range(0, maps.Length)], new Vector3(at.x, at.y, 0f), Quaternion.identity);
        map.name = map.name.Replace("(Clone)", "");
        return map;
    }

    void OnDrawGizmos()
    {
        Draw(playerSlots, new Color(0.3f, 0.6f, 1f));
        Draw(enemySlots, new Color(1f, 0.35f, 0.3f));
    }

    static void Draw(Transform[] slots, Color color)
    {
        if (slots == null) return;
        Gizmos.color = color;
        foreach (var s in slots)
            if (s != null) Gizmos.DrawWireSphere(s.position, 0.35f);
    }
}
