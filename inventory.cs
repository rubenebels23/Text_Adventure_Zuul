using System;
using System.Collections.Generic;

class Inventory
{
    private readonly Dictionary<string, Item> items;
    private readonly int maxWeight;

    public Inventory(int maxWeight = 20)
    {
        this.maxWeight = maxWeight;
        items = new Dictionary<string, Item>();
    }

    // -----------------------------
    // Add item (fail if too heavy)
    // -----------------------------
    public bool Put(string name, Item item)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (item == null) return false;
        if (item.Weight > FreeWeight()) return false;

        // Simple overwrite if same name
        items[name] = item;
        return true;
    }

    // ---------------------------------------
    // TAKE an item (remove from inventory)
    // ---------------------------------------
    public Item Get(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;

        if (!items.TryGetValue(name, out var item))
            return null;

        // <-- This is the correct overload; fixes CS7036
        items.Remove(name);

        return item;
    }

    // -----------------------------
    // Checks & info helpers
    // -----------------------------
    public bool HasItem(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        return items.ContainsKey(name);
    }

    // Optional alias; harmless if unused
    public bool Contains(string name) => HasItem(name);

    public int TotalWeight()
    {
        int total = 0;
        foreach (var kv in items)
            total += kv.Value.Weight;
        return total;
    }

    public int FreeWeight() => maxWeight - TotalWeight();

    public string ShowInventory()
    {
        if (items.Count == 0) return "Nothing";
        return string.Join(", ", items.Keys);
    }

    // Handy if you ever need it
    public bool IsEmpty() => items.Count == 0;
}
