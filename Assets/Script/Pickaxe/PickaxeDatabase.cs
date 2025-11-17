using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Mining/Pickaxe Database")]
public class PickaxeDatabase : ScriptableObject
{
    [Tooltip("Sắp xếp từ cấp thấp → cao")]
    public List<PickaxeDefinition> all = new();

    Dictionary<int, PickaxeDefinition> idMap;

    void OnEnable()
    {
        idMap = new Dictionary<int, PickaxeDefinition>();
        foreach (var def in all)
        {
            if (!def) continue;
            if (def.id <= 0) continue;                // id hợp lệ > 0
            if (!idMap.ContainsKey(def.id)) idMap.Add(def.id, def);
        }
    }

    public PickaxeDefinition GetById(int id)
    {
        if (idMap == null) OnEnable();
        return (idMap != null && idMap.TryGetValue(id, out var d)) ? d : null;
    }

    public PickaxeDefinition GetNextOf(PickaxeDefinition def)
    {
        if (!def || all == null || all.Count == 0) return null;
        int idx = all.IndexOf(def);
        return (idx >= 0 && idx + 1 < all.Count) ? all[idx + 1] : null;
    }
}
