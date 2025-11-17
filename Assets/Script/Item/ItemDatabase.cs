using UnityEngine;
using System.Collections.Generic;

public class ItemDatabase : MonoBehaviour
{
    public static ItemDatabase I;
    public List<ItemDefinition> items = new();

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
    }

    public ItemDefinition Get(int id)
    {
        return items.Find(i => i && i.id == id);
    }
}
