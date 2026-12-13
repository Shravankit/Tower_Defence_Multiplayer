using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class enemyObjectPool : MonoBehaviour
{

    [SerializeField] GameObject enemyPool;
    [SerializeField][Range(0.1f, 50f)] int poolsize = 5;
    [SerializeField][Range(0.1f, 30f)] float timer = 2f;

    [Header("Difficulty ramp")]
    [Tooltip("Seconds to wait before the first enemy")]
    [SerializeField] float startDelay = 0f;
    [Tooltip("The spawn timer is multiplied by this after every spawn. 1 = constant rate")]
    [SerializeField][Range(0.5f, 1f)] float timerRamp = 1f;
    [Tooltip("The spawn timer never goes below this")]
    [SerializeField] float minTimer = 0.5f;

    [Header("Entrance (off = first tile of the path)")]
    [SerializeField] bool useStartCoordinates;
    [SerializeField] Vector2Int startCoordinates;

    [Header("Attack on towers (0 damage = no attack)")]
    [SerializeField] float attackDamage = 0f;
    [SerializeField] float attackInterval = 1.5f;
    [SerializeField] float attackRange = 15f;

    [Tooltip("Chance that a killed enemy drops an element or a power-up")]
    [SerializeField][Range(0f, 1f)] float dropChance = 0f;

    [Tooltip("Other pools started together with this one")]
    [SerializeField] enemyObjectPool[] linkedPools = new enemyObjectPool[0];

    GameObject[] pool;

    public Vector2Int StartCoordinates => startCoordinates;

    void Awake()
    {
        PopulatePool();
    }

    void Start()
    {
        // StartCoroutine(EnemyObjectPool());
    }

    void PopulatePool()
    {
        pool = new GameObject[poolsize];

        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = CreateEnemy();
        }
    }

    GameObject CreateEnemy()
    {
        GameObject created = Instantiate(enemyPool, transform);
        created.SetActive(false);

        created.GetComponent<EnemyHealth>().DropChance = dropChance;

        if (attackDamage > 0f)
        {
            created.AddComponent<EnemyAttack>().Setup(attackDamage, attackInterval, attackRange);
        }

        if (useStartCoordinates)
        {
            created.GetComponent<EnemyMovement>().SetStart(startCoordinates);
        }

        return created;
    }

    /// <summary>This pool and the pools that start together with it.</summary>
    public enemyObjectPool[] WithLinked()
    {
        List<enemyObjectPool> all = new List<enemyObjectPool> { this };
        all.AddRange(linkedPools);
        return all.ToArray();
    }

    /// <summary>Sends one enemy of a wave. The pool grows when all its enemies are on the map.</summary>
    public void Spawn(Vector2Int entrance, int health, bool boss, int value)
    {
        GameObject free = System.Array.Find(pool, enemy => !enemy.activeSelf);

        if (free == null)
        {
            free = CreateEnemy();
            System.Array.Resize(ref pool, pool.Length + 1);
            pool[pool.Length - 1] = free;
        }

        free.GetComponent<EnemyMovement>().SetStart(entrance);
        free.GetComponent<EnemyHealth>().SetupForWave(health, boss);
        free.GetComponent<Enemy>().Value = value;
        free.SetActive(true);
    }

    void EnabledPoolObjects()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].activeInHierarchy == false)
            {
                pool[i].SetActive(true);
                return;
            }
        }
    }

    IEnumerator EnemyObjectPool()
    {
        float currentTimer = timer;

        yield return new WaitForSeconds(startDelay);

        while (enemyPool)
        {
            EnabledPoolObjects();
            yield return new WaitForSeconds(currentTimer);

            if (timerRamp < 1f)
            {
                currentTimer = Mathf.Max(minTimer, currentTimer * timerRamp);
            }
        }
    }

    public void StartEnemies()
    {
        StartCoroutine(EnemyObjectPool());

        foreach (enemyObjectPool linked in linkedPools)
        {
            linked.StartEnemies();
        }
    }
}
