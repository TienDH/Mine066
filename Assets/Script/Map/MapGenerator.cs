using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[ExecuteAlways]
public class MapGenerator : MonoBehaviour
{
    [Header("Refs")]
    public MapConfig config;                 // Asset gốc (KHÔNG mutate ở runtime)

    // TẤT CẢ block (đất/đá/quặng) ghi vào đây
    public Tilemap groundTilemap;
    // Nền (wall) phía sau – tuỳ chọn
    public Tilemap backgroundTilemap;

    [Header("No-Gen Mask (vẽ trước để chừa chỗ)")]
    [Tooltip("Vẽ tile lên tilemap này để đánh dấu vùng KHÔNG generate.")]
    public Tilemap noGenMask;
    [Tooltip("Chừa ground trong vùng mask.")] public bool maskStopsGround = true;
    [Tooltip("Chừa background trong vùng mask.")] public bool maskStopsBackground = true;
    [Tooltip("Chừa ore (quặng) trong vùng mask.")] public bool maskStopsOres = true;
    [Tooltip("Sau khi generate xong, xoá mọi tile ground/background nằm BÊN TRONG mask (đảm bảo rỗng).")]
    public bool clearInsideMaskToAir = true;

    [Header("Actions")]
    public bool clearOnGenerate = true;
    public bool generateOnStart = false;

    [Header("Background rule")]
    [Tooltip("Nếu OFF: ô grass không đặt nền để thấy bầu trời.")]
    public bool placeBackgroundForGrass = false;

    // ===== Runtime config =====
    MapConfig runtimeConfig;
    System.Random rng;
    HashSet<Vector3Int> _maskCells;

    public MapConfig Current
    {
        get
        {
            if (Application.isPlaying)
            {
                EnsureRuntime();
                return runtimeConfig != null ? runtimeConfig : config;
            }
            return config;
        }
    }

    void EnsureRuntime()
    {
        if (!Application.isPlaying) return;
        if (runtimeConfig == null && config != null)
            runtimeConfig = Instantiate(config);
    }

    public void ResetRuntimeFromAsset()
    {
        if (config == null) { runtimeConfig = null; return; }
        runtimeConfig = Instantiate(config);
    }

    public void ApplyMetaToRuntime(int seed, int w, int h)
    {
        EnsureRuntime();
        var cfg = Current;
        if (cfg == null) return;
        cfg.seed = seed;
        cfg.width = Mathf.Max(1, w);
        cfg.height = Mathf.Max(8, h);
    }

    // ===== Debug / Safety gate =====
    [Header("Debug / Safety")]
    public bool onlyAllowExplicitGenerate = true;
    public bool logStackTraceOnGenerate = true;
    bool _explicitGate = false;

    public void GenerateExplicit(string reason = "")
    {
        _explicitGate = true;
        try
        {
            if (!string.IsNullOrEmpty(reason))
                Debug.Log($"[Gen][EXPLICIT] reason='{reason}'");
            Generate();
        }
        finally
        {
            _explicitGate = false;
        }
    }

    void Start()
    {
        if (Application.isPlaying && generateOnStart) Generate();
    }

#if UNITY_EDITOR
    [ContextMenu("Generate Map")]
    public void GenerateContext() => Generate();
#endif

