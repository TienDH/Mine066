using UnityEngine;

[CreateAssetMenu(menuName = "Mining/Pickaxe Definition")]
public class PickaxeDefinition : ScriptableObject
{
    [Header("ID & UI")]
    public int id;
    public string displayName;
    public Sprite icon;

    [Header("Stats")]
    [Min(0.1f)] public float basePower = 1f;
    [Min(1)] public int maxDurability = 100;
    [Min(1)] public int durabilityLossPerBlock = 1;

    [Header("Economy")]
    [Min(0)] public int repairFullCost = 100;  // phí sửa full
    [Min(0)] public int upgradeCost = 150;  // phí nâng từ CÚP NÀY lên cúp kế tiếp

    [Header("In-hand Visual")]
    public Sprite handSprite; // nếu rỗng sẽ dùng icon
}
