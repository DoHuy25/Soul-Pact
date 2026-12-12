using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Invisible clickable area over one castle building: reports hover and click to the lobby.
// If Polygon is set (local points, relative to this rect's pivot), only clicks inside it count.
public class CastleHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ICanvasRaycastFilter
{
    public Action Enter, Exit, Click;
    public Vector2[] Polygon;

    public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
    public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Click?.Invoke();
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (Polygon == null || Polygon.Length < 3) return true;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eventCamera, out var p))
            return false;
        bool inside = false;
        for (int i = 0, j = Polygon.Length - 1; i < Polygon.Length; j = i++)
        {
            Vector2 a = Polygon[i], b = Polygon[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
