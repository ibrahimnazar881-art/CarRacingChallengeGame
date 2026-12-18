using System.Collections;
using UnityEngine;

/// <summary>
/// Put on anything that hurts the car (road barriers, cones, track walls).
/// CarHealth reads <see cref="Damage"/>; the obstacle gives visual feedback when hit.
/// </summary>
public class ObstacleController : MonoBehaviour
{
    [SerializeField] private float damage = 8f;
    [SerializeField] private Color flashColor = new Color(1f, 0.4f, 0.4f, 1f);

    public float Damage => damage;

    /// <summary>Used by the Editor builder to configure prefabs.</summary>
    public void SetDamage(float value) { damage = value; }

    private SpriteRenderer sprite;
    private Color originalColor;
    private Coroutine flashRoutine;

    private void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) originalColor = sprite.color;
    }

    /// <summary>Called by CarHealth when the player car hits this obstacle.</summary>
    public void NotifyHit()
    {
        if (sprite == null || !isActiveAndEnabled) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        sprite.color = flashColor;
        yield return new WaitForSeconds(0.12f);
        sprite.color = originalColor;
        flashRoutine = null;
    }
}
