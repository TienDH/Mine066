using UnityEngine;

public class PickaxeMiningBridge : MonoBehaviour
{
    public PickaxeRotator pickaxe;
    public TerrariaMiningController mining;
    void Update()
    {
        if (pickaxe && mining) mining.SetInput(pickaxe.CurrentAimDir);
    }
}
