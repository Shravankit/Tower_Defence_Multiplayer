using System;
using System.Collections;
using UnityEngine;

public enum PowerUp
{
    Freeze,
    Overcharge,
    Repair,
    Meteor,
}

/// <summary>Counts and runs the power-ups of this player.</summary>
public class PowerUps : MonoBehaviour
{
    public static PowerUps Instance { get; private set; }
    public static readonly int Kinds = Enum.GetValues(typeof(PowerUp)).Length;

    [SerializeField] int startAmount = 1;
    [SerializeField] float freezeSeconds = 5f;
    [SerializeField] float overchargeSeconds = 10f;
    [SerializeField] float overchargeDamage = 2f;
    [Tooltip("Part of its full health that every enemy loses")]
    [SerializeField][Range(0f, 1f)] float meteorDamage = 0.4f;

    MultiplayerManager manager;
    int[] counts;
    float freezeUntil;
    float overchargeUntil;

    public event Action Changed;

    public static bool EnemiesFrozen => Instance != null && Time.time < Instance.freezeUntil;
    public static float DamageMultiplier => Instance != null && Time.time < Instance.overchargeUntil ? Instance.overchargeDamage : 1f;

    void Awake()
    {
        Instance = this;
        manager = FindObjectOfType<MultiplayerManager>();
        counts = new int[Kinds];
        for (int i = 0; i < Kinds; i++) counts[i] = startAmount;
    }

    public int Count(PowerUp kind) => counts[(int)kind];

    /// <summary>How much of the effect is left, 1 = just started, 0 = not active.</summary>
    public float Remaining01(PowerUp kind)
    {
        if (kind == PowerUp.Freeze) return Mathf.Clamp01((freezeUntil - Time.time) / freezeSeconds);
        if (kind == PowerUp.Overcharge) return Mathf.Clamp01((overchargeUntil - Time.time) / overchargeSeconds);
        return 0f;
    }

    public string Describe(PowerUp kind)
    {
        switch (kind)
        {
            case PowerUp.Freeze: return $"Freeze: all enemies stop for {freezeSeconds:0} seconds";
            case PowerUp.Overcharge: return $"Overcharge: towers deal x{overchargeDamage:0.#} damage for {overchargeSeconds:0} seconds";
            case PowerUp.Repair: return "Repair: all towers get their full health back";
            default: return $"Meteor: every enemy loses {meteorDamage * 100f:0}% of its full health";
        }
    }

    public void Add(PowerUp kind)
    {
        counts[(int)kind]++;
        Changed?.Invoke();
    }

    public void Use(PowerUp kind)
    {
        if (!manager.GameStarted || counts[(int)kind] <= 0) return;

        counts[(int)kind]--;
        Changed?.Invoke();
        Apply(kind, manager.playerName);
        manager.SendPowerUp(kind);
    }

    IEnumerator MeteorImpact()
    {
        yield return new WaitForSeconds(GameEffects.MeteorFall);

        // A kill removes the enemy from the list
        for (int i = Enemies.Active.Count - 1; i >= 0; i--)
        {
            EnemyHealth enemy = Enemies.Active[i].Health;
            enemy.TakeDamage(enemy.MaxHealth * meteorDamage);
        }
    }

    /// <summary>Runs the effect, also for power-ups used by other players.</summary>
    public void Apply(PowerUp kind, string playerName)
    {
        switch (kind)
        {
            case PowerUp.Freeze:
                GameAudio.Play(Sound.Freeze);
                GameEffects.Freeze();
                freezeUntil = Time.time + freezeSeconds;
                break;
            case PowerUp.Overcharge:
                GameAudio.Play(Sound.Overcharge);
                overchargeUntil = Time.time + overchargeSeconds;
                break;
            case PowerUp.Repair:
                GameAudio.Play(Sound.Repair);
                TowerSystem.Instance.RepairAll();
                break;
            case PowerUp.Meteor:
                GameAudio.Play(Sound.Meteor);
                GameEffects.Meteors();
                StartCoroutine(MeteorImpact());
                break;
        }

        if (GameHud.Instance != null) GameHud.Instance.Toast(manager.MultiplayerEnabled ? $"{playerName} used {kind}!" : $"{kind}!", UiKit.Gold);
    }
}
