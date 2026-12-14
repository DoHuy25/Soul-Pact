// Plays a looping frame animation on the SpriteRenderer (swaying trees and bushes, water foam, sheep).
// Each copy starts on a random frame so a row of the same prop does not move in step.
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    public Sprite[] frames = new Sprite[0];
    public float fps = 8f;

    SpriteRenderer sr;
    float offset;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        offset = Random.value * 10f;
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        sr.sprite = frames[(int)((Time.time + offset) * fps) % frames.Length];
    }
}
