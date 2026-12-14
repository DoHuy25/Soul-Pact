using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Shared colours and helpers for the battle UI, which is built from code at runtime
// (uGUI Image + Text). The pixel font lives at Assets/Resources/Fonts/PixelPurl-VN.ttf (PixelPurl
// with Vietnamese letters added by Tools/font/build_vn.py). It is drawn on a 16 px grid: use font
// sizes 16, 32 or 64 to keep it crisp.
public static class UiKit
{
    public static readonly Color Ink = new Color32(12, 12, 22, 255);
    public static readonly Color Panel = new Color32(26, 30, 52, 255);
    public static readonly Color ButtonFill = new Color32(44, 52, 88, 255);
    public static readonly Color ButtonHover = new Color32(72, 86, 144, 255);
    public static readonly Color Edge = new Color32(214, 222, 240, 255);
    public static readonly Color Accent = new Color32(64, 224, 230, 255);
    public static readonly Color Ally = new Color32(64, 150, 255, 255);
    public static readonly Color Enemy = new Color32(255, 80, 80, 255);
    public static readonly Color Dead = new Color32(90, 90, 90, 255);
    public static readonly Color Gold = new Color32(255, 214, 64, 255);
    public static readonly Color Muted = new Color32(160, 170, 200, 255);
    public static readonly Color HpHigh = new Color32(90, 220, 110, 255);
    public static readonly Color HpMid = new Color32(240, 200, 60, 255);
    public static readonly Color HpLow = new Color32(240, 70, 60, 255);
    public static readonly Color HpBack = new Color32(60, 22, 32, 255);

    public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    public static readonly Vector2 BottomLeft = Vector2.zero;
    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

    static Font pixelFont;

    static void SharpenAtlas(Font font)
    {
        if (font == pixelFont && font.material != null && font.material.mainTexture != null)
            font.material.mainTexture.filterMode = FilterMode.Point;
    }

    public static Font PixelFont
    {
        get
        {
            if (pixelFont != null) return pixelFont;
            pixelFont = Resources.Load<Font>("Fonts/PixelPurl-VN");
            if (pixelFont == null) return pixelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // The glyph atlas is filtered Bilinear by default, which smears a pixel font; Unity makes a new
            // atlas texture whenever it grows, so set Point again every time.
            SharpenAtlas(pixelFont);
            Font.textureRebuilt += SharpenAtlas;
            return pixelFont;
        }
    }

    // A frame drawn as three nested rectangles: dark outline, coloured border, fill.
    public class Frame
    {
        public RectTransform Root;
        public Image Back;
        public Image Border;
        public Image Fill;
    }

