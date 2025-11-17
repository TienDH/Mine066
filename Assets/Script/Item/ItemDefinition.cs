// ItemDefinition.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Inventory/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Header("ID & Visuals")]
    public int id;
    public string displayName;
    public Sprite icon;

    [Header("Rules")]
    [Min(1)] public int maxStack = 99;
    public ItemType type = ItemType.Material;

    [Header("Economy")]
    [Min(0)] public int sellPrice = 10;   // chỉ bán

    public enum ItemType { Material, Tool, Consumable, Equip }
}
