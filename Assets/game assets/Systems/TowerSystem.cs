using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Places, mixes and removes towers, for this player and for towers received from other players.</summary>
public class TowerSystem : MonoBehaviour
{
    public static TowerSystem Instance { get; private set; }

    [SerializeField] int towerCost = 50;
    [SerializeField] float towerHealth = 150f;
    [SerializeField] float extraHealthPerElement = 50f;

    [Header("Tower panel")]
    [Tooltip("The upgrade to level 2. Every further level costs levelCostStep more")]
    [SerializeField] int levelCost = 40;
    [SerializeField] int levelCostStep = 10;
    [SerializeField] float healthPerLevel = 30f;
    [Tooltip("Gold to repair a tower from 0 to full health")]
    [SerializeField] int fullRepairCost = 30;
    [Tooltip("Part of the gold spent on a tower that selling gives back")]
    [SerializeField][Range(0f, 1f)] float sellPart = 0.6f;

    [Tooltip("Model of the bolt that enemies shoot")]
    [SerializeField] GameObject boltPrefab;
    [SerializeField] float boltSpeed = 40f;

    MultiplayerManager manager;
    Banking bank;
    readonly Dictionary<Vector2Int, TowerUnit> towers = new Dictionary<Vector2Int, TowerUnit>();

    public bool SinglePlayer => !manager.MultiplayerEnabled;
    public int Cost => towerCost;
    public int Count => towers.Count;
    public GameObject TowerPrefab => manager.towerGameObject;

    void Awake()
    {
        Instance = this;
        manager = FindObjectOfType<MultiplayerManager>();
        bank = FindObjectOfType<Banking>();
    }

    // ---------------------------------------------------------------- player actions

    public TowerUnit TowerAt(Vector2Int coordinates)
    {
        return towers.TryGetValue(coordinates, out TowerUnit tower) ? tower : null;
    }

    public bool IsFree(Vector2Int coordinates)
    {
        return TowerAt(coordinates) == null && Tile(coordinates) is WayPathMultiplayer tile && tile.IsPlaceable;
    }

    /// <summary>Can a tower card with these elements be dropped here? reason explains a refusal.</summary>
    public bool CanDropTower(Vector2Int coordinates, Element elements, out string reason)
    {
        TowerUnit existing = TowerAt(coordinates);

        if (existing != null && (existing.Elements | elements) == existing.Elements) reason = "This mix adds nothing to that tower";
        else if (existing == null && !IsFree(coordinates)) reason = "You can't build here";
        else if (bank.CurrentBalance < towerCost) reason = $"You need {towerCost} gold";
        else reason = null;

        return reason == null;
    }

    public void DropTower(Vector2Int coordinates, Element elements)
    {
        TowerUnit existing = TowerAt(coordinates);

        bank.Withdraw(towerCost);

        if (existing != null)
        {
            existing.GoldSpent += towerCost;
            Mix(existing, elements);
        }
        else Build(coordinates, elements, manager.playerName, true);
    }

    public void Mix(TowerUnit tower, Element added)
    {
        Upgrade(tower, tower.Elements | added);
        Send(tower);
    }

    // ---------------------------------------------------------------- tower panel (single player, not sent to others)

    public int LevelUpCost(TowerUnit tower) => levelCost + (tower.Level - 1) * levelCostStep;
    public int RepairCost(TowerUnit tower) => Mathf.CeilToInt((1f - tower.Health01) * fullRepairCost);
    public int SellValue(TowerUnit tower) => Mathf.RoundToInt(tower.GoldSpent * sellPart);

    public void LevelUp(TowerUnit tower)
    {
        int cost = LevelUpCost(tower);
        if (tower.Level >= TowerUnit.MaxLevel || bank.CurrentBalance < cost) return;

        bank.Withdraw(cost);
        tower.GoldSpent += cost;
        tower.LevelUp(healthPerLevel);
        GameAudio.Play(Sound.TowerMix, tower.transform.position);
        GameEffects.TowerChanged(tower.transform.position, UiKit.Gold);
    }

    public void BuyRepair(TowerUnit tower)
    {
        int cost = RepairCost(tower);
        if (cost == 0 || bank.CurrentBalance < cost) return;

        bank.Withdraw(cost);
        tower.Repair();
        GameAudio.Play(Sound.Repair);
        GameEffects.TowerChanged(tower.transform.position, UiKit.Good);
    }

