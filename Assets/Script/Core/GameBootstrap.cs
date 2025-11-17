using System.Collections;
using UnityEngine;

/// Khởi động Game scene: quyết định Generate map mới hay Load từ slot đang active,
/// kèm màn hình Loading hiển thị ngay từ frame đầu và chỉ tắt sau khi load xong + giữ thêm 1s.
[DefaultExecutionOrder(-10000)]
public class GameBootstrap : MonoBehaviour
{
    [Header("Refs")]
    public WorldSaveSystem worldSave;   // kéo WorldSaveSystem trong scene
    public CanvasGroup loadingCanvas;   // CanvasGroup của panel Loading (full screen)

    [Header("New Game Defaults")]
    public int newGameStartGold = 0;
    public int newGameStartTorch = 5;
    public bool randomizeSeedOnNewGame = true;

    [Header("Loading Panel Options")]
    public float holdAfterLoadSeconds = 1.0f;
    public bool fadeOut = true;
    public float fadeDuration = 0.3f;

    // cache player
    GameObject _playerGO;
    Rigidbody2D _rb;
    MoveControler _move;

    void Awake()
    {
        // Bật loading ngay frame đầu
        if (loadingCanvas)
        {
            loadingCanvas.gameObject.SetActive(true);
            loadingCanvas.alpha = 1f;
            loadingCanvas.interactable = true;
            loadingCanvas.blocksRaycasts = true;

            var anim = loadingCanvas.GetComponent<Animator>();
            if (anim) anim.enabled = false;
        }

        // Tạm tắt player cho an toàn trong lúc gen/apply
        if (worldSave && worldSave.playerTransform)
        {
            _playerGO = worldSave.playerTransform.gameObject;
            _rb = _playerGO.GetComponent<Rigidbody2D>();
            _move = _playerGO.GetComponent<MoveControler>();

            if (_move) _move.enabled = false;
            if (_rb) { _rb.simulated = false; _rb.linearVelocity = Vector2.zero; _rb.angularVelocity = 0f; }
            _playerGO.SetActive(false);
        }
    }

    IEnumerator Start()
    {
        yield return null;

        var sm = SaveManager.Instance;
        Debug.Log($"[Bootstrap] sm? {sm != null}, PendingLoad={sm?.PendingLoad}, ActiveSlot={sm?.ActiveSlot}");

        if (sm == null || worldSave == null)
        {
            Debug.LogError("[Bootstrap] Missing SaveManager or WorldSaveSystem");
            yield break;
        }

        // Bắt buộc bỏ qua PlayerPrefs cũ cho Pickaxe trong phiên này
        bool isLoad = sm.PendingLoad;
        if (isLoad)
        {
            PickaxeService.ForceNoPlayerPrefsThisSession = true;
        }

        if (isLoad)
        {
            // ===== LOAD TỪ FILE =====
            worldSave.LoadNow(); // WorldSaveSystem đã ApplyMetaToRuntime + Generate + Apply diffs
        }
        else
        {
            // ===== NEW GAME =====
            var gen = worldSave.mapGenerator;
            if (!gen)
            {
                Debug.LogError("[Bootstrap] MapGenerator missing");
                yield break;
            }

            // 1) Reset runtime từ asset để đảm bảo runtime sạch
            gen.ResetRuntimeFromAsset();

            // 2) Random seed (nếu cần) → đặt VÀO RUNTIME (không đụng asset)
            int seed = gen.Current ? gen.Current.seed : 12345;
            int w    = gen.Current ? gen.Current.width : 256;
            int h    = gen.Current ? gen.Current.height : 192;

            if (randomizeSeedOnNewGame)
                seed = Random.Range(1, int.MaxValue);

            gen.ApplyMetaToRuntime(seed, w, h);

            // 3) Generate map mới từ runtime
            gen.GenerateExplicit("NewGame");

            // 4) Reset wallet/torch
            if (worldSave.playerWallet)
                worldSave.playerWallet.AddGold(-worldSave.playerWallet.Gold + newGameStartGold);

            if (worldSave.torchInventory)
            {
                worldSave.torchInventory.count = newGameStartTorch;
                worldSave.torchInventory.SetPlacingMode(false);
            }

            // 5) Reset Inventory rỗng (nếu muốn)
            if (worldSave.playerInventory)
                worldSave.playerInventory.CreateInventory(worldSave.playerInventory.capacity);

            // 6) Reset Pickaxe về khởi đầu + full bền
            var axe = PickaxeService.Instance;
            if (axe && axe.startingPickaxe)
            {
                PickaxeService.ForceNoPlayerPrefsThisSession = true;
                PickaxeService.ClearPickaxePrefs();
                axe.Equip(axe.startingPickaxe);
                axe.SetDurability(axe.MaxDurability);
            }

            // 7) Xoá diff world nếu có logger
            if (WorldChangeLogger.I) WorldChangeLogger.I.ResetAll();

            // 8) Lưu snapshot nền để lần sau Load ra đúng “mới”
            worldSave.SaveNow();

            Debug.Log("[Bootstrap] New game generated & saved base snapshot.");
            var intro = FindObjectOfType<IntroFlow>(true);
            if (intro && !worldSave.hasSeenIntroThisWorld)
            {
                if (!intro.gameObject.activeSelf) intro.gameObject.SetActive(true);
                intro.BeginIntro();
            }
        }

        // Bật player lại
        if (_playerGO)
        {
            Physics2D.SyncTransforms();
            _playerGO.SetActive(true);
            if (_rb) _rb.simulated = true;
            if (_move) _move.enabled = true;
        }

        // Giữ thêm một chút rồi ẩn loading
        if (holdAfterLoadSeconds > 0f)
            yield return new WaitForSecondsRealtime(holdAfterLoadSeconds);

        if (loadingCanvas)
        {
            if (fadeOut && fadeDuration > 0f)
            {
                float t = 0f;
                float a0 = loadingCanvas.alpha;
                while (t < fadeDuration)
                {
                    t += Time.unscaledDeltaTime;
                    loadingCanvas.alpha = Mathf.Lerp(a0, 0f, t / fadeDuration);
                    yield return null;
                }
            }
            loadingCanvas.alpha = 0f;
            loadingCanvas.interactable = false;
            loadingCanvas.blocksRaycasts = false;
            loadingCanvas.gameObject.SetActive(false);
        }
    }
}
