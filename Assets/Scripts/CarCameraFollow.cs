using UnityEngine;

/// <summary>Smooth top-down follow camera with a slight speed-based zoom-out.</summary>
[RequireComponent(typeof(Camera))]
public class CarCameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private float baseSize = 9f;
    [SerializeField] private float speedZoom = 2.5f;
    [SerializeField] private float maxSpeedForZoom = 22f;

    private Camera cam;
    private Rigidbody2D targetBody;
    private Vector3 velocity;

    private void Awake() { cam = GetComponent<Camera>(); }

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }
        if (target != null)
        {
            targetBody = target.GetComponent<Rigidbody2D>();
            transform.position = new Vector3(target.position.x, target.position.y, -10f);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = new Vector3(target.position.x, target.position.y, -10f);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        if (cam.orthographic && targetBody != null)
        {
            float t = Mathf.Clamp01(targetBody.linearVelocity.magnitude / maxSpeedForZoom);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, baseSize + speedZoom * t, Time.deltaTime * 2f);
        }
    }
}
