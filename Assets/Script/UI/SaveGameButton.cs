using UnityEngine;

public class SaveGameButton : MonoBehaviour
{
    public WorldSaveSystem saveSystem;
    public void Save() { if (saveSystem) saveSystem.SaveNow(); }
}
