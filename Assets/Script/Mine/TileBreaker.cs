using UnityEngine;
using UnityEngine.Tilemaps;

public class TileBreaker : MonoBehaviour
{
    [Header("Refs")]
    public Tilemap tilemap;                 // Gắn Tilemap bạn muốn phá
    public Camera cam;
    public Tilemap groundTilemap;// Nếu null -> dùng Camera.main

    [Header("Settings")]
    [Tooltip("Thời gian phải giữ liên tục để phá 1 ô")]
    public float holdTime = 0.5f;
    [Tooltip("Nếu con trỏ nhảy sang ô khác, timer sẽ reset")]
    public float cellChangeResetGrace = 0.02f; // nhỏ để tránh jitter cực nhỏ

    [Header("Debug (optional)")]
    public bool drawGizmo = true;

    // state
    Vector3Int currentCell;
    Vector3Int lastCell;
    float holdTimer;
    bool hasCell;
    public LootSystem lootSystem; // Kéo vào trong Inspector

    void Reset()
    {
        tilemap = GetComponent<Tilemap>();
    }

    void Update()
    {
        if (!tilemap) return;
        if (!cam) cam = Camera.main;

        // Lấy trạng thái input (chuột hoặc chạm)
        bool isDown = GetInputDown();
        bool isHeld = GetInputHeld();
        bool isUp = GetInputUp();

        if (isDown)
        {
            if (TryGetCellUnderPointer(out currentCell))
            {
                lastCell = currentCell;
                holdTimer = 0f;
                hasCell = tilemap.HasTile(currentCell);
            }
            else
            {
                hasCell = false;
            }
        }

        if (isHeld && hasCell)
        {
            // Theo dõi con trỏ: nếu đổi ô -> reset timer
            if (TryGetCellUnderPointer(out currentCell))
            {
                if (currentCell != lastCell)
                {
                    lastCell = currentCell;
                    holdTimer = 0f;
                    hasCell = tilemap.HasTile(currentCell);
                }
            }

            // Tích luỹ thời gian giữ
            holdTimer += Time.deltaTime;

            // Phá tile nếu đủ thời gian
            if (holdTimer >= holdTime)
            {
                if (tilemap.HasTile(lastCell))
                {
                    // Lấy tile trước khi xoá
                    TileBase brokenTile = tilemap.GetTile(lastCell);

                    // XÓA TILE
                    tilemap.SetTile(lastCell, null);

                    // Gọi loot system spawn item tại vị trí block
                    if (lootSystem && brokenTile)
                    {
                        Vector3 pos = tilemap.GetCellCenterWorld(lastCell);
                        lootSystem.SpawnLoot(brokenTile, pos);
                    }
                }

                holdTimer = 0f;
                hasCell = false;
            }
        }

        if (isUp)
        {
            holdTimer = 0f;
            hasCell = false;
        }
    }

    bool TryGetCellUnderPointer(out Vector3Int cell)
    {
        Vector3 screenPos;
#if UNITY_EDITOR || UNITY_STANDALONE
        screenPos = Input.mousePosition;
        if (!IsPointerOverGameWindow(screenPos)) { cell = default; return false; }
#else
        if (Input.touchCount == 0) { cell = default; return false; }
        screenPos = Input.GetTouch(0).position;
#endif
        Vector3 world = cam.ScreenToWorldPoint(screenPos);
        world.z = 0f;
        cell = tilemap.WorldToCell(world);
        return true;
    }

    // Chỉ để tránh nhận input khi trỏ chuột ra ngoài game view (trong Editor/PC)
    bool IsPointerOverGameWindow(Vector3 screenPos)
    {
        return screenPos.x >= 0 && screenPos.y >= 0 &&
               screenPos.x <= Screen.width && screenPos.y <= Screen.height;
    }

    // --- Input helpers ---
    bool GetInputDown()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetMouseButtonDown(0);
#else
        return Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
#endif
    }

    bool GetInputHeld()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetMouseButton(0);
#else
        if (Input.touchCount == 0) return false;
        var ph = Input.GetTouch(0).phase;
        return ph == TouchPhase.Moved || ph == TouchPhase.Stationary;
#endif
    }

    bool GetInputUp()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetMouseButtonUp(0);
#else
        if (Input.touchCount == 0) return false;
        return Input.GetTouch(0).phase == TouchPhase.Canceled || Input.GetTouch(0).phase == TouchPhase.Ended;
#endif
    }

    // Vẽ khung ô đang giữ (debug)
    void OnDrawGizmos()
    {
        if (!drawGizmo || !tilemap) return;
        Gizmos.color = Color.yellow;
        var center = tilemap.GetCellCenterWorld(lastCell);
        var size = tilemap.cellSize;
        Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0.01f));
    }
}
