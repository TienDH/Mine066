using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TerrariaMiningController : MonoBehaviour
{
    [Header("Refs")]
    public Transform player;
    public Tilemap groundTilemap;   // TẤT CẢ block + ore
    public Tilemap crackTilemap;    // overlay nứt
    public Tilemap targetTilemap;   // overlay highlight
    public TileBase targetHighlightTile;

    [Header("Block Data")]
    public BlockType[] blockTypes;  // gồm cả tile block & tile quặng
    public TileBase[] crackStages;

    [Header("Special Tiles")]
    public TileBase rainbowTile; // Kéo tile 7 màu vào đây trong Inspector (dùng để detect win)

    [Header("Mining Settings")]
    [Range(0f, 1f)] public float deadzone = 0.45f;
    public int maxReachTiles = 3;
    public float toolPower = 1f;

    [Header("Audio (mining)")]
    [Tooltip("Tiếng đào lặp trong lúc đang phá")]
    public AudioClip miningLoopClip;
    [Tooltip("Tiếng vỡ 1 phát khi block bị phá xong")]
    public AudioClip breakOneShotClip;
    [Range(0f,1f)] public float miningLoopVolume = 1f;
    [Range(0f,1f)] public float breakVolume = 1f;

    Dictionary<TileBase, BlockType> typeLookup;
    Vector2 inputDir;
    float cellWorldStep;

    Vector3Int currentCell = new Vector3Int(int.MinValue, int.MinValue, 0);
    BlockType currentType;
    float progress;
    int lastCrackStage = -1;

    // AudioSource nội bộ chỉ dùng cho tiếng đào loop (không đụng tới sfxSource của AudioManager)
    AudioSource miningLoopSource;

    void Awake()
    {
        typeLookup = new Dictionary<TileBase, BlockType>();
        foreach (var t in blockTypes)
            if (t && t.tile && !typeLookup.ContainsKey(t.tile))
                typeLookup.Add(t.tile, t);

        cellWorldStep = Mathf.Min(
            Mathf.Abs(groundTilemap.cellSize.x),
            Mathf.Abs(groundTilemap.cellSize.y));

        // Tạo nguồn phát loop riêng để không ảnh hưởng SFX khác
        miningLoopSource = gameObject.AddComponent<AudioSource>();
        miningLoopSource.loop = true;
        miningLoopSource.playOnAwake = false;
        miningLoopSource.spatialBlend = 0f; // 2D; nếu muốn 3D đặt 1f và cập nhật vị trí = player.position
        miningLoopSource.volume = miningLoopVolume;
    }

    void Update()
    {
        MineTick(Time.deltaTime);
        inputDir = Vector2.zero; // reset: SetInput phải được gọi mỗi frame (từ joystick)
    }

    public void SetInput(Vector2 dir01)
    {
        inputDir = Vector2.ClampMagnitude(dir01, 1f);
    }

    void MineTick(float dt)
    {
        if (!player || !groundTilemap) { StopMiningLoop(); return; }

        if (inputDir.sqrMagnitude <= 0f) { ClearAll(); return; }

        Vector2 dir = inputDir.normalized;
        if (dir.magnitude < deadzone) { ClearAll(); return; }

        if (!FindTargetCell(dir, out var foundCell, out var foundType))
        {
            ClearAll();
            return;
        }

        bool changed = foundCell != currentCell;

        if (changed)
        {
            // clear overlay của ô cũ
            if (IsValidCell(currentCell))
            {
                crackTilemap.SetTile(currentCell, null);
                targetTilemap.SetTile(currentCell, null);
            }

            currentCell = foundCell;
            currentType = foundType;
            progress = 0f;
            lastCrackStage = -1;

            if (targetHighlightTile)
                targetTilemap.SetTile(currentCell, targetHighlightTile);

            // Bắt đầu/dừng tiếng đào tùy theo block có phá được hay không
            if (currentType && currentType.breakable) StartMiningLoopIfNeeded();
            else StopMiningLoop();
        }

        if (!currentType || !currentType.breakable)
        {
            StopMiningLoop();
            return;
        }

        float power = PickaxeService.Instance ? PickaxeService.Instance.GetPower() : toolPower;
        float timeToBreak = Mathf.Max(0.01f, currentType.hardness / Mathf.Max(0.01f, power));

        progress = Mathf.Clamp01(progress + dt / timeToBreak);

        // Cập nhật crack theo stage
        if (crackStages != null && crackStages.Length > 0)
        {
            int stage = Mathf.Clamp(Mathf.FloorToInt(progress * (crackStages.Length - 1)), 0, crackStages.Length - 1);
            if (stage != lastCrackStage)
            {
                crackTilemap.SetTile(currentCell, crackStages[stage]);
                lastCrackStage = stage;
            }
        }

        // Đảm bảo tiếng đào loop đang phát trong quá trình đào
        if (progress < 1f) { StartMiningLoopIfNeeded(); }
        else // progress >= 1
        {
            // Phá block tại ground
            TileBase brokenTile = groundTilemap.GetTile(currentCell);
            groundTilemap.SetTile(currentCell, null);
            crackTilemap.SetTile(currentCell, null);
            targetTilemap.SetTile(currentCell, null);
            if (WorldChangeLogger.I != null) WorldChangeLogger.I.MarkGroundAir(currentCell);

            // Spawn loot theo tile vừa bị phá
            if (brokenTile && LootSystem.I)
            {
                Vector3 pos = groundTilemap.GetCellCenterWorld(currentCell);
                LootSystem.I.SpawnLoot(brokenTile, pos);
            }

            // ---------- RAINBOW CHECK ----------
            bool isRainbow = false;
            if (brokenTile != null && rainbowTile != null)
            {
                isRainbow = (brokenTile == rainbowTile);
            }
            // Nếu muốn kiểm tra qua BlockType flag, bạn có thể mở rộng ở đây (nếu BlockType có field isRainbow).
            if (isRainbow)
            {
                var ec = FindObjectOfType<EndController>();
                if (ec != null) ec.TriggerWin_ShowHomeContinue();
                // Tùy bạn: nếu muốn dừng luôn logic tiếp theo (không hao mòn cuốc...) thì return; ở đây.
                // return;
            }
            // ---------- END RAINBOW CHECK ----------

            // Hao mòn cuốc
            if (PickaxeService.Instance && PickaxeService.Instance.CurrentDef)
            {
                int loss = Mathf.Max(1, PickaxeService.Instance.CurrentDef.durabilityLossPerBlock);
                PickaxeService.Instance.ConsumeDurability(loss);
                if (PickaxeService.Instance.IsBroken)
                {
                    // Dừng âm đào nếu cuốc gãy
                    StopMiningLoop();
                    ClearAll();   // dừng highlight/crack
                    return;
                }
            }

            // Âm thanh khi block vỡ
            StopMiningLoop(); // dừng loop trước
            PlayBreakOneShot();

            // reset
            progress = 0f;
            lastCrackStage = -1;
            currentCell = new Vector3Int(int.MinValue, int.MinValue, 0);
            currentType = null;
        }
    }

    bool FindTargetCell(Vector2 dir, out Vector3Int cell, out BlockType type)
    {
        cell = default; type = null;

        Vector3 origin = player.position;
        float reach = Mathf.Max(1, maxReachTiles) * cellWorldStep;
        float step = cellWorldStep * 0.9f;

        for (float d = cellWorldStep * 0.5f; d <= reach + 0.0001f; d += step)
        {
            Vector3 p = origin + (Vector3)(dir * d);
            Vector3Int c = groundTilemap.WorldToCell(p);

            if (TryGetBreakable(c, out type))
            {
                cell = c;
                return true;
            }
        }
        return false;
    }

    bool TryGetBreakable(Vector3Int c, out BlockType type)
    {
        type = null;
        TileBase t = groundTilemap.GetTile(c);
        if (!t) return false;
        if (!typeLookup.TryGetValue(t, out type)) return false;
        return type.breakable;
    }

    void ClearAll()
    {
        StopMiningLoop();

        if (IsValidCell(currentCell))
        {
            crackTilemap.SetTile(currentCell, null);
            targetTilemap.SetTile(currentCell, null);
        }
        currentCell = new Vector3Int(int.MinValue, int.MinValue, 0);
        currentType = null;
        progress = 0f;
        lastCrackStage = -1;
    }

    static bool IsValidCell(Vector3Int c) => c.x != int.MinValue;

    // ====== AUDIO HELPERS ======

    void StartMiningLoopIfNeeded()
    {
        // Tôn trọng công tắc SFX của AudioManager
        if (AudioManager.Instance && !AudioManager.Instance.SfxOn)
        {
            StopMiningLoop();
            return;
        }

        if (!miningLoopClip) return;

        // Cập nhật volume (nếu có chỉnh trong Inspector) và phát
        if (miningLoopSource)
        {
            miningLoopSource.volume = miningLoopVolume;
            if (!miningLoopSource.isPlaying)
            {
                miningLoopSource.clip = miningLoopClip;
                miningLoopSource.Play();
            }
        }
    }

    public void StopMiningLoop()
    {
        if (miningLoopSource && miningLoopSource.isPlaying)
            miningLoopSource.Stop();
    }

    void PlayBreakOneShot()
    {
        if (!breakOneShotClip) return;

        // Nếu có AudioManager và SFX đang bật → phát qua sfxSource để đồng bộ âm lượng/mixer
        if (AudioManager.Instance && AudioManager.Instance.SfxOn && AudioManager.Instance.sfxSource)
        {
            AudioManager.Instance.sfxSource.PlayOneShot(breakOneShotClip, breakVolume);
        }
        else if (miningLoopSource) // fallback
        {
            miningLoopSource.PlayOneShot(breakOneShotClip, breakVolume);
        }
    }
}