    public void Generate()
    {
        if (onlyAllowExplicitGenerate && !_explicitGate)
        {
            Debug.LogWarning("[Gen][BLOCKED] Generate() bị chặn: onlyAllowExplicitGenerate=true (hãy gọi GenerateExplicit).");
            if (logStackTraceOnGenerate) Debug.Log(StackTraceUtility.ExtractStackTrace());
            return;
        }

        var cfg = Current;
        if (!cfg || !groundTilemap || !backgroundTilemap)
        {
            Debug.LogWarning("Missing refs/config (need ground & background Tilemaps).");
            return;
        }

        if (Application.isPlaying) EnsureRuntime();

        rng = new System.Random(cfg.seed);

        if (logStackTraceOnGenerate)
        {
            Debug.Log($"[Gen] seed={cfg.seed} w={cfg.width} h={cfg.height}");
            Debug.Log(StackTraceUtility.ExtractStackTrace());
        }

        BuildMaskSet();

        if (clearOnGenerate)
        {
            groundTilemap.ClearAllTiles();
            backgroundTilemap.ClearAllTiles();
        }

        int W = Mathf.Max(1, cfg.width);
        int H = Mathf.Max(8, cfg.height);

        // Sinh địa hình cột theo x
        for (int x = 0; x < W; x++)
        {
            int surfaceY = GetSurfaceY(x);
            PlaceColumn(x, surfaceY, H);
        }

        // Viền bedrock
        PlaceBedrockBorders(W, H);

        // Quặng
        foreach (var ore in cfg.ores)
        {
            if (!ore || !ore.tile) continue;
            SpawnOreSmallClusters(ore); // có falloff theo lớp + mép map
        }

        if (clearInsideMaskToAir) ClearInsideMaskToAir();

        Debug.Log("Generate xong (respect no-gen mask + per-layer ore falloff).");
    }

    // ================== MASK ==================
    void BuildMaskSet()
    {
        _maskCells = new HashSet<Vector3Int>();
        if (!noGenMask) return;

        BoundsInt b = noGenMask.cellBounds;
        for (int x = b.xMin; x < b.xMax; x++)
            for (int y = b.yMin; y < b.yMax; y++)
            {
                var p = new Vector3Int(x, y, 0);
                if (noGenMask.HasTile(p)) _maskCells.Add(p);
            }
    }

    bool IsMasked(Vector3Int p) => _maskCells != null && _maskCells.Contains(p);

    void ClearInsideMaskToAir()
    {
        if (_maskCells == null || _maskCells.Count == 0) return;
        foreach (var p in _maskCells)
        {
            if (maskStopsGround) groundTilemap.SetTile(p, null);
            if (maskStopsBackground) backgroundTilemap.SetTile(p, null);
        }
    }

    // ================== SURFACE/LAYERS ==================
    int GetSurfaceY(int x)
    {
        var cfg = Current;
        float nx = (x + cfg.seed * 0.37f) * cfg.surfaceNoiseScale;
        int offset = Mathf.RoundToInt((Mathf.PerlinNoise(nx, 0.123f) - 0.5f) * 2f * cfg.surfaceAmplitude);
        return cfg.baseSurfaceY + offset;
    }

    void SetSameFGandBG(Vector3Int p, TileBase tile, bool isGrass = false)
    {
        if (!tile) return;

        if (!(IsMasked(p) && maskStopsGround))
            groundTilemap.SetTile(p, tile);

        bool wantBG = !(isGrass && !placeBackgroundForGrass);
        if (wantBG && !(IsMasked(p) && maskStopsBackground))
            backgroundTilemap.SetTile(p, tile);
    }

    void PlaceColumn(int x, int surfaceY, int H)
    {
        var cfg = Current;

        // A) Grass
        if (cfg.grassTile)
            SetSameFGandBG(new Vector3Int(x, surfaceY, 0), cfg.grassTile, isGrass: true);

        // B) Dirt
        int dirtDepthLocal = CalcDirtDepthLocal(x);
        int dirtBottomY = surfaceY - dirtDepthLocal;

        for (int y = surfaceY; y > dirtBottomY; y--)
        {
            var p = new Vector3Int(x, y, 0);
            SetSameFGandBG(p, cfg.dirtTile);
        }

        // C) Layers
        int currentTopY = dirtBottomY;

        for (int i = 0; i < cfg.layers.Count; i++)
        {
            var layer = cfg.layers[i];
            if (layer == null || layer.tile == null) continue;

            int layerBottomY = CalcLayerBottomYForColumn(x, currentTopY, layer, H);
            if (layerBottomY >= currentTopY) continue;

            int topInclusive = currentTopY;
            int bottomInclusive = Mathf.Max(layerBottomY, -H + 1);

            for (int y = topInclusive; y >= bottomInclusive; y--)
            {
                var p = new Vector3Int(x, y, 0);
                SetSameFGandBG(p, layer.tile);
            }

            currentTopY = layerBottomY;
            if (layer.extendsToBottom && currentTopY <= -H + 1) break;
        }
    }

