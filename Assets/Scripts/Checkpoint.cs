using UnityEngine;

/// <summary>
/// Trigger zone across the road. Reports to LapManager when the player drives through it.
/// Checkpoint 0 is the start/finish line.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    public int index;
    public bool isStartFinish;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // The player car must be tagged "Player" (on the object that owns the Rigidbody2D).
        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.CompareTag("Player")) return;
        if (LapManager.Instance != null) LapManager.Instance.CheckpointPassed(index);
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = isStartFinish ? Color.white : new Color(0.2f, 1f, 0.4f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
