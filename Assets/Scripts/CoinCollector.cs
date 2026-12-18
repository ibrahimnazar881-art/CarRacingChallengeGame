using UnityEngine;

/// <summary>
/// Lives on the player car. Detects trigger collectibles (coins, nitro pickups) and
/// forwards the score to RaceManager.
/// </summary>
public class CoinCollector : MonoBehaviour
{
    private NitroController nitro;

    private void Awake() { nitro = GetComponent<NitroController>(); }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Coin coin))
        {
            if (coin.IsCollected) return;
            coin.Collect();
            if (RaceManager.Instance != null) RaceManager.Instance.AddCoin(coin.Value);
        }
        else if (other.TryGetComponent(out NitroPickup pickup))
        {
            pickup.Collect(nitro);
        }
    }
}
