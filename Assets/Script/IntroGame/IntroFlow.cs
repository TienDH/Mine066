using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// IntroFlow - dialog bubble / NPC intro flow
/// - Define entries in inspector (text + optional sprite + optional per-line typingSpeed)
/// - BeginIntro() will WAIT showDelayAfterBegin seconds BEFORE showing bubble & NPC and starting typing
/// - After showing, will WAIT introDelayBeforeInteract seconds before accepting taps to skip/advance
/// - Tapping anywhere (screen/UI) will skip typing or advance (no IsPointerOverGameObject check)
/// - On finish: triggers animator transitionTriggerName and waits for AnimationEvent or fallback timeout
/// </summary>
[DisallowMultipleComponent]
public class IntroFlow : MonoBehaviour
{
    [System.Serializable]
    public class DialogueEntry
    {
        [TextArea(2, 5)] public string text;
        public Sprite image;
        [Tooltip("0 => use global typingSpeed")]
        public float typingSpeed = 0f;
    }

    [Header("Dialogue (define here)")]
    public List<DialogueEntry> entries = new List<DialogueEntry>();

    [Header("NPC & Animator")]
    public GameObject npcRoot;
    public Animator npcAnimator;
    [Tooltip("Trigger name in Animator to start vanish/teleport")]
    public string transitionTriggerName = "transition";
    [Tooltip("If true: expect AnimationEvent to call OnNpcDisappearComplete(); otherwise fallback to disappearAnimDuration")]
    public bool useAnimationEventForDisappear = true;
    public float disappearAnimDuration = 1.0f;

    [Header("Timing")]
    [Tooltip("Delay after BeginIntro() before showing the bubble & NPC (seconds, unscaled).")]
    public float showDelayAfterBegin = 1.0f;
    [Tooltip("Delay after bubble shown before accepting player input (seconds, unscaled).")]
    public float introDelayBeforeInteract = 0.0f;

    [Header("Bubble UI")]
    public CanvasGroup bubbleCanvas;
    public Image bubbleImage;
    [Tooltip("Prefer TMP if assigned.")]
    public TMP_Text bubbleTextTMP;
    public Text bubbleTextUI;
    public Transform bubbleAnchor; // optional follow target (world -> canvas)

    [Header("Typing / UX")]
    [Tooltip("Default characters-per-second")]
    public float typingSpeed = 35f;
    public bool allowSkipOnTap = true;
    public GameObject continueIndicator;
    [Tooltip("If true, blinking indicator is shown when a line finishes")]
    public bool showContinueIndicator = true;
    [Tooltip("Fade duration for bubble show/hide (unscaled)")]
    public float fadeDuration = 0.2f;

    [Header("Control")]
    public MoveControler playerMove;
    public TerrariaMiningController mining;
    public WorldSaveSystem worldSave;

    // runtime
    int _index = -1;
    bool _running = false;
    bool _isTyping = false;
    bool _canAdvance = false;
    bool _acceptInput = false;
    bool _waitingForAnimEvent = false;
    float _lastTapTime = -10f;
    Coroutine _typingCoroutine = null;
    Coroutine _showCoroutine = null;

    const float PUNCT_PAUSE_MAX = 0.25f;

    void Awake()
    {
        // ensure bubble hidden
        if (bubbleCanvas)
        {
            bubbleCanvas.alpha = 0f;
            bubbleCanvas.interactable = false;
            bubbleCanvas.blocksRaycasts = false;
            if (!bubbleCanvas.gameObject.activeSelf) bubbleCanvas.gameObject.SetActive(true);
        }

        if (continueIndicator && showContinueIndicator) continueIndicator.SetActive(false);

        if (entries == null) entries = new List<DialogueEntry>();

        if (npcAnimator != null)
            npcAnimator.updateMode = AnimatorUpdateMode.UnscaledTime; // keep playing if Time.timeScale == 0
    }

    void Update()
    {
        if (!_running) return;

        // follow anchor if provided
        if (bubbleCanvas && bubbleAnchor)
            UpdateBubblePosition();

        // detect tap/click anywhere
        bool tapped = false;
        if (Input.GetMouseButtonDown(0)) tapped = true;
        else if (Input.touchCount > 0 && Input.touches[0].phase == TouchPhase.Began) tapped = true;

        if (!tapped) return;

        // only accept input after gating and debounce
        if (!_acceptInput) return;
        if (Time.unscaledTime - _lastTapTime < 0.12f) return;
        _lastTapTime = Time.unscaledTime;

        // Behavior: if typing -> skip immediate (if allowed). Otherwise advance if allowed.
        if (_isTyping)
        {
            if (allowSkipOnTap) FinishTypingImmediate();
        }
        else
        {
            if (_canAdvance) AdvanceIntro();
        }
    }

