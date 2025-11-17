using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Mine2D/Map Config", fileName = "MapConfig")]
public class MapConfig : ScriptableObject
{
    [Header("World & Seed")]
    public int width = 256;
    public int height = 192;
    public int seed = 12345;

    [Header("Base Tiles (cứng)")]
    public TileBase grassTile;   // đúng 1 ô mặt đất mỗi cột
    public TileBase dirtTile;    // dirt đặc ngay dưới grass
    public TileBase bedrockTile; // viền trái/phải + đáy

    [Header("Surface (mặt đất gợn sóng)")]
    public int baseSurfaceY = 0;
    public int surfaceAmplitude = 3;
    [Range(0.01f, 0.2f)]
    public float surfaceNoiseScale = 0.05f;

    [Header("Dirt (ngay dưới grass)")]
    public int dirtDepth = 16;
    [Range(0, 12)] public int dirtDepthJitter = 2;
    [Range(0.02f, 0.3f)]
    public float dirtJitterNoiseScale = 0.12f;

    [Header("Custom Layers (foreground only)")]
    [Tooltip("Các tầng: stone, lava, ice, ... theo thứ tự từ trên xuống.")]
    public List<LayerDef> layers = new List<LayerDef>();

    [Header("Ores")]
    public List<OreDef> ores = new List<OreDef>();

    // ======= ORE SPAWN TUNING =======

    [Header("Edge Falloff (áp dụng toàn bản đồ)")]
    [Tooltip("Bề rộng vùng mép giảm mật độ (ô). 0 = tắt hiệu ứng mép.")]
    [Min(0)] public int edgeFalloffWidthTiles = 32;
    [Tooltip("Độ dốc hồi về 1 khi đi từ mép vào giữa. 1=tuyến tính, >1=dốc mạnh.")]
    [Min(0.01f)] public float edgeFalloffPower = 1.2f;
    [Tooltip("Hệ số tối thiểu ngay sát mép (0..1).")]
    [Range(0f, 1f)] public float edgeMinMultiplier = 0.25f;

    [Header("Per-Layer Depth Falloff (áp dụng giống nhau cho MỌI layer)")]
    [Tooltip("Nếu bật, mỗi lớp (dirt/stone/...) sẽ có đường cong: đầu lớp ít → đáy lớp nhiều.")]
    public bool usePerLayerDepthFalloff = true;
    [Tooltip("Độ dốc tăng mật độ về phía đáy của CHÍNH LỚP đó. 1=tuyến tính, >1=dốc mạnh.")]
    [Min(0.01f)] public float perLayerDepthFalloffPower = 1.5f;
    [Tooltip("Hệ số tối thiểu sát mép trên của lớp (0..1).")]
    [Range(0f, 1f)] public float perLayerDepthMinMultiplier = 0.1f;
}
