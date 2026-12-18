using System;
using UnityEngine;

/// <summary>
/// Health and collision damage. Damage depends on the impact speed and on the
/// ObstacleController of whatever was hit.
/// </summary>
public class CarHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float minImpactSpeed = 2.5f;   // softer bumps do no damage
    [SerializeField] private float defaultDamage = 3f;      // for objects without ObstacleController
    [SerializeField] private float hitCooldown = 0.25f;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public float Health01 => maxHealth > 0f ? Current / maxHealth : 0f;

    public event Action<float, float> HealthChanged;        // (current, max)
    public event Action Died;

    private float lastHitTime = -10f;
    private bool dead;

    private void Awake() { Current = maxHealth; }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (dead || Time.time - lastHitTime < hitCooldown) return;
        if (RaceManager.Instance != null && !RaceManager.Instance.IsRacing) return;

        float impact = collision.relativeVelocity.magnitude;
        if (impact < minImpactSpeed) return;
        lastHitTime = Time.time;

        ObstacleController obstacle = collision.collider.GetComponentInParent<ObstacleController>();
        float baseDamage = obstacle != null ? obstacle.Damage : defaultDamage;
        if (obstacle != null) obstacle.NotifyHit();

        TakeDamage(baseDamage * Mathf.Clamp(impact / 10f, 0.5f, 2f));
        AudioManager.Instance.PlayCollision(Mathf.Clamp(impact / 12f, 0.35f, 1f));
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;
        Current = Mathf.Max(0f, Current - amount);
        HealthChanged?.Invoke(Current, maxHealth);

        if (Current <= 0f)
        {
            dead = true;
            Died?.Invoke();
        }
    }
}
