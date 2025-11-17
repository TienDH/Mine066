//using UnityEngine;
//using UnityEngine.UI;
//using UnityEngine.EventSystems;

//public class SlotDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
//{
//    public Canvas canvas;                // Canvas chính của UI
//    public Image dragIcon;               // Image tự do đi theo con trỏ (UI)
//    public Inventory inventory;          // set bởi InventoryUI.Init

//    InventorySlot fromSlot;
//    bool dragging;
//    public bool IsDragging => dragging;

//    public void Init(Inventory inv) => inventory = inv;

//    void Start()
//    {
//        if (!canvas) canvas = GetComponentInParent<Canvas>();
//        if (dragIcon) dragIcon.enabled = false;
//    }

//    public void BeginDrag(InventorySlot slot)
//    {
//        fromSlot = slot;
//        dragging = true;
//        if (dragIcon && !slot.IsEmpty)
//        {
//            dragIcon.sprite = slot.stack.item.icon;
//            dragIcon.enabled = true;
//            dragIcon.transform.position = Input.mousePosition;
//        }
//    }

//    public void DropOn(InventorySlot target)
//    {
//        if (!dragging || fromSlot == null) return;

//        if (target == fromSlot) { CancelDrag(); return; }

//        // merge same item first
//        if (!fromSlot.IsEmpty && !target.IsEmpty &&
//            target.stack.item == fromSlot.stack.item && !target.stack.IsFull)
//        {
//            inventory.Merge(fromSlot, target);
//        }
//        else if (target.IsEmpty)
//        {
//            // Move whole stack
//            target.Set(fromSlot.stack);
//            fromSlot.Clear();
//            inventory.OnChanged?.Invoke();
//        }
//        else
//        {
//            // swap
//            inventory.Swap(fromSlot, target);
//        }
//        CancelDrag();
//    }

//    void CancelDrag()
//    {
//        dragging = false;
//        fromSlot = null;
//        if (dragIcon) dragIcon.enabled = false;
//    }

//    // Interface-bridge (for UI event triggers on a top-level drag area if needed)
//    public void OnBeginDrag(PointerEventData eventData) { }
//    public void OnDrag(PointerEventData eventData)
//    {
//        if (dragIcon && dragIcon.enabled)
//            dragIcon.transform.position = eventData.position;
//    }
//    public void OnEndDrag(PointerEventData eventData) { CancelDrag(); }
//}
