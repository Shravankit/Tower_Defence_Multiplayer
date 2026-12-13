using System;
using UnityEngine;

/// <summary>Elements are flags, so every mix of elements is its own tower (Fire + Ice = Steam ...).</summary>
[Flags]
public enum Element
{
    None = 0,
    Fire = 1,
    Ice = 2,
    Storm = 4,
}

public static class ElementInfo
{
    public const int Combinations = 8;

    public static string TowerName(Element elements)
    {
        switch ((int)elements)
        {
            case 0: return "Ballista";
            case 1: return "Fire Tower";
            case 2: return "Ice Tower";
            case 3: return "Steam Tower";
            case 4: return "Storm Tower";
            case 5: return "Plasma Tower";
            case 6: return "Blizzard Tower";
            default: return "Elemental Tower";
        }
    }

    public static string Describe(Element elements)
    {
        if (elements == Element.None) return "1 damage per bolt";

        string text = "";
        if ((elements & Element.Fire) != 0) text += "burns, +50% damage.  ";
        if ((elements & Element.Ice) != 0) text += "slows enemies by half.  ";
        if ((elements & Element.Storm) != 0) text += "hits a second enemy, fires faster.  ";
        return text.TrimEnd();
    }

    public static Color TowerColor(Element elements)
    {
        if (elements == Element.None) return Color.white;

        Color sum = Color.clear;
        int count = 0;
        if ((elements & Element.Fire) != 0) { sum += UiKit.Fire; count++; }
        if ((elements & Element.Ice) != 0) { sum += UiKit.Ice; count++; }
        if ((elements & Element.Storm) != 0) { sum += UiKit.Storm; count++; }
        return sum / count;
    }
}

/// <summary>Health, owner and elements of one tower on the map.</summary>
public class TowerUnit : MonoBehaviour, IHealthBar
{
    public const int MaxLevel = 5;
    const float RangePerLevel = 1.5f;

    float health;
    float maxHealth;
    float hitFlashUntil;
    float baseEmission;
    ToargetLocator weapon;

    public Element Elements { get; private set; }
    public string Owner { get; private set; }
    public Vector2Int Coordinates { get; private set; }
    public int Level { get; private set; } = 1;
    public int GoldSpent { get; set; }

    public float Health => health;
    public float MaxHealth => maxHealth;
    public float Damage => DamageAt(Level);
    public float Range => weapon.Range;
    public float ShotsPerSecond => weapon.Particles.emission.rateOverTimeMultiplier;
    public TargetMode Mode { get => weapon.Mode; set => weapon.Mode = value; }

    public float DamageAt(int level) => level * ((Elements & Element.Fire) != 0 ? 1.5f : 1f);
    public float RangeAt(int level) => weapon.Range + (level - Level) * RangePerLevel;

    public Vector3 BarPosition => transform.position + Vector3.up * 9f;
    public float Health01 => Mathf.Clamp01(health / maxHealth);
    public string BarLabel => TowerSystem.Instance.SinglePlayer ? ElementInfo.TowerName(Elements) + (Level > 1 ? $" {Level}" : "") : Owner;
    public float BarWidth => 72f;
    public Color BarColor
    {
        get
        {
            if (Time.time < hitFlashUntil) return Color.white;
            return Health01 > 0.5f ? UiKit.Good : Health01 > 0.25f ? UiKit.Gold : UiKit.Danger;
        }
    }

    public void Setup(Vector2Int coordinates, string owner, Element elements, float startHealth)
    {
        Coordinates = coordinates;
        Owner = owner;
        weapon = GetComponent<ToargetLocator>();
        baseEmission = weapon.Particles.emission.rateOverTimeMultiplier;

        // The screen bar shows the owner, the name panel of the prefab is not needed
        Canvas oldPanel = GetComponentInChildren<Canvas>(true);
        if (oldPanel != null) oldPanel.gameObject.SetActive(false);

        SetElements(elements, startHealth);
        if (HealthBars.Instance != null) HealthBars.Instance.Track(this);
    }

    /// <summary>Changes the mix and repairs the tower completely.</summary>
    public void SetElements(Element elements, float newMaxHealth)
    {
        Elements = elements;
        maxHealth = newMaxHealth;
        health = newMaxHealth;

        Color color = ElementInfo.TowerColor(elements);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        block.SetColor("_BaseColor", color);

        foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>())
        {
            mesh.SetPropertyBlock(block);
        }

        ParticleSystem.MainModule main = weapon.Particles.main;
        main.startColor = color;

        ParticleSystem.EmissionModule emission = weapon.Particles.emission;
        emission.rateOverTimeMultiplier = baseEmission * ((elements & Element.Storm) != 0 ? 1.5f : 1f);
    }

    /// <summary>The damage it already took stays.</summary>
    public void LevelUp(float extraHealth)
    {
        Level++;
        maxHealth += extraHealth;
        health += extraHealth;
        weapon.RangeBonus = (Level - 1) * RangePerLevel;
    }

    public void Repair()
    {
        health = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (health <= 0f) return;

        health -= damage;
        hitFlashUntil = Time.time + 0.1f;
        GameAudio.Play(Sound.TowerHit, transform.position);

        if (health <= 0f) TowerSystem.Instance.Destroyed(this);
    }

    void OnDestroy()
    {
        if (HealthBars.Instance != null) HealthBars.Instance.Untrack(this);
    }
}
