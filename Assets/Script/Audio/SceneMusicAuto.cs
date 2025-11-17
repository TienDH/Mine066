using UnityEngine;

public class SceneMusicAuto : MonoBehaviour
{
    public bool playOnEnable = true;

    void OnEnable()
    {
        if (playOnEnable && AudioManager.Instance)
            AudioManager.Instance.PlayMusic(); // phát musicClip mặc định
    }
}
    