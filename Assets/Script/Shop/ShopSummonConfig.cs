using UnityEngine;

[CreateAssetMenu(menuName = "Shop/Shop Summon Config")]
public class ShopSummonConfig : ScriptableObject
{
    [Header("Cost = baseCost + costPerStep * floor(depthTiles / stepTiles)")]
    [Min(0)] public int baseCost = 50;
    [Min(0)] public int costPerStep = 25;
    [Min(1)] public int stepTiles = 10;

    [Header("Clamp")]
    [Min(0)] public int minCost = 0;
    [Min(0)] public int maxCost = 0; // 0 = no cap

    [Header("Depth Options")]
    public bool useMaxDepth = true;  // lấy độ sâu lớn nhất để giá không giảm
}