    /// <summary>
    /// Public: start the intro flow. It will WAIT showDelayAfterBegin seconds BEFORE showing NPC/bubble.
    /// </summary>
    public void BeginIntro()
    {
        if (_running) return;
        if (worldSave != null && worldSave.hasSeenIntroThisWorld) return;
        if (entries == null || entries.Count == 0)
        {
            // mark seen and bail
            if (worldSave != null)
            {
                worldSave.hasSeenIntroThisWorld = true;
                worldSave.SaveNow();
            }
            return;
        }

        _running = true;
        _index = 0;
        _isTyping = false;
        _canAdvance = false;
        _acceptInput = false;
        _waitingForAnimEvent = false;
        _lastTapTime = -10f;

        LockInputs(true);

        // start coroutine that waits then shows bubble & begins typing
        if (_showCoroutine != null) StopCoroutine(_showCoroutine);
        _showCoroutine = StartCoroutine(CoShowAfterDelayAndStart(showDelayAfterBegin));
    }

    IEnumerator CoShowAfterDelayAndStart(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        // ensure npc visible (activate before animation)
        if (npcRoot) npcRoot.SetActive(true);

        // show bubble
        if (bubbleCanvas)
        {
            bubbleCanvas.interactable = true;
            bubbleCanvas.blocksRaycasts = true;
            yield return StartCoroutine(CoFadeCanvas(bubbleCanvas, bubbleCanvas.alpha, 1f, fadeDuration));
        }

        // show first entry (starts typing)
        ShowEntry(_index);

        // gating input after optional delay
        if (introDelayBeforeInteract > 0f)
            yield return new WaitForSecondsRealtime(introDelayBeforeInteract);

        _acceptInput = true;
        yield break;
    }

    void ShowEntry(int idx)
    {
        if (idx < 0 || idx >= entries.Count) return;
        var e = entries[idx];

        // set image
        if (bubbleImage != null)
        {
            if (e.image != null)
            {
                bubbleImage.sprite = e.image;
                bubbleImage.gameObject.SetActive(true);
            }
            else bubbleImage.gameObject.SetActive(false);
        }

        // start typing with per-line override
        float speed = (e.typingSpeed > 0f) ? e.typingSpeed : typingSpeed;
        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _typingCoroutine = StartCoroutine(CoType(e.text ?? "", speed));
    }

