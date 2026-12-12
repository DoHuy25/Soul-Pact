using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The summoning ritual in the summoning hall: a magic circle lights up on the floor and turns,
// then each new monster rises out of it in a beam of light and stays there, breathing.
// Art: Resources/Castle/summon_circle.png, summon_glow.png, summon_beam.png
// (Tools/summon_hall/build_summon.py). Positions are in the hall's 1920 x 1080 pixels, top-left origin.
public class SummonRitual : MonoBehaviour
{
    public Vector2 Floor = new Vector2(960f, 948f);   // centre of the circle = where the monsters stand
    const float CircleW = 720f, Squash = 0.32f;
    const float MaxBodyW = 1100f;                    // never wider than this (screen pixels)

    RectTransform circleSpin, glow, stage;
    Image circleImage, glowImage;
    float circleAlpha, spinSpeed = 12f;
    readonly List<(Image image, Sprite[] frames, float fps)> risen = new List<(Image, Sprite[], float)>();
    readonly List<(RectTransform rt, Image image, Vector2 velocity, float life, float age)> sparks = new List<(RectTransform, Image, Vector2, float, float)>();

    readonly List<GameObject> extras = new List<GameObject>();   // name tags etc., removed with the monsters

    public bool Playing { get; private set; }

    // A label (or anything) that belongs to the summoned monsters, in the hall's coordinates.
    public Text Tag(string text, float x, float y, float w)
    {
        var t = MonsterCard.Label(transform, text, 16, Color.white, TextAnchor.MiddleCenter, x - w / 2f, y, w, 24f);
        extras.Add(t.gameObject);
        return t;
    }

    static Sprite Art(string name) => UiKit.CastleArt(name);

    // Builds the (hidden) circle and the stage the monsters rise on, over the hall picture.
    public static SummonRitual Create(RectTransform hall)
    {
        var root = UiKit.NewRect("Ritual", hall);
        UiKit.Stretch(root, 0f);
        var ritual = root.gameObject.AddComponent<SummonRitual>();

        // Floor plane: squashed vertically so the circle lies on the floor; it turns inside.
        var plane = UiKit.NewRect("FloorPlane", root);
        plane.anchorMin = plane.anchorMax = UiKit.TopLeft;
        plane.anchoredPosition = new Vector2(ritual.Floor.x, -ritual.Floor.y);
        plane.sizeDelta = Vector2.zero;
        plane.localScale = new Vector3(1f, Squash, 1f);

        ritual.glowImage = UiKit.NewImage("Glow", plane, new Color(1f, 1f, 1f, 0f));
        ritual.glowImage.sprite = Art("summon_glow");
        ritual.glowImage.raycastTarget = false;
        ritual.glow = ritual.glowImage.rectTransform;
        UiKit.Place(ritual.glow, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(CircleW * 1.25f, CircleW * 1.25f));

        ritual.circleImage = UiKit.NewImage("Circle", plane, new Color(1f, 1f, 1f, 0f));
        ritual.circleImage.sprite = Art("summon_circle");
        ritual.circleImage.raycastTarget = false;
        ritual.circleSpin = ritual.circleImage.rectTransform;
        UiKit.Place(ritual.circleSpin, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(CircleW, CircleW));

        // Monsters rise from below the floor line: everything under it is clipped.
        ritual.stage = UiKit.NewRect("Stage", root);
        ritual.stage.anchorMin = ritual.stage.anchorMax = UiKit.TopLeft;
        ritual.stage.pivot = UiKit.TopLeft;
        ritual.stage.anchoredPosition = Vector2.zero;
        ritual.stage.sizeDelta = new Vector2(1920f, ritual.Floor.y);
        ritual.stage.gameObject.AddComponent<RectMask2D>();
        return ritual;
    }

