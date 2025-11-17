// ItemStack.cs
using System;
using UnityEngine;

[Serializable]
public class ItemStack
{
    public ItemDefinition item;
    public int amount;

    public ItemStack() { }
    public ItemStack(ItemDefinition def, int amt) { item = def; amount = amt; }

    public bool IsEmpty => item == null || amount <= 0;
    public int FreeSpace => IsEmpty ? (item ? item.maxStack : 0) : Mathf.Max(0, item.maxStack - amount);

    public void Clear() { item = null; amount = 0; }

    /// Gộp thêm vào stack hiện tại (cùng item). Trả về số đã thêm.
    public int AddSome(int toAdd)
    {
        if (IsEmpty || toAdd <= 0) return 0;
        int can = Mathf.Min(FreeSpace, toAdd);
        amount += can;
        return can;
    }
}
