using UnityEngine;
using System;

public class TorchInventory : MonoBehaviour
{
    public static TorchInventory Instance { get; private set; }

    public int count = 5; // số đuốc khởi đầu
    public bool isPlacingMode { get; private set; }

    public event Action OnChanged;

    const string PP_TORCH_COUNT = "torch_count";

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        count = PlayerPrefs.GetInt(PP_TORCH_COUNT, count);
    }

    public void Add(int amount)
    {
        count += Mathf.Max(0, amount);
        Save();
        OnChanged?.Invoke();
    }

    public bool TryConsume(int amount)
    {
        if (count < amount) return false;
        count -= amount;
        Save();
        OnChanged?.Invoke();
        return true;
    }

    public void SetPlacingMode(bool enable)
    {
        if (count <= 0) enable = false;
        isPlacingMode = enable;
        OnChanged?.Invoke();
    }

    void Save()
    {
        PlayerPrefs.SetInt(PP_TORCH_COUNT, count);
    }
}
