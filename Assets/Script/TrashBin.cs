using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))] // Để nhận raycast
public class TrashBin : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image highlight;

    public void OnDrop(PointerEventData e)
    {
        var slot = e.pointerDrag ? e.pointerDrag.GetComponent<InventorySlot>() : null;
        if (slot == null)
        {
            var payload = e.pointerDrag ? e.pointerDrag.GetComponent<DragPayload>() : null;
            slot = payload ? payload.sourceSlot : null;
        }

        if (slot != null && slot.stack != null && !slot.stack.IsEmpty)
        {
            Debug.Log($"Trash: delete {slot.stack.item.name} x{slot.stack.amount}");

            // Clear the stack (this will update UI)
            slot.Clear();

            // Notify the underlying Inventory model explicitly (preferred)
            var pi = PlayerInventory.Instance ?? FindFirstObjectByType<PlayerInventory>();
            if (pi != null && pi.Inventory != null)
            {
                pi.Inventory.NotifyChanged();
            }
        }

        if (highlight) highlight.color = Color.white;
    }


    public void OnPointerEnter(PointerEventData e)
    {
        if (highlight) highlight.color = new Color(1f, 0.6f, 0.6f, 1f);
    }
    public void OnPointerExit(PointerEventData e)
    {
        if (highlight) highlight.color = Color.white;
    }
}