    // Screen-space canvas that scales with screen height (1080 p reference).
    public static void SetupCanvas(GameObject go, int sortingOrder, bool interactive)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = true;   // snap every image and letter to whole screen pixels (no half-pixel blur)
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        if (interactive) go.AddComponent<GraphicRaycaster>();
    }

    // shortcut: pixel snapping rebuilds everything that moves, which makes long scroll lists slow, so a
    // canvas with one goes without it; give the list its own canvas + raycaster if that ever matters.
    public static void AllowSmoothScroll(Component scrollView)
    {
        var canvas = scrollView.GetComponentInParent<Canvas>();
        if (canvas != null) canvas.rootCanvas.pixelPerfect = false;
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static Image NewImage(string name, Transform parent, Color color)
    {
        var image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    // Resizes a pixel-art image placed in a box (point anchors) to the largest whole-number scale on screen that
    // fits (rounding up when it overflows by at most 20%), centred in the box: every art pixel the same size.
    public static void FitWhole(Image image, float minScale = 0f)
    {
        if (image.sprite == null) return;
        var rt = image.rectTransform;
        Vector2 box = rt.sizeDelta, art = image.sprite.rect.size * (100f / image.sprite.pixelsPerUnit);
        var canvas = image.canvas;
        float k = canvas != null ? rt.lossyScale.y / canvas.rootCanvas.transform.lossyScale.y : 1f;
        float fit = Mathf.Min(box.x / art.x, box.y / art.y) * k;
        if (fit >= 1f) fit = Mathf.Round(fit) <= fit * 1.2f ? Mathf.Round(fit) : Mathf.Floor(fit);
        fit = Mathf.Max(fit, minScale);   // bigger than the box: the caller masks it; the top (the head) stays in
        image.preserveAspect = false;
        var centre = rt.anchoredPosition + (new Vector2(0.5f, 0.5f) - rt.pivot) * box;
        float over = art.y * (fit / k) - box.y;
        if (over > 0f) centre.y -= over / 2f;
        rt.sizeDelta = art * (fit / k);
        rt.anchoredPosition = centre - (new Vector2(0.5f, 0.5f) - rt.pivot) * rt.sizeDelta;
    }

    // Shrinks a text to fit its box like best fit, but only to multiples of 16 px (64, 48, 32, 16): the pixel
    // font is drawn on a 16 px grid, so any other size smears its letters. Follows later text changes.
    public static void FitSharp(Text text, int maxSize)
    {
        text.resizeTextForBestFit = false;
        text.gameObject.AddComponent<SharpFit>().MaxSize = maxSize;
    }

    class SharpFit : MonoBehaviour
    {
        public int MaxSize;
        Text text;
        string fitted;
        Vector2 fittedSize;

        void LateUpdate()
        {
            if (text == null) text = GetComponent<Text>();
            var size = text.rectTransform.rect.size;
            if (text.text == fitted && size == fittedSize) return;
            fitted = text.text;
            fittedSize = size;
            bool wrap = text.horizontalOverflow == HorizontalWrapMode.Wrap;
            for (int s = MaxSize; s >= 16; s -= 16)
            {
                text.fontSize = s;
                if (s == 16 || (wrap ? text.preferredHeight <= size.y : text.preferredWidth <= size.x)) break;
            }
        }
    }

    public static Text NewText(string name, Transform parent, int size, TextAnchor align, Color color)
    {
        var text = NewRect(name, parent).gameObject.AddComponent<Text>();
        text.font = PixelFont;
        text.fontSize = size;
        text.alignment = align;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    public static Frame NewFrame(string name, Transform parent, Color border, Color fill)
    {
        var frame = new Frame();
        frame.Back = NewImage(name, parent, Ink);
        frame.Root = frame.Back.rectTransform;
        frame.Border = NewImage("Border", frame.Root, border);
        Stretch(frame.Border.rectTransform, 3f);
        frame.Fill = NewImage("Fill", frame.Root, fill);
        Stretch(frame.Fill.rectTransform, 6f);
        return frame;
    }

    // Buttons need an EventSystem in the scene; this project uses the Input System package.
    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // A framed button whose fill lights up on hover. Put labels inside frame.Root.
    public static Frame NewButton(string name, Transform parent, Action onClick)
    {
        var frame = NewFrame(name, parent, Edge, Color.white);
        var colors = Colors(ButtonFill, ButtonHover, Accent);
        colors.disabledColor = Dead;
        MakeButton(frame.Root, frame.Fill, colors, onClick);
        return frame;
    }

    // ---------- Buttons ----------
    // Every clickable thing in the game is made here: one place for the hover/press colours, the
    // click sound and turning keyboard navigation off.

    // A picture that brightens on hover and darkens when pressed.
    public static ColorBlock Tint(float bright = 1.15f, float multiplier = 1.3f) =>
        Colors(Color.white, new Color(bright, bright, bright), new Color(0.85f, 0.85f, 0.85f), multiplier);

    // An invisible area over a painted button: a soft white light on hover.
    public static ColorBlock Glow() =>
        Colors(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.2f));

    public static ColorBlock Colors(Color normal, Color highlighted, Color pressed, float multiplier = 1f)
    {
        var c = ColorBlock.defaultColorBlock;
        c.normalColor = normal;
        c.highlightedColor = highlighted;
        c.pressedColor = pressed;
        c.selectedColor = normal;
        c.disabledColor = new Color(0.45f, 0.45f, 0.45f);
        c.colorMultiplier = multiplier;
        c.fadeDuration = 0.06f;
        return c;
    }

    // Adds a Button to 'host' that colours 'target' and calls onClick (after the click sound).
    public static Button MakeButton(Component host, Graphic target, ColorBlock colors, Action onClick, bool clickSound = true)
    {
        if (host is Graphic graphic) graphic.raycastTarget = true;   // the host takes the clicks
        else target.raycastTarget = true;
        var button = host.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            if (clickSound) GameAudio.Play("click");
            onClick();
        });
        return button;
    }

    // Invisible button over part of a picture, its top-left corner at (x, y) picture pixels.
    public static Image HitArea(Transform parent, float x, float y, float w, float h, Action onClick)
    {
        var hit = NewImage("Hit", parent, new Color(1f, 1f, 1f, 0f));
        Place(hit.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
        MakeButton(hit, hit, Glow(), onClick);
        return hit;
    }

    // Painted art from Resources/Castle.
    // A picture dropped into the folder before Unity made a Sprite of it is wrapped here.
    public static Sprite CastleArt(string name)
    {
        var sprite = Resources.Load<Sprite>("Castle/" + name);
        if (sprite != null) return sprite;
        if (madeSprites.TryGetValue(name, out sprite)) return sprite;
        var texture = Resources.Load<Texture2D>("Castle/" + name);
        if (texture == null) return null;
        texture.filterMode = FilterMode.Point;
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        madeSprites[name] = sprite;
        return sprite;
    }
    static readonly System.Collections.Generic.Dictionary<string, Sprite> madeSprites = new System.Collections.Generic.Dictionary<string, Sprite>();

    // The gold coin icon (Resources/Castle/gold: 22 x 20 pixel art drawn at 2x, 44 x 40) at a whole-number scale, its top-left
    // corner at 'position' from the parent's top-left.
    public static Image Coin(Transform parent, Vector2 position, int scale = 1)
    {
        var image = NewImage("Coin", parent, Color.white);
        image.sprite = CastleArt("gold");
        image.raycastTarget = false;
        Place(image.rectTransform, TopLeft, TopLeft, position, new Vector2(44f, 40f) * scale);
        return image;
    }

    // World-following UI must not block mouse clicks on the units underneath it.
    public static void NoRaycast(Transform root)
    {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }
}
