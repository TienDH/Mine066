using UnityEngine;
using UnityEngine.Tilemaps;

[System.Serializable]
public class LayerDef
{
    [Header("Identity")]
    public string id = "Stone";

    [Header("Tile (foreground)")]
    public TileBase tile;                    // bắt buộc

    [Header("Thickness / Extent")]
    [Min(0)] public int thickness = 32;      // độ dày theo Y
    public bool extendsToBottom = false;     // nếu true: kéo tới đáy map

    [Header("Edge Noise (làm mép tầng lượn theo X)")]
    [Range(0f, 1f)] public float edgeNoiseScale = 0.07f; // 0 = tắt
    [Min(0)] public int edgeAmplitude = 0;               // biên độ ± theo ô

    [Header("Buffer (tuỳ chọn)")]
    [Min(0)] public int bufferRows = 0; // hiện không ảnh hưởng (tầng luôn đặc)
}
