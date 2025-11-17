using System;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    [Header("Inventory")]
    public int capacity = 16;

    public Inventory Inventory { get; private set; }
    public event Action<Inventory> OnInventoryReady; // báo cho UI

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Tạo inventory càng sớm càng tốt (trước UI OnEnable)
        if (Inventory == null) CreateInventory();
    }

    public void CreateInventory(int capOverride = -1)
    {
        int cap = capOverride > 0 ? capOverride : Mathf.Max(1, capacity);
        Inventory = new Inventory(cap);
        Debug.Log($"[PI] Inventory created invID={Inventory.GetHashCode()} cap={cap}");
        OnInventoryReady?.Invoke(Inventory);   // 🔔 báo UI
    }

    // Ví dụ: nếu bạn load từ save và thay Inventory, nhớ gọi lại sự kiện:
    public void ApplyLoadedInventory(Inventory loaded)
    {
        Inventory = loaded;
        Debug.Log($"[PI] Inventory loaded invID={Inventory.GetHashCode()} cap={Inventory.Slots.Count}");
        OnInventoryReady?.Invoke(Inventory);
    }
}
