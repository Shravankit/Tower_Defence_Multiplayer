using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the single player level: a building break, a wave, the next break ... and victory after the last wave.
/// Added by the GameHud. All numbers for the difficulty are at the top of this file.
/// </summary>
public class WaveSystem : MonoBehaviour
{
    public const int WaveCount = 10;

    const float FirstBreak = 30f;
    const float Break = 20f;
    const float FirstHealth = 3f;       // of a raider in wave 1
    const float HealthGrowth = 1.22f;   // per wave
    const float BruteHealth = 2.8f;     // compared to a raider of the same wave
    const int BossValue = 4;            // boss gold and damage to the castle, compared to a brute

    // The 1st, 2nd, 3rd and 4th entrance open in these waves
    static readonly int[] entranceOpens = { 1, 3, 5, 7 };

    static int Raiders(int wave) => 3 + 2 * wave;
    static int Brutes(int wave) => wave < 3 ? 0 : (wave - 1) / 2;
    static float BossHealth(int wave) => wave == WaveCount ? 10f : wave == WaveCount / 2 ? 5f : 0f; // 0 = no boss
    static float SpawnGap(int wave) => Mathf.Max(0.9f, 2.8f - 0.17f * wave);
    static int ClearBonus(int wave) => 40 + 10 * wave;

    enum Kind
    {
        Raider,
        Brute,
        Boss,
    }

    MultiplayerManager manager;
    Banking bank;
    enemyObjectPool[] pools;
    bool spawning;
    int waiting;

    /// <summary>The wave that runs now or was cleared last, 0 before the first one.</summary>
    public int Wave { get; private set; }
    public bool Running { get; private set; }
    public float Countdown { get; private set; } = FirstBreak;
    public int EnemiesLeft => waiting + Enemies.Active.Count;

    void Start()
    {
        manager = FindObjectOfType<MultiplayerManager>();
        bank = FindObjectOfType<Banking>();
        pools = manager.enemyObjectPool.WithLinked();
    }

    void Update()
    {
        if (!manager.GameStarted || GameHud.Instance.IsOver) return;

        if (Running)
        {
            if (!spawning && Enemies.Active.Count == 0) Cleared();
            return;
        }

        Countdown -= Time.deltaTime;
        if (Countdown <= 0f) StartNextWave();
    }

    void Cleared()
    {
        Running = false;

        if (Wave >= WaveCount)
        {
            GameHud.Instance.ShowVictory();
            return;
        }

        Countdown = Break;
        bank.Deposit(ClearBonus(Wave));
        GameAudio.Play(Sound.Pickup);
        GameHud.Instance.Toast($"Wave {Wave} cleared!  +{ClearBonus(Wave)} gold", UiKit.Good);
    }

    public void StartNextWave()
    {
        if (Running || !manager.GameStarted || GameHud.Instance.IsOver || Wave >= WaveCount) return;

        Wave++;
        Running = true;
        GameAudio.Play(Sound.WaveStart);

        int opened = System.Array.IndexOf(entranceOpens, Wave);
        string news = Wave > 1 && opened > 0 && opened < pools.Length ? $"  The {Side(pools[opened])} entrance is open!" : "";
        string boss = BossHealth(Wave) > 0f ? "  A boss is coming!" : "";
        GameHud.Instance.Toast($"Wave {Wave}{news}{boss}", UiKit.Gold);

        StartCoroutine(SpawnWave(Wave));
    }

    IEnumerator SpawnWave(int wave)
    {
        List<Kind> order = Order(wave);
        int open = OpenEntrances(wave);

        spawning = true;
        waiting = order.Count;

        foreach (Kind kind in order)
        {
            Spawn(kind, wave, pools[Random.Range(0, open)].StartCoordinates);
            waiting--;
            yield return new WaitForSeconds(SpawnGap(wave));
        }

        spawning = false;
    }

    static List<Kind> Order(int wave)
    {
        List<Kind> order = new List<Kind>();
        for (int i = 0; i < Raiders(wave); i++) order.Add(Kind.Raider);

        // Brutes walk anywhere between the raiders, the boss is the last one
        for (int i = 0; i < Brutes(wave); i++) order.Insert(Random.Range(1, order.Count + 1), Kind.Brute);
        if (BossHealth(wave) > 0f) order.Add(Kind.Boss);
        return order;
    }

    void Spawn(Kind kind, int wave, Vector2Int entrance)
    {
        // In the scene the 1st pool has raiders and the 2nd has brutes, both can use every entrance here
        enemyObjectPool pool = kind == Kind.Raider ? pools[0] : pools[1];
        float health = FirstHealth * Mathf.Pow(HealthGrowth, wave - 1);

        if (kind == Kind.Brute) health *= BruteHealth;
        if (kind == Kind.Boss) health *= BossHealth(wave);

        pool.Spawn(entrance, Mathf.RoundToInt(health), kind == Kind.Boss, kind == Kind.Boss ? BossValue : 1);
    }

    int OpenEntrances(int wave)
    {
        int open = 0;
        while (open < pools.Length && open < entranceOpens.Length && entranceOpens[open] <= wave) open++;
        return open;
    }

    /// <summary>What the next wave brings, for the building break.</summary>
    public string DescribeNext()
    {
        int wave = Wave + 1;
        string text = $"{Raiders(wave)} raiders";
        if (Brutes(wave) > 0) text += Brutes(wave) == 1 ? ", 1 brute" : $", {Brutes(wave)} brutes";
        if (BossHealth(wave) > 0f) text += ", BOSS";

        List<string> sides = new List<string>();
        for (int i = 0; i < OpenEntrances(wave); i++) sides.Add(Side(pools[i]));
        return $"{text}\nfrom {string.Join(", ", sides)}";
    }

    // The side of the castle the entrance is on
    static string Side(enemyObjectPool pool)
    {
        Vector2Int way = pool.StartCoordinates - PathFinder.Destination;
        if (Mathf.Abs(way.x) > Mathf.Abs(way.y)) return way.x < 0 ? "west" : "east";
        return way.y < 0 ? "south" : "north";
    }
}
