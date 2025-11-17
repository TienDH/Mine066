using System;
using UnityEngine;

[Serializable]
public class PickaxeState
{
    public PickaxeDefinition def;
    public int currentDurability;

    public int Max => def ? def.maxDurability : 0;
    public bool IsBroken => currentDurability <= 0;

    public void Clamp() => currentDurability = Mathf.Clamp(currentDurability, 0, Max);
}
