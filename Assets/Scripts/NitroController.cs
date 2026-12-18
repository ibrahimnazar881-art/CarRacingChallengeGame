using UnityEngine;

/// <summary>
/// Nitro energy management. CarController calls UpdateBoost every physics step;
/// energy drains while boosting and slowly refills otherwise. Pickups add energy.
/// </summary>
public class NitroController : MonoBehaviour
{
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float drainPerSecond = 30f;
    [SerializeField] private float regenPerSecond = 6f;
    [SerializeField] private float minEnergyToStart = 10f;

    [Tooltip("Flame sprite object that is shown while boosting (child of the car).")]
    public GameObject flameVisual;

    public float Energy { get; private set; }
    public float Energy01 => maxEnergy > 0f ? Energy / maxEnergy : 0f;
    public bool IsBoosting { get; private set; }

    private void Awake()
    {
        Energy = maxEnergy;
        SetFlame(false);
    }

    /// <returns>True while the car is actually boosting.</returns>
    public bool UpdateBoost(bool wantsBoost, float deltaTime)
    {
        bool canBoost = wantsBoost && Energy > 0f && (IsBoosting || Energy >= minEnergyToStart);

        if (canBoost)
        {
            Energy = Mathf.Max(0f, Energy - drainPerSecond * deltaTime);
            if (!IsBoosting)
            {
                IsBoosting = true;
                SetFlame(true);
                AudioManager.Instance.PlayNitro();
            }
            if (Energy <= 0f) StopBoost();
        }
        else
        {
            if (IsBoosting) StopBoost();
            Energy = Mathf.Min(maxEnergy, Energy + regenPerSecond * deltaTime);
        }
        return IsBoosting;
    }

    public void AddEnergy(float amount)
    {
        Energy = Mathf.Clamp(Energy + amount, 0f, maxEnergy);
    }

    private void StopBoost()
    {
        IsBoosting = false;
        SetFlame(false);
    }

    private void SetFlame(bool visible)
    {
        if (flameVisual != null) flameVisual.SetActive(visible);
    }
}
