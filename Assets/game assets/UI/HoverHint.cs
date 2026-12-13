using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Shows a description in the inventory panel while the mouse is over this element.</summary>
public class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Func<string> Text;

    public void OnPointerEnter(PointerEventData data)
    {
        GameHud.Instance.ShowHint(Text());
    }

    public void OnPointerExit(PointerEventData data)
    {
        GameHud.Instance.ShowHint(null);
    }
}
