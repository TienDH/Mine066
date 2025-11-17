using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Slots")]
    public int maxSlots = 3;

    [Header("Scenes")]
    public string homeScene = "Home";
    public string gameScene = "Game";

    public int ActiveSlot { get; private set; } = -1;
    public bool PendingLoad { get; private set; } = false;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static string GetSlotFileName(int slot) => $"slot_{slot}.json";
    public static string GetSlotPath(int slot) =>
        Path.Combine(Application.persistentDataPath, GetSlotFileName(slot));
    public static bool SlotExists(int slot) => File.Exists(GetSlotPath(slot));

    public int GetNextFreeSlot()
    {
        for (int i = 1; i <= maxSlots; i++)
            if (!SlotExists(i)) return i;
        return -1;
    }

    public void NewGameInSlot(int slot)
    {
        ActiveSlot = slot;
        PendingLoad = false;
        SceneManager.LoadScene(gameScene);
    }

    public void LoadGameInSlot(int slot)
    {
        if (!SlotExists(slot)) return;
        ActiveSlot = slot;
        PendingLoad = true;
        SceneManager.LoadScene(gameScene);
    }

    public void DeleteSlot(int slot)
    {
        string p = GetSlotPath(slot);
        if (File.Exists(p)) File.Delete(p);
        if (ActiveSlot == slot) { ActiveSlot = -1; PendingLoad = false; }
        Debug.Log($"Deleted slot {slot}");
    }

    public string GetActiveSlotPathOrDefault(string fallback = "world_01.json")
    {
        if (ActiveSlot > 0) return GetSlotPath(ActiveSlot);
        return Path.Combine(Application.persistentDataPath, fallback);
    }
}
