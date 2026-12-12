using UnityEngine;
using UnityEngine.UI;

// A short message at the top of the screen when something went wrong but the game carries on
// (a broken save, a save that could not be written, bad balance data). Listens to
// GameSession.ProblemReported, so the game code never talks to the UI directly. Lives across
// scene loads; created by itself when the game starts.
public class Notice : MonoBehaviour
{
    const float ShowSeconds = 5f;

    static Notice instance;
    RectTransform box;
    Text label;
    float hideAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("Notice", typeof(RectTransform));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Notice>();
    }

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 950, false);   // above the settings window, never blocks clicks
        var back = UiKit.NewImage("Box", transform, new Color(0.08f, 0.04f, 0.04f, 0.92f));
        box = back.rectTransform;
        UiKit.Place(box, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0f, -24f), new Vector2(1100f, 72f));
        back.raycastTarget = false;
        var edge = back.gameObject.AddComponent<Outline>();
        edge.effectColor = UiKit.Enemy;
        edge.effectDistance = new Vector2(3f, -3f);
        label = UiKit.NewText("Text", box, 32, TextAnchor.MiddleCenter, Color.white);
        UiKit.Stretch(label.rectTransform, 12f);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 16;
        label.resizeTextMaxSize = 32;
        box.gameObject.SetActive(false);
        GameSession.ProblemReported += Show;
    }

    void OnDestroy()
    {
        GameSession.ProblemReported -= Show;
        if (instance == this) instance = null;
    }

    void Show(string message)
    {
        label.text = message;
        box.gameObject.SetActive(true);
        hideAt = Time.unscaledTime + ShowSeconds;
    }

    void Update()
    {
        if (box.gameObject.activeSelf && Time.unscaledTime >= hideAt) box.gameObject.SetActive(false);
    }
}
