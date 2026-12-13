using UnityEngine;

public class ToargetLocator : MonoBehaviour
{

    Enemies enemyTarget;
    int lastParticles;
    [SerializeField] Transform weapon;
    [SerializeField] ParticleSystem towerParticles;
    [SerializeField] float towerRange = 15f;

    public ParticleSystem Particles => towerParticles;
    public float Range => towerRange + RangeBonus;
    public float RangeBonus { get; set; }
    public TargetMode Mode { get; set; } = TargetMode.First;


    void Update()
    {
        FindTarget();
        AimWeapon();
        PlayShots();
    }

    // Every bolt is a particle, so one more particle is one more shot
    void PlayShots()
    {
        int particles = towerParticles.particleCount;
        if (particles > lastParticles) GameAudio.Play(Sound.Shoot, transform.position);
        lastParticles = particles;
    }

    void FindTarget()
    {
        enemyTarget = Enemies.Target(transform.position, Range, Mode);
    }

    void AimWeapon()
    {
        Attack(enemyTarget != null);

        // Nothing in range: turn to the enemy that comes next
        Enemies lookAt = enemyTarget != null ? enemyTarget : Enemies.Closest(transform.position, Mathf.Infinity);
        if (lookAt == null) return;

        // Aim where the enemy will be when the bolt arrives
        Vector3 goal = lookAt.transform.position;
        float flight = Vector3.Distance(weapon.position, goal) / towerParticles.main.startSpeed.constant;
        weapon.LookAt(goal + lookAt.Movement.Velocity * flight);
    }

    void Attack(bool isActive)
    {
        var ParticleEmission = towerParticles.emission;

        ParticleEmission.enabled = isActive;
    }
}
