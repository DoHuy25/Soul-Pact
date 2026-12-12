#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// Editor-only helper for the presentation: press F12 in Play mode to save the current game view
// as Docs/screens/shot_<time>.png (full resolution, with all UI).
public class ScreenshotHotkey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var go = new GameObject("ScreenshotHotkey");
        go.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenshotHotkey>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.f12Key.wasPressedThisFrame) return;

        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "screens");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, $"shot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        ScreenCapture.CaptureScreenshot(file);
        Debug.Log("Screenshot saved: " + file);
    }
}
#endif
