// Tools > Clean Up Unused Files: deletes the files the game no longer uses (found by checking every
// Resources.Load and every class reference in the code), then deletes this script too. Run it once.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class CleanUpUnusedFiles
{
    static readonly string[] Assets =
    {
        "Assets/Scripts/Battle/SampleRoster.cs",          // old fixed test battle, replaced by game data
        "Assets/Scripts/Data/OpponentData.cs",            // old fixed arena ladder, replaced by Ranks (generated opponents)
        "Assets/Data/Opponents",                           // the ladder's opponent assets
        "Assets/Welcome",                                  // Unity 2D template's welcome page
        "Assets/Resources/Castle/menu_bg.png",             // title screen before the animated one
        "Assets/Resources/Castle/arena_card_team.png",     // arena card with the old "in team" tag
        "Assets/Resources/Castle/dlg_coin.png",            // replaced by Castle/gold everywhere
        "Assets/Resources/Castle/turn_chain.png",          // first turn-bar design (chains, plate, links)
        "Assets/Resources/Castle/turn_plate.png",
        "Assets/Resources/Castle/turn_link.png",
    };

    [MenuItem("Tools/Clean Up Unused Files")]
    public static void Run()
    {
        var paths = new List<string>(Assets);
        for (int i = 0; i <= 8; i++)                       // logo flame frames (the flames are static now)
        {
            paths.Add($"Assets/Resources/Castle/flame_{i}.png");
            paths.Add($"Assets/Resources/Castle/flame_blue_{i}.png");
        }
        paths = paths.Where(p => AssetDatabase.LoadMainAssetAtPath(p) != null || AssetDatabase.IsValidFolder(p)).ToList();

        var failed = new List<string>();
        if (paths.Count > 0) AssetDatabase.DeleteAssets(paths.ToArray(), failed);
        foreach (var p in failed) Debug.LogWarning($"[CleanUp] Could not delete {p}");

        // outside Assets: the flame sprite tool
        string flameTool = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tools", "flame");
        if (Directory.Exists(flameTool))
        {
            try { Directory.Delete(flameTool, true); }
            catch (IOException e) { Debug.LogWarning($"[CleanUp] Could not delete Tools/flame: {e.Message}"); }
        }

        Debug.Log($"[CleanUp] Deleted {paths.Count - failed.Count} unused files.");
        AssetDatabase.DeleteAsset("Assets/Editor/CleanUpUnusedFiles.cs");   // done: remove this tool too
    }
}