    public void Sell(TowerUnit tower)
    {
        int gold = SellValue(tower);
        Vector3 position = tower.transform.position;

        Remove(tower);
        bank.Deposit(gold);
        GameAudio.Play(Sound.Pickup);
        GameEffects.Text(position, $"+{gold}", UiKit.Gold);
    }

    // ---------------------------------------------------------------- network

    /// <summary>A tower message: a new tower, or a new mix for a tower that already stands there.</summary>
    public void ApplyRemote(Vector3 position, string owner, Element elements)
    {
        Vector2Int coordinates = PathFinder.ToCoordinates(position);
        TowerUnit existing = TowerAt(coordinates);

        if (existing == null) Build(coordinates, elements, owner, false);
        else if ((existing.Elements | elements) != existing.Elements) Upgrade(existing, existing.Elements | elements);
    }

    void Send(TowerUnit tower)
    {
        manager.SendTowerPlacement(tower.Owner, tower.transform.position, tower.Elements);
    }

    // ---------------------------------------------------------------- shared

    void Build(Vector2Int coordinates, Element elements, string owner, bool local)
    {
        WayPathMultiplayer tile = Tile(coordinates);
        if (tile == null) return;

        tile.IsPlaceable = false;

        GameObject built = Instantiate(manager.towerGameObject, tile.transform.position, Quaternion.identity);
        TowerUnit tower = built.AddComponent<TowerUnit>();
        towers[coordinates] = tower;
        tower.Setup(coordinates, owner, elements, HealthFor(elements, 1));
        tower.GoldSpent = towerCost;
        GameAudio.Play(Sound.TowerBuild, built.transform.position);

        if (local)
        {
            Send(tower);
            manager.SendTileDetails(tile.name, false);
        }
    }

    void Upgrade(TowerUnit tower, Element elements)
    {
        tower.SetElements(elements, HealthFor(elements, tower.Level));
        GameEffects.TowerChanged(tower.transform.position, ElementInfo.TowerColor(elements));
        GameAudio.Play(Sound.TowerMix, tower.transform.position);
    }

    float HealthFor(Element elements, int level)
    {
        float result = towerHealth + (level - 1) * healthPerLevel;
        for (int bits = (int)elements; bits != 0; bits &= bits - 1) result += extraHealthPerElement;
        return result;
    }

    void Remove(TowerUnit tower)
    {
        towers.Remove(tower.Coordinates);
        Tile(tower.Coordinates).IsPlaceable = true;
        Destroy(tower.gameObject);
    }

    public void Destroyed(TowerUnit tower)
    {
        Remove(tower);

        GameEffects.TowerLost(tower.transform.position);
        GameAudio.Play(Sound.TowerDestroyed);

        if (GameHud.Instance != null) GameHud.Instance.Toast($"{(SinglePlayer ? "Your" : tower.Owner + "'s")} {ElementInfo.TowerName(tower.Elements)} was destroyed!", UiKit.Danger);
    }

    public void RepairAll()
    {
        foreach (TowerUnit tower in towers.Values) tower.Repair();
    }

    WayPathMultiplayer Tile(Vector2Int coordinates)
    {
        return manager.tiles.TryGetValue($"({coordinates.x}, {coordinates.y})", out WayPathMultiplayer tile) ? tile : null;
    }

    public TowerUnit Closest(Vector3 position, float range)
    {
        TowerUnit closest = null;
        float best = range * range;

        foreach (TowerUnit tower in towers.Values)
        {
            float distance = (tower.transform.position - position).sqrMagnitude;

            if (distance < best)
            {
                best = distance;
                closest = tower;
            }
        }

        return closest;
    }

    // ---------------------------------------------------------------- enemy bolts

    public void Shoot(Vector3 from, TowerUnit target, float damage)
    {
        GameAudio.Play(Sound.EnemyShoot, from);
        StartCoroutine(FlyBolt(from, target, damage));
    }

    IEnumerator FlyBolt(Vector3 from, TowerUnit target, float damage)
    {
        GameObject bolt = Instantiate(boltPrefab, from, Quaternion.identity);

        while (target != null)
        {
            Vector3 goal = target.transform.position + Vector3.up * 3f;
            bolt.transform.LookAt(goal);
            bolt.transform.position = Vector3.MoveTowards(bolt.transform.position, goal, boltSpeed * Time.deltaTime);

            if (bolt.transform.position == goal)
            {
                target.TakeDamage(damage);
                break;
            }

            yield return null;
        }

        Destroy(bolt);
    }
}
