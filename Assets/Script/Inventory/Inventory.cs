// Inventory.cs
using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory
{
    public readonly List<ItemStack> Slots;
    public event Action OnChanged;

    public Inventory(int capacity)
    {
        Slots = new List<ItemStack>(capacity);
        for (int i = 0; i < capacity; i++) Slots.Add(new ItemStack());
        Debug.Log($"[Inv.Init] this={GetInstanceIDSafe()} capacity={capacity}");
    }

    public ItemStack GetSlot(int i) => (i >= 0 && i < Slots.Count) ? Slots[i] : null;

    public void SetSlot(int i, ItemDefinition def, int amt)
    {
        if (i < 0 || i >= Slots.Count) return;
        Slots[i].item = def;
        Slots[i].amount = amt;
        Debug.Log($"[Inv.SetSlot] this={GetInstanceIDSafe()} i={i} -> {(def?def.name:"null")} x{amt}");
        Fire();
    }

    /// Thêm toàn bộ, ưu tiên gộp stack đã có, sau đó đổ vào ô trống. Trả về số còn dư.
    public int Add(ItemDefinition def, int amount)
    {
        if (!def || amount <= 0) return amount;

        int want = amount;
        Debug.Log($"[Inv.Add] this={GetInstanceIDSafe()} item={def.name} x{amount}");
        DumpSlots("BEFORE");

        // Gộp vào stack cùng loại
        for (int i = 0; i < Slots.Count && amount > 0; i++)
        {
            var s = Slots[i];
            if (!s.IsEmpty && s.item == def)
            {
                int put = s.AddSome(amount);  // giả định AddSome tôn trọng maxStack
                amount -= put;
                if (put > 0)
                    Debug.Log($"[Inv.Stack] this={GetInstanceIDSafe()} slot={i} +{put} -> now={s.amount}");
            }
        }

        // Đổ vào các ô trống
        for (int i = 0; i < Slots.Count && amount > 0; i++)
        {
            var s = Slots[i];
            if (s.IsEmpty)
            {
                int put = Mathf.Min(def.maxStack, amount);
                s.item = def;
                s.amount = put;
                amount -= put;
                Debug.Log($"[Inv.NewSlot] this={GetInstanceIDSafe()} slot={i} set {def.name} x{put}");
            }
        }

        int leftover = amount; // >0 nếu hết chỗ
        bool changed = (leftover != want);

        Debug.Log($"[Inv.Add.Result] this={GetInstanceIDSafe()} changed={changed} leftover={leftover}");
        DumpSlots("AFTER");

        Fire(changed);
        return leftover;
    }

    /// Trừ bớt ở slot i. Trả về số đã trừ.
    public int RemoveAt(int slotIndex, int amount)
    {
        var s = GetSlot(slotIndex);
        if (s == null || s.IsEmpty || amount <= 0) return 0;

        int taken = Mathf.Min(s.amount, amount);
        s.amount -= taken;
        if (s.amount <= 0) s.Clear();

        Debug.Log($"[Inv.RemoveAt] this={GetInstanceIDSafe()} slot={slotIndex} -{taken}");
        Fire(true);
        return taken;
    }

    // === Helpers để debug ===

    /// Tổng số lượng của một ItemDefinition trong inventory (dùng đối chiếu log)
    public int TotalCountOf(ItemDefinition def)
    {
        if (!def) return 0;
        int c = 0;
        for (int i = 0; i < Slots.Count; i++)
            if (!Slots[i].IsEmpty && Slots[i].item == def) c += Slots[i].amount;
        return c;
    }

    void DumpSlots(string tag)
    {
        // In gọn 10 slot đầu cho dễ nhìn
        int n = Mathf.Min(10, Slots.Count);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append($"[Inv.Dump.{tag}] this={GetInstanceIDSafe()} ");
        for (int i = 0; i < n; i++)
        {
            var s = Slots[i];
            if (s.IsEmpty) sb.Append($"|{i}: -- ");
            else sb.Append($"|{i}: {s.item.name} x{s.amount} ");
        }
        Debug.Log(sb.ToString());
    }

    void Fire(bool changed = true)
    {
        int listeners = OnChanged?.GetInvocationList().Length ?? 0;
        Debug.Log($"[Inv.Fire] this={GetInstanceIDSafe()} changed={changed} listeners={listeners}");
        if (changed) OnChanged?.Invoke();
    }

    // để log ra “ID” dễ nhận biết trong Console
    int GetInstanceIDSafe() => this.GetHashCode(); // class thuần C#, không kế thừa UnityEngine.Object
    public void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

}
