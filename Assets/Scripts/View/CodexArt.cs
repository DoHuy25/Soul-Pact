using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pieces of the Tháp tàng thư (codex) window, drawn like the mockup in Tools/codex/ref.png
// (1376 x 768): species cards with a glowing arch, a chain scroll bar with a gold gem, and
// embers drifting in the background. Art: Resources/Card/card_codex_*.png (Tools/codex/build_codex.py).

// Orange embers rising through an area (top-left coordinates of their parent), fading in and out.
public class EmberField : MonoBehaviour
{
    Rect area;
    RectTransform[] sparks;
    Image[] images;
    float[] speed, phase, offset;

    public static EmberField Create(Transform parent, Rect area, int count)
    {
        var layer = UiKit.NewRect("Embers", parent);
        UiKit.Stretch(layer, 0f);
        var field = layer.gameObject.AddComponent<EmberField>();
        field.area = area;
        field.sparks = new RectTransform[count];
        field.images = new Image[count];
        field.speed = new float[count];
        field.phase = new float[count];
        field.offset = new float[count];
        for (int i = 0; i < count; i++)
        {
            var spark = UiKit.NewImage("Ember", layer, Color.white);
            spark.raycastTarget = false;
            float s = UnityEngine.Random.value < 0.3f ? 6f : UnityEngine.Random.value < 0.5f ? 4f : 3f;
            UiKit.Place(spark.rectTransform, UiKit.TopLeft, UiKit.Center, Vector2.zero, new Vector2(s, s));
            spark.color = UnityEngine.Random.value < 0.5f ? new Color32(255, 170, 60, 255) : new Color32(255, 120, 40, 255);
            field.sparks[i] = spark.rectTransform;
            field.images[i] = spark;
            field.speed[i] = 0.08f + UnityEngine.Random.value * 0.1f;   // area heights per second
            field.phase[i] = UnityEngine.Random.value * 6.28f;
            field.offset[i] = UnityEngine.Random.value;
        }
        return field;
    }

    void Update()
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            float run = Time.unscaledTime * speed[i] + offset[i];
            float t = run % 1f;
            int lap = (int)run;
            float seed = Mathf.Repeat(Mathf.Sin(i * 12.9898f + lap * 78.233f) * 43758.5453f, 1f);
            float x = area.x + seed * area.width + Mathf.Sin(Time.unscaledTime * 1.3f + phase[i]) * 10f;
            float y = area.yMax - t * area.height;
            sparks[i].anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            var c = images[i].color;
            c.a = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.4f) * 0.85f;
            images[i].color = c;
        }
    }
}

// The chain scroll bar: a gold gem rides the chain; drag the gem or click the chain to scroll,
// the arrows move one row.
public class ChainScrollbar : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    ScrollRect scroll;
    RectTransform gem;
    float top, travel;   // gem range inside the track (pixels from the track's top)

    public static void Create(Transform parent, ScrollRect scroll, float x, float y, float height, float rowStep)
    {
        var up = Piece(parent, "codex_arrow_up", x, y, 33f, 35f);
        var down = Piece(parent, "codex_arrow_down", x, y + height - 28f, 33f, 28f);
        float chainTop = y + 35f, chainBottom = y + height - 28f;

        var track = UiKit.NewImage("Chain", parent, Color.white);
        UiKit.Place(track.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x + 3f, -chainTop), new Vector2(26f, chainBottom - chainTop));
        track.sprite = MonsterCard.Art("codex_chain");
        track.type = Image.Type.Tiled;

        var bar = track.gameObject.AddComponent<ChainScrollbar>();
        bar.scroll = scroll;
        bar.gem = Piece(track.transform, "codex_gem", -7f, 0f, 39f, 64f).rectTransform;
        bar.top = 0f;
        bar.travel = Mathf.Max(1f, chainBottom - chainTop - 64f);

        void Step(Image arrow, float direction)
        {
            arrow.raycastTarget = true;
            var b = arrow.gameObject.AddComponent<Button>();
            b.targetGraphic = arrow;
            b.onClick.AddListener(() =>
            {
                float scrollable = scroll.content.rect.height - scroll.viewport.rect.height;
                if (scrollable > 0f)
                    scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + direction * rowStep / scrollable);
            });
        }
        Step(up, 1f);
        Step(down, -1f);
    }

    static Image Piece(Transform parent, string art, float x, float y, float w, float h)
    {
        var image = UiKit.NewImage(art, parent, Color.white);
        UiKit.Place(image.rectTransform, UiKit.TopLeft, UiKit.TopLeft, new Vector2(x, -y), new Vector2(w, h));
        image.sprite = MonsterCard.Art(art);
        image.raycastTarget = false;
        return image;
    }

    public void OnPointerDown(PointerEventData e) => Follow(e);
    public void OnDrag(PointerEventData e) => Follow(e);

    void Follow(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
        float fromTop = rt.rect.yMax - local.y - 32f;            // gem centre under the pointer
        scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((fromTop - top) / travel);
    }

    void LateUpdate()
    {
        if (scroll == null || gem == null) return;
        gem.anchoredPosition = new Vector2(gem.anchoredPosition.x, -(top + (1f - scroll.verticalNormalizedPosition) * travel));
    }
}
