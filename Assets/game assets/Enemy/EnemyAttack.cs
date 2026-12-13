using UnityEngine;

/// <summary>Shoots bolts at the closest tower while the enemy walks past. Added and configured by the enemy pool.</summary>
public class EnemyAttack : MonoBehaviour
{
    float damage;
    float interval;
    float range;
    float nextShot;

    public void Setup(float damage, float interval, float range)
    {
        this.damage = damage;
        this.interval = interval;
        this.range = range;
    }

    void OnEnable()
    {
        nextShot = Time.time + Random.Range(0.3f, 1f);
    }

    void Update()
    {
        if (Time.time < nextShot || PowerUps.EnemiesFrozen || TowerSystem.Instance == null) return;

        TowerUnit tower = TowerSystem.Instance.Closest(transform.position, range);
        if (tower == null) return;

        nextShot = Time.time + interval;
        TowerSystem.Instance.Shoot(transform.position + Vector3.up * 3f, tower, damage);
    }
}
