using System.Collections.Generic;
using UnityEngine;

/// <summary>Which enemy in range a tower shoots at. First = closest to the castle.</summary>
public enum TargetMode
{
    First,
    Strongest,
    Nearest,
}

/// <summary>Marks an enemy and keeps the list of all enemies that are alive right now.</summary>
public class Enemies : MonoBehaviour
{
    public static readonly List<Enemies> Active = new List<Enemies>();

    public EnemyHealth Health { get; private set; }
    public EnemyMovement Movement { get; private set; }

    void Awake()
    {
        Health = GetComponent<EnemyHealth>();
        Movement = GetComponent<EnemyMovement>();
    }

    void OnEnable()
    {
        Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    /// <summary>The enemy in range that a tower with this mode wants, or null.</summary>
    public static Enemies Target(Vector3 position, float range, TargetMode mode)
    {
        if (mode == TargetMode.Nearest) return Closest(position, range);

        Enemies target = null;
        float best = 0f;

        foreach (Enemies enemy in Active)
        {
            if ((enemy.transform.position - position).sqrMagnitude >= range * range) continue;

            float score = mode == TargetMode.Strongest ? enemy.Health.Current : -enemy.Movement.TilesLeft;

            if (target == null || score > best)
            {
                best = score;
                target = enemy;
            }
        }

        return target;
    }

    public static Enemies Closest(Vector3 position, float range, Enemies ignore = null)
    {
        Enemies closest = null;
        float best = range * range;

        foreach (Enemies enemy in Active)
        {
            if (enemy == ignore) continue;

            float distance = (enemy.transform.position - position).sqrMagnitude;

            if (distance < best)
            {
                best = distance;
                closest = enemy;
            }
        }

        return closest;
    }
}
