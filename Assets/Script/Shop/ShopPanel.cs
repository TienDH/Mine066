using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ShopPanel : MonoBehaviour
{
    [Header("Refs")]
    public PlayerInventory player;           // để trống cũng được, sẽ tự lấy Instance
    public ShopItemUI[] slots;               // KÉO ĐỦ các ShopItemUI theo thứ tự bạn muốn

    [Header("Rule")]
    public bool onlySellable = true;         // chỉ show item được phép bán (item.sellPrice > 0)
    public bool hideEmpty = true;            // nén danh sách: chỉ bơm vào các ô có vật phẩm

    bool hooked;
    Inventory _invHooked;                    // inventory hiện đang được lắng nghe

    void Awake()
    {
        if (slots == null || slots.Length == 0)
            slots = GetComponentsInChildren<ShopItemUI>(true);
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
        yield return null; // đợi 1 frame cho chắc việc khởi tạo PlayerInventory/Inventory

        if (!player)
            player = PlayerInventory.Instance ?? FindFirstObjectByType<PlayerInventory>();

        TryHook(); // thử hook ngay

        // Nếu chưa có inventory thì lắng nghe OnInventoryReady
        if (!hooked && player)
        {
            // gỡ rồi gán lại để tránh đăng ký trùng
            player.OnInventoryReady -= HandleInvReady;
            player.OnInventoryReady += HandleInvReady;
            // Debug.Log("[Shop] wait OnInventoryReady…");
        }

        // refresh sau khi hook (trường hợp đã sẵn sàng)
        SoftRefreshAll();
    }

    void HandleInvReady(Inventory inv)
    {
        // Debug.Log($"[Shop] OnInventoryReady invID={inv.GetHashCode()}");
        TryHook();       // hook lại khi đã sẵn sàng / khi Inventory bị thay thế lúc load
        SoftRefreshAll();
    }

    void TryHook()
    {
        if (!player) return;
        var inv = player.Inventory;
        if (inv == null || slots == null || slots.Length == 0) return;

        // Nếu đã hook vào inventory khác trước đó → tháo ra
        if (_invHooked != null && _invHooked != inv)
        {
            _invHooked.OnChanged -= SoftRefreshAll;
            hooked = false;
            _invHooked = null;
        }

        if (!hooked)
        {
            inv.OnChanged += SoftRefreshAll;
            _invHooked = inv;
            hooked = true;
            // Debug.Log($"[Shop] Hooked invID={inv.GetHashCode()}");
        }
    }

    void Unhook()
    {
        if (hooked && _invHooked != null)
            _invHooked.OnChanged -= SoftRefreshAll;
        hooked = false;
        _invHooked = null;
    }

    public void SoftRefreshAll()
    {
        if (!player || player.Inventory == null || slots == null) { ClearAllSlots(); return; }

        var inv = player.Inventory;
        // Gom các stack hợp lệ (!= empty, và nếu onlySellable thì sellPrice > 0)
        var list = new List<ItemStack>(inv.Slots.Count);
        for (int i = 0; i < inv.Slots.Count; i++)
        {
            var s = inv.GetSlot(i);
            if (s == null || s.IsEmpty || s.item == null) continue;
            if (onlySellable && s.item.sellPrice <= 0) continue;
            list.Add(s);
        }

        // Bơm vào các UI slot
        int count = Mathf.Min(slots.Length, list.Count);
        for (int i = 0; i < count; i++)
        {
            var ui = slots[i];
            if (!ui) continue;
            ui.Bind(list[i], this);
        }

        // Clear phần còn lại
        for (int i = count; i < slots.Length; i++)
        {
            var ui = slots[i];
            if (!ui) continue;
            ui.Clear();
        }

        // Đồng bộ túi nếu đang mở (tuỳ chọn)
        var invUI = FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (invUI) invUI.RefreshAll();
    }

    void ClearAllSlots()
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
            if (slots[i]) slots[i].Clear();
    }
}
