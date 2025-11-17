using UnityEngine;
using System.Collections;

public class InventoryUI : MonoBehaviour
{
    [Header("Refs")]
    public PlayerInventory player;
    public InventorySlot[] slots;

    bool hooked;

    void Awake()
    {
        if (slots == null || slots.Length == 0)
            slots = GetComponentsInChildren<InventorySlot>(true);
    }

    void OnEnable()
    {
        StartCoroutine(Co_Hook());
    }

    void OnDisable()
    {
        Unhook();
        if (player) player.OnInventoryReady -= HandleInvReady;
    }

    IEnumerator Co_Hook()
    {
        yield return null; // đợi 1 frame

        if (!player)
            player = PlayerInventory.Instance ?? FindFirstObjectByType<PlayerInventory>();

        TryHook(); // thử ngay

        // Nếu chưa có inventory thì lắng nghe OnInventoryReady
        if (!hooked && player)
        {
            Debug.Log("[InvUI] wait OnInventoryReady…");
            player.OnInventoryReady -= HandleInvReady;
            player.OnInventoryReady += HandleInvReady;
        }
    }

    void HandleInvReady(Inventory inv)
    {
        Debug.Log($"[InvUI] OnInventoryReady invID={inv.GetHashCode()}");
        TryHook();       // hook lại khi đã sẵn sàng
        if (hooked) RefreshAll();
    }

    void TryHook()
    {
        var inv = player ? player.Inventory : null;
        Debug.Log($"[InvUI.TryHook] ui={GetInstanceID()} player={(player?player.name:"null")} inv={(inv!=null)} invID={(inv!=null?inv.GetHashCode():0)}");

        if (!player || inv == null || slots == null || slots.Length == 0) return;

        if (!hooked)
        {
            inv.OnChanged += RefreshAll;
            hooked = true;
            Debug.Log($"[InvUI.Hooked] ui={GetInstanceID()} invID={inv.GetHashCode()}");
        }
    }

    void Unhook()
    {
        if (hooked && player && player.Inventory != null)
            player.Inventory.OnChanged -= RefreshAll;
        hooked = false;
    }

    public void RefreshAll()
    {
        if (!player || player.Inventory == null || slots == null) return;

        var inv = player.Inventory;
        int n = Mathf.Min(slots.Length, inv.Slots.Count);
        Debug.Log($"[InvUI.Refresh] ui={GetInstanceID()} invID={inv.GetHashCode()} draw={n}");

        for (int i = 0; i < n; i++)
        {
            var data = inv.GetSlot(i);
            slots[i].Bind(data);
            // Debug.Log($"[InvUI.Slot] i={i} {(data?.item?data.item.name:"--")} x{(data!=null?data.amount:0)}");
        }
        for (int i = n; i < slots.Length; i++)
        {
            slots[i].stack = null;
            slots[i].Refresh();
        }
    }
}
