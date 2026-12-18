using UnityEngine;

/// <summary>Collectible coin. The spin animation is played by the Animator on the child "Visual".</summary>
public class Coin : MonoBehaviour
{
    [SerializeField] private int value = 1;

    public int Value => value;
    public bool IsCollected { get; private set; }

    public void Collect()
    {
        if (IsCollected) return;
        IsCollected = true;
        AudioManager.Instance.PlayCoin();
        gameObject.SetActive(false); // disabled instead of destroyed: no garbage, resets on scene reload
    }
}
