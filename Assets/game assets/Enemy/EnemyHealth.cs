using UnityEngine;
using UnityEngine.UI;


[RequireComponent(typeof(Enemy))]
public class EnemyHealth : MonoBehaviour, IHealthBar
{
    const float BurnDamagePerSecond = 0.5f;
    const float ChainRange = 15f;

    [SerializeField] int maxHitPoints = 5;

    [Tooltip("it will increase the enemy health by 1 after enemy dies everytime")]
    [SerializeField] int hitRamp = 1;
    [SerializeField] float currentHit = 0;

    [Header("HealthBar")]
    [SerializeField] Slider healthBar;
    [SerializeField] float minHealth;
    [SerializeField] float maxHealth;

    Enemy enemy;
    EnemyMovement movement;
    Enemies marker;

    float burnUntil;
    float slowUntil;

    Vector3 normalScale;
    string normalLabel;
    Renderer[] renderers;
    MaterialPropertyBlock tintBlock;
    Color tint = Color.white;

    public float DropChance { get; set; }
    public float MaxHealth => maxHitPoints;
    public float Current => currentHit;

    // ---- health bar on the screen
    public Vector3 BarPosition => transform.position + Vector3.up * (6f * transform.localScale.y);
    public float Health01 => Mathf.Clamp01(currentHit / maxHitPoints);
    public string BarLabel { get; private set; }
    public float BarWidth => transform.localScale.x > 1.1f ? 92f : 64f;
    public Color BarColor
    {
        get
        {
            if (PowerUps.EnemiesFrozen || Time.time < slowUntil) return UiKit.Ice;
            if (Time.time < burnUntil) return UiKit.Fire;
            return UiKit.Danger;
        }
    }

    void Awake()
    {
        enemy = GetComponent<Enemy>();
        movement = GetComponent<EnemyMovement>();
        marker = GetComponent<Enemies>();
        normalLabel = name.Replace("(Clone)", "").Replace("Enemy ", "").Trim();
        BarLabel = normalLabel;
        normalScale = transform.localScale;
        renderers = GetComponentsInChildren<MeshRenderer>(true);
        tintBlock = new MaterialPropertyBlock();

        healthBar.minValue = minHealth;
        healthBar.maxValue = maxHealth;
    }

    /// <summary>In waves the health comes from the wave number, not from the kills before. Call it before enabling.</summary>
    public void SetupForWave(int health, bool boss)
    {
        maxHitPoints = health;
        hitRamp = 0;
        transform.localScale = boss ? normalScale * 1.5f : normalScale;
        BarLabel = boss ? "BOSS" : normalLabel;
    }

    void OnEnable()
    {
        SetTint(Color.white);
        currentHit = maxHitPoints;
        burnUntil = 0f;
        slowUntil = 0f;
        healthBar.value = maxHealth;

        if (HealthBars.Instance != null)
        {
            // The screen bar replaces the small bar of the prefab
            healthBar.GetComponentInParent<Canvas>(true).gameObject.SetActive(false);
            HealthBars.Instance.Track(this);
        }
    }

    void OnDisable()
    {
        if (HealthBars.Instance != null) HealthBars.Instance.Untrack(this);
    }

    void SetTint(Color color)
    {
        if (color == tint) return;

        tint = color;
        tintBlock.SetColor("_Color", color);
        tintBlock.SetColor("_BaseColor", color);
        foreach (Renderer part in renderers) part.SetPropertyBlock(color == Color.white ? null : tintBlock);
    }

    void Update()
    {
        bool cold = PowerUps.EnemiesFrozen || Time.time < slowUntil;
        SetTint(cold ? UiKit.Ice : Time.time < burnUntil ? UiKit.Fire : Color.white);

        movement.SpeedMultiplier = PowerUps.EnemiesFrozen ? 0f : Time.time < slowUntil ? 0.5f : 1f;

        if (Time.time < burnUntil) TakeDamage(BurnDamagePerSecond * Time.deltaTime);
    }

    void OnParticleCollision(GameObject other)
    {
        TowerUnit tower = other.GetComponentInParent<TowerUnit>();
        Element elements = tower != null ? tower.Elements : Element.None;
        float damage = PowerUps.DamageMultiplier * (tower != null ? tower.Damage : 1f);

        GameAudio.Play(Sound.Hit, transform.position);

        if ((elements & Element.Fire) != 0) burnUntil = Time.time + 3f;

        if ((elements & Element.Ice) != 0) slowUntil = Time.time + 2f;

        if ((elements & Element.Storm) != 0)
        {
            Enemies next = Enemies.Closest(transform.position, ChainRange, marker);
            if (next != null) next.Health.TakeDamage(damage * 0.5f);
        }

        TakeDamage(damage);
    }

    public void TakeDamage(float damage)
    {
        // Several bolts can hit in the same frame, only the first kill counts
        if (!gameObject.activeSelf) return;

        currentHit -= damage;
        healthBar.value = maxHealth * Health01;

        if (currentHit > 0f) return;

        Vector3 position = transform.position;
        GameAudio.Play(Sound.EnemyDeath, position);
        GameEffects.EnemyDied(position, transform.localScale.y);
        gameObject.SetActive(false);
        maxHitPoints += hitRamp;
        enemy.GoldDeposit();

        if (GameHud.Instance != null) GameHud.Instance.EnemyKilled(position, DropChance);
    }
}
