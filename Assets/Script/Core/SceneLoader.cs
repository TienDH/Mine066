using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneLoader : MonoBehaviour
{
    [Header("Optional Loading UI")]
    [Tooltip("CanvasGroup của panel Loading (alpha 0..1). Để trống nếu không dùng.")]
    public CanvasGroup loadingCanvas;
    [Tooltip("Giữ panel thêm vài giây sau khi load xong (chỉ với Async).")]
    public float holdAfterLoad = 0.2f;
    [Tooltip("Thời gian fade in/out panel Loading (chỉ với Async).")]
    public float fadeDuration = 0.2f;

    // ====== CÁCH 1: Đơn giản, chuyển ngay (đồng bộ) ======
    public void LoadSceneInstant(string sceneName)
    {
        if (!IsInBuildSettings(sceneName))
        {
            Debug.LogError($"[SceneLoader] Scene '{sceneName}' chưa được add vào Build Settings.");
            return;
        }
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    public void LoadSceneInstantByIndex(int buildIndex)
    {
        if (!IsInBuildSettings(buildIndex))
        {
            Debug.LogError($"[SceneLoader] BuildIndex {buildIndex} không hợp lệ trong Build Settings.");
            return;
        }
        SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
    }

    public void ReloadCurrentInstant()
    {
        var idx = SceneManager.GetActiveScene().buildIndex;
        LoadSceneInstantByIndex(idx);
    }

    public void LoadNextInstant()
    {
        var next = SceneManager.GetActiveScene().buildIndex + 1;
        if (IsInBuildSettings(next)) LoadSceneInstantByIndex(next);
    }

    // ====== CÁCH 2: Mượt, bất đồng bộ (có/không có Loading) ======
    public void LoadSceneAsync(string sceneName)
    {
        if (!IsInBuildSettings(sceneName))
        {
            Debug.LogError($"[SceneLoader] Scene '{sceneName}' chưa được add vào Build Settings.");
            return;
        }
        StartCoroutine(CoLoadAsync(sceneName));
    }

    IEnumerator CoLoadAsync(string sceneName)
    {
        // Hiện panel Loading (nếu có)
        if (loadingCanvas)
        {
            loadingCanvas.gameObject.SetActive(true);
            yield return StartCoroutine(FadeCanvas(loadingCanvas, 0f, 1f, fadeDuration));
        }

        // Bắt đầu load
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        op.allowSceneActivation = false;

        // Chờ load đến ~90% (Unity giữ ~0.9 cho đến khi cho phép activate)
        while (op.progress < 0.9f)
            yield return null;

        // Có thể chèn tip/anim ở đây nếu muốn

        // Cho phép kích hoạt scene
        op.allowSceneActivation = true;

        // Đợi kết thúc
        while (!op.isDone) yield return null;

        // (tùy chọn) giữ thêm rồi tắt panel
        if (loadingCanvas)
        {
            if (holdAfterLoad > 0f) yield return new WaitForSeconds(holdAfterLoad);
            yield return StartCoroutine(FadeCanvas(loadingCanvas, 1f, 0f, fadeDuration));
            loadingCanvas.gameObject.SetActive(false);
        }
    }

    // ====== Utils ======
    IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
    {
        float t = 0f;
        cg.alpha = from;
        cg.blocksRaycasts = true;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;              // dùng unscaled để không ảnh hưởng bởi Time.timeScale
            float k = duration > 0f ? t / duration : 1f;
            cg.alpha = Mathf.Lerp(from, to, k);
            yield return null;
        }
        cg.alpha = to;
        cg.blocksRaycasts = to > 0.99f;
    }

    bool IsInBuildSettings(string sceneName)
    {
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name == sceneName) return true;
        }
        return false;
    }

    bool IsInBuildSettings(int buildIndex)
    {
        return buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings;
    }

    // ====== Thoát game (dùng cho nút Quit) ======
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
