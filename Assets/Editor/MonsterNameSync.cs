using UnityEditor;

// Keeps monster display names in step with MonsterCatalog / GameDataBuilder after every
// script reload, so a rename in code shows up in the game without rebuilding the data.
[InitializeOnLoad]
static class MonsterNameSync
{
    static MonsterNameSync()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            GameDataBuilder.SyncMonsterNames();
        };
    }
}
