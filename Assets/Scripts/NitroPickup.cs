using UnityEngine;

/// <summary>Collectible that refills nitro energy. Pulse animation runs on the child "Visual".</summary>
public class NitroPickup : MonoBehaviour
{
    [SerializeField] private float energyAmount = 35f;

    public bool IsCollected { get; private set; }

    public void Collect(NitroController nitro)
    {
        if (IsCollected) return;
        IsCollected = true;
        if (nitro != null) nitro.AddEnergy(energyAmount);
        AudioManager.Instance.PlayCoin();
        gameObject.SetActive(false);
    }
}
