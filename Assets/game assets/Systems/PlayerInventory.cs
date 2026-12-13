using System;
using UnityEngine;

/// <summary>One kind of item: a tower card (with its mix of elements) or a single element.</summary>
public struct InventoryItem
{
    public bool IsTower;
    public Element Elements;

    public static InventoryItem Tower(Element elements) => new InventoryItem { IsTower = true, Elements = elements };
    public static InventoryItem Single(Element element) => new InventoryItem { IsTower = false, Elements = element };

    // The plain Ballista is always available, it only costs gold
    public bool IsInfinite => IsTower && Elements == Element.None;
    public string Name => IsTower ? ElementInfo.TowerName(Elements) : $"{Elements} Element";
}

/// <summary>Counts the items of this player and mixes them.</summary>
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    [SerializeField] int startFire = 1;
    [SerializeField] int startIce = 1;
    [SerializeField] int startStorm = 1;

    readonly int[] elements = new int[ElementInfo.Combinations];
    readonly int[] towers = new int[ElementInfo.Combinations];

    public event Action Changed;

    void Awake()
    {
        Instance = this;
        elements[(int)Element.Fire] = startFire;
        elements[(int)Element.Ice] = startIce;
        elements[(int)Element.Storm] = startStorm;
    }

    public int Count(InventoryItem item) => Counts(item)[(int)item.Elements];

    public bool Has(InventoryItem item) => item.IsInfinite || Count(item) > 0;

    public void Add(InventoryItem item, int amount = 1)
    {
        if (item.IsInfinite) return;

        Counts(item)[(int)item.Elements] += amount;
        Changed?.Invoke();
    }

    public void Use(InventoryItem item) => Add(item, -1);

    /// <summary>Mixes two items into a tower card. Returns false with the reason when they don't mix.</summary>
    public bool Mix(InventoryItem a, InventoryItem b, out string message)
    {
        Element mixed = a.Elements | b.Elements;

        if (!Has(a) || !Has(b)) message = "You don't have that item";
        else if (!a.IsTower && !b.IsTower) message = "Mix an element with a tower card";
        else if ((a.IsTower && b.IsTower && (mixed == a.Elements || mixed == b.Elements)) || (a.Elements & b.Elements) != 0)
            message = "Mix two different elements";
        else
        {
            Use(a);
            Use(b);
            Add(InventoryItem.Tower(mixed));
            message = $"Mixed a {ElementInfo.TowerName(mixed)}: {ElementInfo.Describe(mixed)}";
            return true;
        }

        return false;
    }

    int[] Counts(InventoryItem item) => item.IsTower ? towers : elements;
}