    // Plays the ritual for these monsters. onRisen(i, image) lets the caller add a name tag or
    // make the monster clickable once it is up; onDone is called at the end.
    public IEnumerator Play(IList<MonsterData> monsters, Action<int, RectTransform> onRisen, Action onDone)
    {
        Playing = true;
        Clear();
        GameAudio.Play("summon");

        // The circle lights up and speeds up.
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float k = t / 0.7f;
            circleAlpha = k;
            spinSpeed = Mathf.Lerp(12f, 90f, k);
            circleSpin.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        circleSpin.localScale = Vector3.one;

        float spread = monsters.Count > 1 ? 220f : 0f;
        for (int i = 0; i < monsters.Count; i++)
        {
            float x = Floor.x + (i - (monsters.Count - 1) / 2f) * spread;
            yield return Rise(monsters[i], x, i, onRisen);
            yield return new WaitForSeconds(0.25f);
        }

        // Calm down: the circle keeps turning slowly, dimmer.
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t / 0.8f;
            spinSpeed = Mathf.Lerp(90f, 14f, k);
            circleAlpha = Mathf.Lerp(1f, 0.55f, k);
            yield return null;
        }
        Playing = false;
        onDone?.Invoke();
    }

    IEnumerator Rise(MonsterData data, float x, int index, Action<int, RectTransform> onRisen)
    {
        var clip = data != null ? data.clips.Find(c => c.name == "idle") : null;
        if (clip == null || clip.frames == null || clip.frames.Length == 0) yield break;
        var first = clip.frames[0];
        Vector2 size = first.rect.size;
        Rect body = UnitArt.Body(clip.frames);
        // Body height is set by the monster's size class (MonsterSizes), measured against the
        // doorway behind the circle: small = half of it, normal = a bit less, big = all of it.
        float scale = Mathf.Min(MonsterSizes.BodyHeight(data.id) / body.height, MaxBodyW / body.width);

        // Light beam
        var beam = UiKit.NewImage("Beam", transform, new Color(1f, 1f, 1f, 0f));
        beam.sprite = Art("summon_beam");
        beam.raycastTarget = false;
        var brt = beam.rectTransform;
        brt.anchorMin = brt.anchorMax = UiKit.TopLeft;
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(Mathf.Max(120f, body.width * scale * 0.8f), 620f);
        brt.anchoredPosition = new Vector2(x, -Floor.y - 20f);

        // The monster, below the floor at first
        var image = UiKit.NewImage("Monster", stage, Color.white);
        image.sprite = first;
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = UiKit.TopLeft;
        rt.pivot = new Vector2(body.center.x / size.x, body.yMin / size.y);
        rt.sizeDelta = size * scale;
        float height = body.height * scale + 10f;
        risen.Add((image, clip.frames, clip.fps > 0f ? clip.fps : 10f));

        Burst(x, 26);
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            float beamIn = Mathf.Clamp01(t / 0.25f), beamOut = Mathf.Clamp01((t - 0.9f) / 0.4f);
            beam.color = new Color(1f, 1f, 1f, 0.9f * beamIn * (1f - beamOut));
            float k = Mathf.Clamp01((t - 0.15f) / 0.9f);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            rt.anchoredPosition = new Vector2(x, -Floor.y - (1f - ease) * height);
            float light = 1f - k;                               // comes up glowing cyan, then its own colours
            image.color = new Color(1f - 0.6f * light, 1f, 1f, 1f);
            if (Mathf.Repeat(t, 0.12f) < Time.deltaTime) Burst(x, 3);
            yield return null;
        }
        rt.anchoredPosition = new Vector2(x, -Floor.y);
        image.color = Color.white;
        Destroy(beam.gameObject);
        onRisen?.Invoke(index, rt);
    }

    // Removes monsters from an earlier summon.
    public void Clear()
    {
        foreach (var r in risen) if (r.image != null) Destroy(r.image.gameObject);
        risen.Clear();
        foreach (var go in extras) if (go != null) Destroy(go);
        extras.Clear();
    }

    void Burst(float x, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var spark = UiKit.NewImage("Spark", transform, i % 3 == 0 ? new Color32(220, 255, 250, 255) : new Color32(90, 240, 225, 255));
            spark.raycastTarget = false;
            float s = UnityEngine.Random.value < 0.3f ? 6f : 4f;
            UiKit.Place(spark.rectTransform, UiKit.TopLeft, UiKit.Center,
                new Vector2(x + UnityEngine.Random.Range(-90f, 90f), -Floor.y + UnityEngine.Random.Range(-14f, 14f)), new Vector2(s, s));
            var v = new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(90f, 260f));
            sparks.Add((spark.rectTransform, spark, v, UnityEngine.Random.Range(0.6f, 1.4f), 0f));
        }
    }

    void Update()
    {
        circleSpin.localRotation = Quaternion.Euler(0f, 0f, circleSpin.localEulerAngles.z - spinSpeed * Time.deltaTime);
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);
        circleImage.color = new Color(1f, 1f, 1f, circleAlpha * pulse);
        glowImage.color = new Color(1f, 1f, 1f, circleAlpha * 0.8f * pulse);

        foreach (var r in risen)
            if (r.image != null && r.frames.Length > 0)
                r.image.sprite = r.frames[(int)(Time.time * r.fps) % r.frames.Length];

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var s = sparks[i];
            s.age += Time.deltaTime;
            if (s.age >= s.life || s.rt == null)
            {
                if (s.rt != null) Destroy(s.rt.gameObject);
                sparks.RemoveAt(i);
                continue;
            }
            s.rt.anchoredPosition += s.velocity * Time.deltaTime;
            var c = s.image.color;
            c.a = 1f - s.age / s.life;
            s.image.color = c;
            sparks[i] = s;
        }
    }

    // The circle idles dimly in the hall before anything is summoned.
    public void Idle()
    {
        circleAlpha = 0.35f;
        spinSpeed = 10f;
    }
}
