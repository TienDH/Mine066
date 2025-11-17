using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Block/Loot Table")]
public class BlockLootDefinition : ScriptableObject
{
    [System.Serializable]
    public class Drop
    {
        public ItemDefinition item;
        public int min = 1;
        public int max = 1;
        [Range(0, 1f)] public float chance = 1f;
    }

    public List<Drop> drops = new List<Drop>();
}
