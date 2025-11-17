using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Blocks/BlockType", fileName = "NewBlockType")]
public class BlockType : ScriptableObject
{
    [Header("ID & Tile gốc")]
    public string id = "dirt";
    public TileBase tile;

    [Header("Tính chất")]
    public bool breakable = true; // Bedrock -> false
    [Tooltip("Thời gian phá = hardness / toolPower (giây)")]
    public float hardness = 1f;   // Dirt=1, Stone=3, Basalt=5...

    [System.Serializable]
    public class Drop
    {
        public ItemDefinition item;
        public int min = 1;
        public int max = 1;
        [Range(0, 1f)] public float chance = 1f;
    }

    [Header("Loot Table")]
    public List<Drop> drops = new List<Drop>();
}