    IEnumerator CoType(string full, float speed)
    {
        _isTyping = true;
        _canAdvance = false;
        if (continueIndicator && showContinueIndicator) continueIndicator.SetActive(false);

        // clear
        if (bubbleTextTMP != null) bubbleTextTMP.text = "";
        if (bubbleTextUI != null) bubbleTextUI.text = "";

        // Start typing sound only if we're actually animating characters
        bool startedTypingSound = false;
        if (speed > 0f)
        {
            AudioManager.Instance?.StartTypingSound();
            startedTypingSound = true;
        }

        if (speed <= 0f)
        {
            if (bubbleTextTMP != null) bubbleTextTMP.text = full;
            if (bubbleTextUI != null) bubbleTextUI.text = full;
            yield return null;
        }
        else
        {
            float delay = 1f / Mathf.Max(0.0001f, speed);
            for (int i = 0; i < full.Length; i++)
            {
                char c = full[i];
                if (bubbleTextTMP != null) bubbleTextTMP.text += c;
                if (bubbleTextUI != null) bubbleTextUI.text += c;

                // punctuation pause
                if (c == '.' || c == '!' || c == '?' || c == ',')
                {
                    float punct = Mathf.Min(PUNCT_PAUSE_MAX, delay * 4f);
                    float t = 0f;
                    while (t < punct)
                    {
                        t += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }

                float tt = 0f;
                while (tt < delay)
                {
                    tt += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        // typing finished -> stop typing sound
        if (startedTypingSound)
            AudioManager.Instance?.StopTypingSound();

        _isTyping = false;
        _canAdvance = true;
        if (continueIndicator && showContinueIndicator) continueIndicator.SetActive(true);
        _typingCoroutine = null;
    }

    void FinishTypingImmediate()
    {
        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _typingCoroutine = null;

        if (_index >= 0 && _index < entries.Count)
        {
            string full = entries[_index].text ?? "";
            if (bubbleTextTMP != null) bubbleTextTMP.text = full;
            if (bubbleTextUI != null) bubbleTextUI.text = full;
        }

        // ensure typing sound stops when we skip
        AudioManager.Instance?.StopTypingSound();

        _isTyping = false;
        _canAdvance = true;
        if (continueIndicator && showContinueIndicator) continueIndicator.SetActive(true);
    }

    void AdvanceIntro()
    {
        if (!_running) return;
        if (_isTyping) return;

        if (_index < entries.Count - 1)
        {
            _index++;
            ShowEntry(_index);
        }
        else
        {
            FinishIntro();
        }
    }

    void FinishIntro()
    {
        // prevent further input
        _acceptInput = false;

        // trigger animator
        if (npcAnimator != null && !string.IsNullOrEmpty(transitionTriggerName))
        {
            try { npcAnimator.SetTrigger(transitionTriggerName); }
            catch { }
        }

        // hide bubble immediately (fade)
        if (bubbleCanvas)
        {
            StartCoroutine(CoFadeAndThenHideBubble());
        }
        else
        {
            // no bubble: proceed to wait for animation or finalize
            if (useAnimationEventForDisappear)
            {
                _waitingForAnimEvent = true;
                StartCoroutine(DisappearFallback(disappearAnimDuration + 0.25f));
            }
            else
            {
                StartCoroutine(CoWaitThenFinalize(disappearAnimDuration));
            }
        }
    }

    IEnumerator CoFadeAndThenHideBubble()
    {
        yield return StartCoroutine(CoFadeCanvas(bubbleCanvas, bubbleCanvas.alpha, 0f, fadeDuration));
        bubbleCanvas.interactable = false;
        bubbleCanvas.blocksRaycasts = false;
        if (continueIndicator && showContinueIndicator) continueIndicator.SetActive(false);

        if (useAnimationEventForDisappear)
        {
            _waitingForAnimEvent = true;
            StartCoroutine(DisappearFallback(disappearAnimDuration + 0.25f));
        }
        else
        {
            StartCoroutine(CoWaitThenFinalize(disappearAnimDuration));
        }
    }

    IEnumerator CoFadeCanvas(CanvasGroup cg, float from, float to, float dur)
    {
        if (cg == null) yield break;
        float t = 0f;
        cg.alpha = from;
        cg.interactable = to > 0f;
        cg.blocksRaycasts = to > 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, t / Mathf.Max(0.0001f, dur));
            yield return null;
        }
        cg.alpha = to;
    }

    IEnumerator DisappearFallback(float wait)
    {
        yield return new WaitForSecondsRealtime(wait);
        if (_waitingForAnimEvent)
        {
            _waitingForAnimEvent = false;
            if (npcRoot) npcRoot.SetActive(false);
            StartCoroutine(CoFinalize());
        }
    }

    IEnumerator CoWaitThenFinalize(float wait)
    {
        if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
        if (npcRoot) npcRoot.SetActive(false);
        yield return StartCoroutine(CoFinalize());
    }

    /// <summary>
    /// Called from AnimationEvent at the end of teleport/vanish animation.
    /// </summary>
    public void OnNpcDisappearComplete()
    {
        if (!_waitingForAnimEvent) return;
        _waitingForAnimEvent = false;
        if (npcRoot) npcRoot.SetActive(false);
        StartCoroutine(CoFinalize());
    }

    IEnumerator CoFinalize()
    {
        // save seen flag
        if (worldSave != null)
        {
            worldSave.hasSeenIntroThisWorld = true;
            worldSave.SaveNow();
        }

        // unlock inputs
        LockInputs(false);

        _running = false;
        _isTyping = false;
        _canAdvance = false;
        _acceptInput = false;
        yield return null;
    }

    void LockInputs(bool lockOn)
    {
        if (playerMove) playerMove.enabled = !lockOn;
        if (mining) mining.enabled = !lockOn;
    }

    void UpdateBubblePosition()
    {
        if (bubbleCanvas == null || bubbleAnchor == null) return;
        RectTransform rt = bubbleCanvas.transform as RectTransform;
        if (rt == null) return;

        Vector3 screenPos = Camera.main != null ? Camera.main.WorldToScreenPoint(bubbleAnchor.position) : bubbleAnchor.position;
        Vector2 anchored;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out anchored))
        {
            rt.anchoredPosition = anchored;
        }
    }

    // Public wrappers
    public void PublicSkipTyping() { if (_isTyping) FinishTypingImmediate(); }
    public void PublicNextLine() { if (!_isTyping && _canAdvance) AdvanceIntro(); }
    public void PublicForceFinish()
    {
        // abort and finalize quickly
        StopAllCoroutines();

        // stop typing sound if any
        AudioManager.Instance?.StopTypingSound();

        if (npcRoot) npcRoot.SetActive(false);
        StartCoroutine(CoFinalize());
    }

#if UNITY_EDITOR
    [ContextMenu("FillSampleEntries")]
    void Editor_FillSample()
    {
        entries = new List<DialogueEntry> {
            new DialogueEntry { text = "Xin chào! Đây là intro.", typingSpeed = 40f },
            new DialogueEntry { text = "Nhấn màn hình để tiếp tục.", typingSpeed = 35f }
        };
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
