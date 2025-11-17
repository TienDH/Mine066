// PlayerWallet.cs
using System;
using UnityEngine;
using TMPro;

public class PlayerWallet : MonoBehaviour
{
    public static PlayerWallet Instance { get; private set; }

    [Min(0)]
    [SerializeField] int gold = 0; // private backing field
    public TextMeshProUGUI goldText; // gán nếu muốn hiển thị ở HUD

    // Event: (oldAmount, newAmount)
    public event Action<int,int> OnGoldChanged;

    public int Gold => gold;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        UpdateUI();
    }

    /// <summary>
    /// Add gold (positive or negative). Negative values will reduce gold but not below 0.
    /// This will fire OnGoldChanged only when the value actually changes.
    /// </summary>
    public void AddGold(int amount)
    {
        if (amount == 0) return;
        int old = gold;
        gold = Mathf.Max(0, gold + amount);
        if (gold != old)
        {
            UpdateUI();
            OnGoldChanged?.Invoke(old, gold);
        }
    }

    /// <summary>
    /// Try spend gold. Returns true if enough gold and spent.
    /// Fires OnGoldChanged when success.
    /// </summary>
    public bool SpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (gold < amount) return false;
        int old = gold;
        gold -= amount;
        UpdateUI();
        OnGoldChanged?.Invoke(old, gold);
        return true;
    }

    void UpdateUI()
    {
        if (goldText) goldText.text = $"{gold}";
    }
}
