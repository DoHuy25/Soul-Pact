using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Shows the gem markers beside a menu item while the mouse is over it.
public class HoverMarkers : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public List<GameObject> Markers = new List<GameObject>();

    public void OnPointerEnter(PointerEventData e) => Set(true);
    public void OnPointerExit(PointerEventData e) => Set(false);
    void OnDisable() => Set(false);

    void Set(bool on)
    {
        foreach (var m in Markers) if (m != null) m.SetActive(on);
    }
}
