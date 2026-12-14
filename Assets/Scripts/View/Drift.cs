// Moves the object slowly along x (local) and wraps it from `maxX` back to `minX`: drifting clouds.
// The drawn position snaps to whole art pixels so the pixel edges stay sharp while it moves.
using UnityEngine;

public class Drift : MonoBehaviour
{
    public float speed = 0.2f;          // world units per second
    public float minX = -14f, maxX = 14f;
    public float pixelsPerUnit = 54f;   // of the sprite: one art pixel = 1 / pixelsPerUnit

    float x;

    void Start() => x = transform.localPosition.x;

    void Update()
    {
        x += speed * Time.deltaTime;
        if (x > maxX) x = minX;
        var p = transform.localPosition;
        p.x = Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit;
        transform.localPosition = p;
    }
}
