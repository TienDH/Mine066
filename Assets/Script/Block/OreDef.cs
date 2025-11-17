using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Mine2D/Ore Def", fileName = "OreDef")]
public class OreDef : ScriptableObject
{
    [Header("Tile")]
    public TileBase tile;

    [Header("Depth (y là số âm đi xuống)")]
    [Tooltip("Ví dụ: minDepth=-1 (ngay dưới mặt), maxDepth=-999 (rất sâu). y phải trong [maxDepth .. minDepth].")]
    public int minDepth = -4;     // gần mặt (ít âm)
    public int maxDepth = -150;   // sâu (âm lớn)

    [Header("Spawn chance")]
    [Range(0f, 1f)]
    public float seedChancePerTile = 0.0025f; // xác suất mồi cho mỗi ô

    [Header("Vein size")]
    public int veinSizeMin = 3;
    public int veinSizeMax = 9;

    [Header("Branching")]
    [Range(0f, 1f)]
    public float branchChance = 0.45f;

    [Header("Placement rules")]
    [Tooltip("Nếu bật, quặng sẽ KHÔNG được sinh ở ô lộ thiên (bị kề không khí).")]
    public bool avoidExposedToAir = true;
}
