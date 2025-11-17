//using UnityEngine;
//using UnityEngine.Tilemaps;
//using System.Collections.Generic;

//public class TileBreakerWithOverlay : MonoBehaviour
//{
//    [Header("Refs")]
//    public Tilemap groundTilemap;
//    public Tilemap crackTilemap;
//    public Camera cam;

//    [Header("Blocks")]
//    public BlockType[] blockTypes;
//    public TileBase[] crackStages; // crack tile (0 = ít, cuối = nứt nhiều)

//    [Header("Settings")]
//    public float holdTimePerHit = 0.4f;

//    Dictionary<TileBase, BlockType> typeLookup;
//    Dictionary<Vector3Int, int> hpDict = new();

//    Vector3Int currentCell;
//    Vector3Int lastCell;
//    float holdTimer;
//    bool holding;

//    void Awake()
//    {
//        typeLookup = new Dictionary<TileBase, BlockType>();
//        foreach (var b in blockTypes)
//        {
//            if (b && b.tile) typeLookup[b.tile] = b;
//        }
//    }

//    void Update()
//    {
//        if (!groundTilemap) return;
//        if (!cam) cam = Camera.main;

//        bool isDown = GetInputDown();
//        bool isHeld = GetInputHeld();
//        bool isUp = GetInputUp();

//        if (isDown && TryGetCell(out currentCell))
//        {
//            lastCell = currentCell;
//            holdTimer = 0f;
//            holding = true;
//        }

//        if (isHeld && holding)
//        {
//            if (TryGetCell(out currentCell) && currentCell != lastCell)
//            {
//                lastCell = currentCell;
//                holdTimer = 0f;
//            }

//            holdTimer += Time.deltaTime;
//            if (holdTimer >= holdTimePerHit)
//            {
//                DamageBlock(lastCell);
//                holdTimer = 0f;
//            }
//        }

//        if (isUp)
//        {
//            holding = false;
//            holdTimer = 0f;
//            // clear crack overlay nếu không giữ nữa
//            crackTilemap.SetTile(lastCell, null);
//        }
//    }

//    void DamageBlock(Vector3Int cell)
//    {
//        TileBase tile = groundTilemap.GetTile(cell);
//        if (tile == null) return;

//        if (!typeLookup.TryGetValue(tile, out BlockType type)) return;

//        // lấy hp hiện tại
//        if (!hpDict.TryGetValue(cell, out int hp))
//            hp = type.maxHP;

//        hp--;
//        hpDict[cell] = hp;

//        if (hp <= 0)
//        {
//            groundTilemap.SetTile(cell, null);
//            crackTilemap.SetTile(cell, null); // xoá crack overlay
//            hpDict.Remove(cell);
//        }
//        else
//        {
//            // tính stage crack
//            int stage = Mathf.Clamp(
//                (type.maxHP - hp) * crackStages.Length / type.maxHP,
//                0, crackStages.Length - 1);

//            crackTilemap.SetTile(cell, crackStages[stage]);
//        }
//    }

//    // --- Helper: lấy cell từ chuột/touch ---
//    bool TryGetCell(out Vector3Int cell)
//    {
//        Vector3 screenPos;
//#if UNITY_EDITOR || UNITY_STANDALONE
//        screenPos = Input.mousePosition;
//#else
//        if (Input.touchCount == 0) { cell = default; return false; }
//        screenPos = Input.GetTouch(0).position;
//#endif
//        Vector3 world = cam.ScreenToWorldPoint(screenPos);
//        world.z = 0f;
//        cell = groundTilemap.WorldToCell(world);
//        return true;
//    }

//    bool GetInputDown() =>
//#if UNITY_EDITOR || UNITY_STANDALONE
//        Input.GetMouseButtonDown(0);
//#else
//        Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
//#endif

//    bool GetInputHeld() =>
//#if UNITY_EDITOR || UNITY_STANDALONE
//        Input.GetMouseButton(0);
//#else
//        Input.touchCount > 0 &&
//        (Input.GetTouch(0).phase == TouchPhase.Stationary || Input.GetTouch(0).phase == TouchPhase.Moved);
//#endif

//    bool GetInputUp() =>
//#if UNITY_EDITOR || UNITY_STANDALONE
//        Input.GetMouseButtonUp(0);
//#else
//        Input.touchCount > 0 &&
//        (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(0).phase == TouchPhase.Canceled);
//#endif
//}
