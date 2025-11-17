using UnityEngine;
using System;

[DefaultExecutionOrder(-150)]
public class PickaxeService : MonoBehaviour
{
    public static PickaxeService Instance { get; private set; }

    // Chặn PlayerPrefs trong cả phiên (khi Load / New Game)
    public static bool ForceNoPlayerPrefsThisSession = false;

    [Header("Setup")]
    public PickaxeDatabase database;
    public PickaxeDefinition startingPickaxe;
    public bool loadFromSave = true; // chỉ dùng khi không load world save

    [Header("In-hand Visual (optional)")]
    [SerializeField] private SpriteRenderer handSpriteRenderer;
    [SerializeField] private bool fallbackUseIcon = true;

    [Header("State (runtime)")]
    public PickaxeState state = new PickaxeState();

    public event Action<int, int> OnDurabilityChanged;
    public event Action<PickaxeDefinition> OnPickaxeChanged;
    public event Action OnBroken;

    private const string KEY_AXE_ID  = "pickaxe_id";
    private const string KEY_AXE_DUR = "pickaxe_dur";

    private bool _usePlayerPrefsFallback; // true khi KHÔNG load save file

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        var sm = SaveManager.Instance;
        bool isLoadingSave = sm && sm.PendingLoad;

        // cầu dao ưu tiên: nếu ForceNoPlayerPrefsThisSession = true => KHÔNG dùng prefs
        _usePlayerPrefsFallback = loadFromSave && !isLoadingSave && !ForceNoPlayerPrefsThisSession;

        InitState();
    }

    private void InitState()
    {
        var def = startingPickaxe;

        if (_usePlayerPrefsFallback)
        {
            int defaultId = startingPickaxe ? startingPickaxe.id : 0;
            int id = PlayerPrefs.GetInt(KEY_AXE_ID, defaultId);
            var fromDb = database ? database.GetById(id) : null;
            if (fromDb) def = fromDb;
        }

        state.def = def;
        state.currentDurability = def
            ? (_usePlayerPrefsFallback ? PlayerPrefs.GetInt(KEY_AXE_DUR, def.maxDurability) : def.maxDurability)
            : 0;

        state.Clamp();
        ApplyHandSprite();
        RaiseAll(); // <-- ĐÃ CÓ HÀM NÀY BÊN DƯỚI
    }

    private void ApplyHandSprite()
    {
        if (!handSpriteRenderer) return;
        var def = state?.def;
        handSpriteRenderer.sprite = def
            ? (def.handSprite ? def.handSprite : (fallbackUseIcon ? def.icon : null))
            : null;
    }

    // ===== API =====
    public float GetPower() => (state?.def ? state.def.basePower : 1f);
    public bool  IsBroken => state != null && state.currentDurability <= 0;
    public int   CurDurability => state?.currentDurability ?? 0;
    public int   MaxDurability => state?.def ? state.def.maxDurability : 0;
    public PickaxeDefinition CurrentDef => state?.def;

    public void ConsumeDurability(int loss)
    {
        if (state?.def == null || loss <= 0 || state.IsBroken) return;
        state.currentDurability -= loss;
        state.Clamp();
        OnDurabilityChanged?.Invoke(state.currentDurability, state.Max);
        if (state.IsBroken) OnBroken?.Invoke();
    }

    public void SetDurability(int cur)
    {
        if (state?.def == null) return;
        state.currentDurability = Mathf.Clamp(cur, 0, state.Max);
        OnDurabilityChanged?.Invoke(state.currentDurability, state.Max);
        if (state.IsBroken) OnBroken?.Invoke();
    }

    public void Equip(PickaxeDefinition def)
    {
        state.def = def;
        state.currentDurability = def ? def.maxDurability : 0;
        state.Clamp();
        ApplyHandSprite();
        RaiseAll();
    }

    // Dùng khi load từ WorldSave (KHÔNG đụng PlayerPrefs)
    public void ApplyFromSave(PickaxeDefinition def, int durability)
    {
        state.def = def;
        state.currentDurability = Mathf.Clamp(durability, 0, def ? def.maxDurability : 0);
        state.Clamp();
        ApplyHandSprite();
        RaiseAll();
    }

    public PickaxeDefinition GetNextTierDef() => database ? database.GetNextOf(state.def) : null;

    public bool CanUpgrade()
    {
        if (!state?.def) return false;
        var next = GetNextTierDef();
        if (!next) return false;
        int cost = state.def.upgradeCost;
        return PlayerWallet.Instance && PlayerWallet.Instance.Gold >= cost;
    }

    public bool TryUpgrade()
    {
        if (!CanUpgrade()) return false;
        int cost = state.def.upgradeCost;
        PlayerWallet.Instance.AddGold(-cost);

        var next = GetNextTierDef();
        state.def = next;
        state.currentDurability = state.Max;
        state.Clamp();
        ApplyHandSprite();
        RaiseAll();
        return true;
    }

    public bool RepairFull()
    {
        if (state?.def == null) return false;
        int missing = MaxDurability - CurDurability;
        if (missing <= 0) return false;

        int cost = state.def.repairFullCost;
        if (!(PlayerWallet.Instance && PlayerWallet.Instance.Gold >= cost)) return false;

        PlayerWallet.Instance.AddGold(-cost);
        state.currentDurability = MaxDurability;
        OnDurabilityChanged?.Invoke(state.currentDurability, MaxDurability);
        return true;
    }

    // ===== PlayerPrefs fallback (chỉ khi _usePlayerPrefsFallback == true) =====
    public void SaveToPrefsIfEnabled()
    {
        if (!_usePlayerPrefsFallback || !state.def) return;
        PlayerPrefs.SetInt(KEY_AXE_ID,  state.def.id);
        PlayerPrefs.SetInt(KEY_AXE_DUR, Mathf.Clamp(state.currentDurability, 0, state.Max));
        PlayerPrefs.Save();
    }
    void OnApplicationPause(bool p){ if (p) SaveToPrefsIfEnabled(); }
    void OnApplicationQuit(){ SaveToPrefsIfEnabled(); }

    // ===== Reset / Utility =====
    public void ResetToStart(bool ignorePrefs = true)
    {
        if (ignorePrefs) ForceNoPlayerPrefsThisSession = true;
        var def = startingPickaxe;
        state.def = def;
        state.currentDurability = def ? def.maxDurability : 0;
        state.Clamp();
        ApplyHandSprite();
        RaiseAll();
    }

    public static void ClearPickaxePrefs()
    {
        PlayerPrefs.DeleteKey(KEY_AXE_ID);
        PlayerPrefs.DeleteKey(KEY_AXE_DUR);
        PlayerPrefs.Save();
    }

    // ======= HÀM NÀY LÀ NGUYÊN NHÂN BÁO LỖI KHI THIẾU =======
    private void RaiseAll()
    {
        OnPickaxeChanged?.Invoke(state.def);
        OnDurabilityChanged?.Invoke(state.currentDurability, state.Max);
        if (state.IsBroken) OnBroken?.Invoke();
    }
}
