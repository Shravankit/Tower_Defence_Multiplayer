using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>One slot of the inventory. Drag it onto another slot to mix, or onto the map to build or upgrade.</summary>
public class InventorySlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    UnityEngine.UI.Image background;
    CanvasGroup content;
    TextMeshProUGUI count;
    bool dragging;

    public InventoryItem Item { get; private set; }

    public void Setup(InventoryItem item)
    {
        Item = item;
        RectTransform rect = (RectTransform)transform;
        background = UiKit.Image(rect, UiKit.Slot, true);

        RectTransform contentRect = UiKit.Rect("Content", rect, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(contentRect);
        content = contentRect.gameObject.AddComponent<CanvasGroup>();
        content.blocksRaycasts = false;

        BuildIcon(contentRect, item, 46f);

        RectTransform countRect = UiKit.Rect("Count", contentRect, new Vector2(1f, 0f), new Vector2(-6f, 3f), new Vector2(60f, 20f));
        count = UiKit.Label(countRect, "", 17f, UiKit.Text, TextAlignmentOptions.BottomRight);
        count.fontStyle = FontStyles.Bold;
    }

    public static void BuildIcon(RectTransform parent, InventoryItem item, float size)
    {
        if (!item.IsTower)
        {
            RectTransform element = UiKit.Rect("Icon", parent, Vector2.one * 0.5f, new Vector2(0f, 5f), Vector2.one * size);
            UiKit.Image(element, ElementInfo.TowerColor(item.Elements), false, UiKit.ElementIcon(item.Elements));
            return;
        }

        RectTransform tower = UiKit.Rect("Icon", parent, Vector2.one * 0.5f, new Vector2(0f, 5f), Vector2.one * size);
        UiKit.Image(tower, ElementInfo.TowerColor(item.Elements), false, UiKit.TowerIcon);

        // Small icons at the top left show which elements are inside
        float x = 5f;
        foreach (Element element in new[] { Element.Fire, Element.Ice, Element.Storm })
        {
            if ((item.Elements & element) == 0) continue;

            RectTransform badge = UiKit.Rect("Element", parent, new Vector2(0f, 1f), new Vector2(x, -5f), Vector2.one * 17f);
            UiKit.Image(badge, ElementInfo.TowerColor(element), false, UiKit.ElementIcon(element));
            x += 18f;
        }
    }

    public void Refresh(int gold, int towerCost)
    {
        bool has = PlayerInventory.Instance.Has(Item);

        count.text = Item.IsInfinite ? $"{towerCost}g" : has ? $"x{PlayerInventory.Instance.Count(Item)}" : "";
        count.color = Item.IsTower && gold < towerCost ? UiKit.Danger : Item.IsInfinite ? UiKit.Gold : UiKit.Text;
        content.alpha = has ? 1f : 0.22f;
    }

    public void Highlight(bool on)
    {
        background.color = on ? UiKit.Accent : UiKit.Slot;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !PlayerInventory.Instance.Has(Item)) return;

        dragging = true;
        GameHud.Instance.BeginDrag(this, data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (dragging) GameHud.Instance.Drag(data);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (!dragging) return;

        dragging = false;
        GameHud.Instance.EndDrag(data);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        GameHud.Instance.ShowHint($"<b>{Item.Name}</b>  {Describe()}");
    }

    public void OnPointerExit(PointerEventData data)
    {
        GameHud.Instance.ShowHint(null);
    }

    string Describe()
    {
        if (!Item.IsTower) return $"drag onto a tower: {ElementInfo.Describe(Item.Elements)}";

        string recipe = Item.IsInfinite || PlayerInventory.Instance.Has(Item)
            ? ""
            : $"   Recipe: {Item.Elements.ToString().Replace(", ", " + ")} + Ballista";
        return ElementInfo.Describe(Item.Elements) + recipe;
    }
}