    int CalcDirtDepthLocal(int x)
    {
        var cfg = Current;
        int jitter = 0;
        if (cfg.dirtDepthJitter > 0 && cfg.dirtJitterNoiseScale > 0f)
        {
            float jx = (x - cfg.seed * 0.21f) * cfg.dirtJitterNoiseScale;
            jitter = Mathf.RoundToInt((Mathf.PerlinNoise(jx, 0.77f) - 0.5f) * 2f * cfg.dirtDepthJitter);
        }
        return Mathf.Max(1, cfg.dirtDepth + jitter);
    }

    int CalcLayerBottomYForColumn(int x, int currentTopY, LayerDef layer, int H)
    {
        int baseBottom = currentTopY - Mathf.Max(0, layer.thickness);

        if (layer.extendsToBottom)
            return -H + 1;

        if (layer.edgeAmplitude > 0 && layer.edgeNoiseScale > 0f)
        {
            var cfg = Current; // scope riêng
            float nx = (x + cfg.seed * 0.1337f) * layer.edgeNoiseScale;
            int edgeOffset = Mathf.RoundToInt((Mathf.PerlinNoise(nx, 0.5f) - 0.5f) * 2 * layer.edgeAmplitude);
            baseBottom += edgeOffset;
        }

        baseBottom = Mathf.Max(baseBottom, -H + 1);
        if (baseBottom >= currentTopY) baseBottom = currentTopY - 1;
        return baseBottom;
    }

    void PlaceBedrockBorders(int W, int H)
    {
        var cfg = Current;
        if (!cfg.bedrockTile) return;

        for (int y = 1; y > -H; y--)
        {
            var L = new Vector3Int(-1, y, 0);
            var R = new Vector3Int(W, y, 0);
            if (!(IsMasked(L) && maskStopsGround)) SetSameFGandBG(L, cfg.bedrockTile);
            if (!(IsMasked(R) && maskStopsGround)) SetSameFGandBG(R, cfg.bedrockTile);
        }

        for (int x = -1; x <= W; x++)
        {
            var p = new Vector3Int(x, -H, 0);
            if (!(IsMasked(p) && maskStopsGround)) SetSameFGandBG(p, cfg.bedrockTile);
        }
    }

    // ================== ORES ==================
    void SpawnOreSmallClusters(OreDef ore)
    {
        var cfg = Current;
        int W = cfg.width;
        int H = cfg.height;

        for (int x = 0; x < W; x++)
        {
            // Hệ số theo mép cho cột x
            float edgeMul = ComputeEdgeMultiplierGlobal(x, W);

            for (int y = -1; y > -H + 1; y--)
            {
                if (!IsInDepth(ore, y)) continue;

                var p = new Vector3Int(x, y, 0);

                // Hệ số theo độ sâu của CHÍNH LỚP chứa ô p (reset mỗi lớp)
                float layerMul = ComputePerLayerDepthMul(p);

                // Xác suất cuối:
                double prob = ore.seedChancePerTile * edgeMul * layerMul;
                if (rng.NextDouble() > prob) continue;

                if (!CanPlaceOreAt(p, ore)) continue;

                int targetSize = rng.Next(ore.veinSizeMin, ore.veinSizeMax + 1);
                GrowTinyVeinWithMul(p, targetSize, ore, layerMul * edgeMul);
            }
        }
    }

