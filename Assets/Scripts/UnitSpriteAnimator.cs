using System.Collections.Generic;
using UnityEngine;

// Plays sliced sprite-sheet frames on a SpriteRenderer. Clips come from the battle builder
// (Tools > Create 3v3 Battle From JSON) or, at runtime, from a MonsterData via SetClips.
[RequireComponent(typeof(SpriteRenderer))]
public class UnitSpriteAnimator : MonoBehaviour
{
    [System.Serializable]
    public class Clip
    {
        public string name;
        public float fps = 12.5f;
        public bool loop;
        public Sprite[] frames;
    }

    public List<Clip> clips = new List<Clip>();
    public string defaultClip = "idle";
    public float speed = 1f;   // playback rate (2 = twice as fast); Duration() is at speed 1

    SpriteRenderer sr;
    Clip current;
    float time;

    // Length of a clip in seconds (0 if it doesn't exist).
    public float Duration(string clipName)
    {
        var clip = clips.Find(c => c.name == clipName);
        return clip == null || clip.fps <= 0f ? 0f : clip.frames.Length / clip.fps;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        Play(defaultClip);
    }

    // Swaps in another monster's animations at runtime (copies the list) and restarts the default clip.
    public void SetClips(IEnumerable<Clip> source)
    {
        clips = new List<Clip>();
        foreach (var c in source)
            clips.Add(new Clip { name = c.name, fps = c.fps, loop = c.loop, frames = c.frames });
        current = null;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        Play(defaultClip);
    }

    public void Play(string clipName)
    {
        if (current != null && current.name == clipName) return;
        var clip = clips.Find(c => c.name == clipName);
        if (clip == null || clip.frames == null || clip.frames.Length == 0)
        {
            Debug.LogWarning($"[UnitSpriteAnimator] No clip '{clipName}' on {name}");
            return;
        }
        current = clip;
        time = 0f;
        sr.sprite = clip.frames[0];
    }

    void Update()
    {
        if (current == null) return;
        time += Time.deltaTime * speed;
        int i = (int)(time * current.fps);
        int n = current.frames.Length;
        if (i >= n)
        {
            if (current.loop) i %= n;
            else if (current.name == "death") i = n - 1; // stay down
            else { speed = 1f; Play(defaultClip); return; }   // back to idle at normal pace
        }
        sr.sprite = current.frames[i];
    }
}
