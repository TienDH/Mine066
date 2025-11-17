// InventorySlot.cs
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class InventorySlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI")]
    public Image icon;
    public TextMeshProUGUI amountText;

    [HideInInspector] public ItemStack stack; // Bind từ InventoryUI

    Transform iconOriginalParent;
    Canvas canvas;
    DragPayload payload;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        Refresh();
    }

    // GỌI TỪ InventoryUI
    public void Bind(ItemStack data)
    {
        stack = data;
        Refresh();
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (stack == null || stack.IsEmpty || icon == null) return;

        payload = gameObject.GetComponent<DragPayload>();
        if (!payload) payload = gameObject.AddComponent<DragPayload>();
        payload.sourceSlot = this;

        iconOriginalParent = icon.transform.parent;
        icon.raycastTarget = false;
        icon.transform.SetParent(canvas.transform, true);
        icon.transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData e)
    {
        if (stack == null || stack.IsEmpty || icon == null) return;
        icon.rectTransform.position = e.position;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!icon) return;
        icon.transform.SetParent(iconOriginalParent, false);
        icon.rectTransform.anchoredPosition = Vector2.zero;
        icon.raycastTarget = true;
        if (payload) payload.sourceSlot = null;
    }

    public void Clear()
    {
        if (stack != null) stack.Clear();
        Refresh();
    }

    public void Refresh()
    {
        if (!icon || !amountText) return;

        if (stack == null || stack.IsEmpty)
        {
            icon.enabled = false;
            amountText.text = "";
        }
        else
        {
            icon.enabled = true;
            icon.sprite = stack.item.icon;
            amountText.text = stack.amount > 1 ? stack.amount.ToString() : "";
        }
    }
}
