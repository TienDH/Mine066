using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndController : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup winBanner;    // Panel chiến thắng (title + nút Home + nút Tiếp tục)
    public CanvasGroup losePanel;    // Panel thua (nếu cần)

    [Header("Sounds")]
    public AudioClip victoryClip;    // Optional override clip to play on win
    public AudioClip loseClip;       // Optional override clip to play on lose

    [Header("Refs")]
    public MoveControler playerMove;
    public TerrariaMiningController miningController;
    public WorldSaveSystem worldSave;

    [Header("Timings")]
    public float bannerFadeTime = 0.25f;

    bool endTriggered = false;
    bool panelOpen = false; // panel win đang mở

    void Start()
    {
        // Subscribe to pickaxe events to lock/unlock mining when broken/repaired
        if (PickaxeService.Instance != null)
        {
            PickaxeService.Instance.OnBroken += HandlePickaxeBroken;
            PickaxeService.Instance.OnDurabilityChanged += HandlePickaxeDurabilityChanged;
            PickaxeService.Instance.OnPickaxeChanged += HandlePickaxeChanged;
        }

        // If pickaxe is already broken at start, ensure mining is locked
        if (PickaxeService.Instance != null && PickaxeService.Instance.IsBroken)
        {
            if (miningController)
            {
                miningController.StopMiningLoop();
                miningController.enabled = false;
            }
        }

        if (winBanner) SetCanvasGroupInstant(winBanner, 0f, false, false);
        if (losePanel) SetCanvasGroupInstant(losePanel, 0f, false, false);
    }

    void OnDestroy()
    {
        if (PickaxeService.Instance != null)
        {
            PickaxeService.Instance.OnBroken -= HandlePickaxeBroken;
            PickaxeService.Instance.OnDurabilityChanged -= HandlePickaxeDurabilityChanged;
            PickaxeService.Instance.OnPickaxeChanged -= HandlePickaxeChanged;
        }
    }

    void HandlePickaxeBroken()
    {
        // Lock mining when pickaxe breaks
        if (miningController)
        {
            miningController.StopMiningLoop();
            miningController.enabled = false;
        }
    }

    void HandlePickaxeDurabilityChanged(int cur, int max)
    {
        if (cur > 0)
        {
            UnlockMiningIfNeeded();
        }
    }

    void HandlePickaxeChanged(PickaxeDefinition def)
    {
        // When pickaxe is changed/equipped, if it has durability > 0, re-enable mining
        if (PickaxeService.Instance != null && PickaxeService.Instance.CurDurability > 0)
        {
            UnlockMiningIfNeeded();
        }
    }

    void UnlockMiningIfNeeded()
    {
        if (miningController && !miningController.enabled)
        {
            miningController.enabled = true;
        }
    }

    // Called by mining controller when rainbow is mined
    public void TriggerWin_ShowHomeContinue()
    {
        if (endTriggered) return;
        endTriggered = true;
        StartCoroutine(DoWinShowHomeContinue());
    }

    public void TriggerLose_ShowHomeOnly()
    {
        if (endTriggered) return;
        endTriggered = true;
        StartCoroutine(DoLoseShowHomeOnly());
    }

    IEnumerator DoWinShowHomeContinue()
    {
        // Disable input & mining while panel is up
        if (playerMove) playerMove.enabled = false;
        if (miningController)
        {
            miningController.StopMiningLoop();
            miningController.enabled = false;
        }

        // Save worldCompleted flag

        // Fade in win panel
        if (winBanner)
        {
            panelOpen = true;
            yield return StartCoroutine(FadeCanvasGroup(winBanner, winBanner.alpha, 1f, bannerFadeTime));
            winBanner.interactable = true;
            winBanner.blocksRaycasts = true;
            // Play victory sound
            if (AudioManager.Instance != null)
            {
                if (victoryClip != null) AudioManager.Instance.PlayClip(victoryClip);
                else AudioManager.Instance.PlayVictory();
            }
            else
            {
                if (victoryClip != null)
                {
                    var camPos = Camera.main ? Camera.main.transform.position : Vector3.zero;
                    AudioSource.PlayClipAtPoint(victoryClip, camPos);
                }
            }
        }
    }

    IEnumerator DoLoseShowHomeOnly()
    {
        if (playerMove) playerMove.enabled = false;
        if (miningController)
        {
            miningController.StopMiningLoop();
            miningController.enabled = false;
        }

        if (losePanel)
        {
            yield return StartCoroutine(FadeCanvasGroup(losePanel, losePanel.alpha, 1f, bannerFadeTime));
            losePanel.interactable = true;
            losePanel.blocksRaycasts = true;
            // Play lose sound
            if (AudioManager.Instance != null)
            {
                if (loseClip != null) AudioManager.Instance.PlayClip(loseClip);
                else AudioManager.Instance.PlayLose();
            }
            else
            {
                if (loseClip != null)
                {
                    var camPos = Camera.main ? Camera.main.transform.position : Vector3.zero;
                    AudioSource.PlayClipAtPoint(loseClip, camPos);
                }
            }
        }
    }

    // UI button handlers (gán vào OnClick của Button)
    public void OnHomeButtonPressed()
    {
        // Load main menu — đổi tên nếu cần
        SceneManager.LoadScene("Home");
    }

    public void OnContinueButtonPressed()
    {
        // Nếu panel chưa mở thì không làm gì
        if (!panelOpen) return;

        // Ẩn panel
        if (winBanner)
        {
            StartCoroutine(FadeOutAndDisable(winBanner, bannerFadeTime));
            panelOpen = false;
        }

        // Bật lại input & mining để tiếp tục chơi
        if (playerMove) playerMove.enabled = true;
        if (miningController) miningController.enabled = true;

        // Important: giữ endTriggered = true để tránh re-trigger không mong muốn.
        // Nếu bạn muốn cho phép trigger lại sau Continue, set endTriggered = false ở đây.
    }

    // ===== Helpers =====
    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        float t = 0f;
        if (cg == null) yield break;
        cg.alpha = from;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, t / Mathf.Max(0.0001f, dur));
            yield return null;
        }

        cg.alpha = to;
    }

    IEnumerator FadeOutAndDisable(CanvasGroup cg, float dur)
    {
        yield return StartCoroutine(FadeCanvasGroup(cg, cg.alpha, 0f, dur));
        cg.interactable = false;
        cg.blocksRaycasts = false;
    }

    void SetCanvasGroupInstant(CanvasGroup cg, float a, bool interact, bool blocks)
    {
        if (cg == null) return;
        cg.alpha = a;
        cg.interactable = interact;
        cg.blocksRaycasts = blocks;
    }
}
