using UnityEngine;
using UnityEngine.SceneManagement;

public class BootLoader : MonoBehaviour
{
    void Start()
    {
        // Đảm bảo service tồn tại
        if (!SaveManager.Instance)
        {
            var go = new GameObject("[SaveManager]");
            go.AddComponent<SaveManager>();
        }

        if (!WorldChangeLogger.I)
        {
            var go = new GameObject("[WorldChangeLogger]");
            go.AddComponent<WorldChangeLogger>();
        }

        // Chuyển đến scene Home
        SceneManager.LoadScene("Home");
    }
}