    // Vein: cho phép nhánh “yếu” hơn ở vùng hiếm
    void GrowTinyVeinWithMul(Vector3Int start, int targetSize, OreDef ore, float densityMul)
    {
        int placed = 0;
        var stack = new Stack<Vector3Int>();
        stack.Push(start);

        float branch = Mathf.Clamp01(ore.branchChance * Mathf.Lerp(0.5f, 1f, densityMul));

        while (stack.Count > 0 && placed < targetSize)
        {
            var p = stack.Pop();
            if (!CanPlaceOreAt(p, ore)) continue;

            if (!(IsMasked(p) && maskStopsOres))
                groundTilemap.SetTile(p, ore.tile);

            placed++;

            TryPush(p + Vector3Int.right);
            TryPush(p + Vector3Int.left);
            TryPush(p + Vector3Int.up);
            TryPush(p + Vector3Int.down);

            void TryPush(Vector3Int np)
            {
                if (placed >= targetSize) return;
                if (!CanPlaceOreAt(np, ore)) return;
                if (rng.NextDouble() < branch) stack.Push(np);
            }
        }
    }

    bool IsSolid(Vector3Int p) => groundTilemap.GetTile(p) != null;

    bool CanPlaceOreAt(Vector3Int p, OreDef ore)
    {
        if (IsMasked(p) && maskStopsOres) return false;

        var baseTile = groundTilemap.GetTile(p);
        if (baseTile == null) return false;               // không mọc trên không khí
        if (baseTile == Current.bedrockTile) return false;

        if (ore.avoidExposedToAir)
        {
            if (!IsSolid(p + Vector3Int.up)) return false;
            if (!IsSolid(p + Vector3Int.down)) return false;
            if (!IsSolid(p + Vector3Int.left)) return false;
            if (!IsSolid(p + Vector3Int.right)) return false;
        }
        return true;
    }

    bool IsInDepth(OreDef ore, int y)
    {
        return y <= ore.minDepth && y >= ore.maxDepth;
    }

    // ================== FALL0FF HELPERS ==================

    // Mép map (trái/phải) – global
    float ComputeEdgeMultiplierGlobal(int x, int W)
    {
        var cfg = Current;
        if (cfg.edgeFalloffWidthTiles <= 0) return 1f;
        int distToEdge = Mathf.Min(x, (W - 1) - x);
        float t = Mathf.Clamp01(distToEdge / (float)cfg.edgeFalloffWidthTiles);
        float shaped = Mathf.Pow(t, cfg.edgeFalloffPower);
        return Mathf.Lerp(cfg.edgeMinMultiplier, 1f, shaped);
    }

    // Tìm span (đỉnh–đáy) của CHÍNH LỚP chứa p trong cột p.x
    void FindLayerSpanInColumn(Vector3Int p, TileBase tile, out int topY, out int botY)
    {
        topY = p.y;
        botY = p.y;

        // đi lên tới khi đổi tile
        var q = p;
        while (groundTilemap.GetTile(q + Vector3Int.up) == tile) { topY++; q += Vector3Int.up; }

        // đi xuống tới khi đổi tile
        q = p;
        while (groundTilemap.GetTile(q + Vector3Int.down) == tile) { botY--; q += Vector3Int.down; }
    }

    // Hệ số theo độ sâu TRONG LỚP (reset mỗi lớp)
    float ComputePerLayerDepthMul(Vector3Int p)
    {
        var cfg = Current;
        if (!cfg.usePerLayerDepthFalloff) return 1f;

        var tile = groundTilemap.GetTile(p);
        if (tile == null) return 1f; // không khí

        FindLayerSpanInColumn(p, tile, out int topY, out int botY);
        if (topY <= botY) return 1f;

        // t = 0 ở mép trên lớp, 1 ở mép dưới lớp
        float t = Mathf.InverseLerp(topY, botY, p.y);
        float shaped = Mathf.Pow(Mathf.Clamp01(t), cfg.perLayerDepthFalloffPower);
        return Mathf.Lerp(cfg.perLayerDepthMinMultiplier, 1f, shaped);
    }
}
