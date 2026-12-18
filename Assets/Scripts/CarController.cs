using UnityEngine;

/// <summary>
/// Arcade top-down car physics on a Rigidbody2D: acceleration, reverse, steering, braking,
/// controlled sideways sliding (lateral grip), nitro boost and speed limiting.
/// The car sprite must face UP (+Y) in local space.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class CarController : MonoBehaviour
{
    [Header("Speed (world units per second)")]
    [SerializeField] private float acceleration = 28f;
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private float reverseAcceleration = 14f;
    [SerializeField] private float maxReverseSpeed = 7f;
    [SerializeField] private float brakePower = 40f;

    [Header("Steering")]
    [SerializeField] private float steerSpeed = 140f;       // degrees per second at full steering speed
    [SerializeField] private float steerFullSpeed = 6f;     // below this speed steering is reduced

    [Header("Grip (0 = ice, 1 = rails)")]
    [SerializeField] private float lateralGrip = 0.92f;
    [SerializeField] private float brakingGrip = 0.4f;      // lower grip while braking => small drift

    [Header("Nitro")]
    [SerializeField] private float nitroAccelerationMultiplier = 1.7f;
    [SerializeField] private float nitroSpeedMultiplier = 1.5f;

    [Header("HUD")]
    [SerializeField] private float speedDisplayFactor = 9f; // converts units/s to a km/h style number

    /// <summary>Set to false during the countdown and after the race ends.</summary>
    public bool ControlEnabled { get; set; } = true;

    public float SpeedKmh => body != null ? body.linearVelocity.magnitude * speedDisplayFactor : 0f;
    public float Speed01 => body != null ? Mathf.Clamp01(body.linearVelocity.magnitude / maxSpeed) : 0f;
    public bool IsBoosting => nitro != null && nitro.IsBoosting;

    private Rigidbody2D body;
    private NitroController nitro;
    private AudioManager audioManager;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        nitro = GetComponent<NitroController>();
        body.gravityScale = 0f; // top-down game: no gravity
    }

    private void Start()
    {
        audioManager = AudioManager.Instance;
        audioManager.StartEngine();
    }

    private void OnDestroy()
    {
        AudioManager.StopEngineIfExists();
    }

    private void FixedUpdate()
    {
        float throttle = 0f, steer = 0f;
        bool brake = false, wantsNitro = false;

        if (ControlEnabled)
        {
            throttle = GameInput.Throttle;
            steer = GameInput.Steer;
            brake = GameInput.Brake;
            wantsNitro = GameInput.Nitro && throttle > 0f;
        }

        bool boosting = nitro != null && nitro.UpdateBoost(wantsNitro, Time.fixedDeltaTime);
        float dt = Time.fixedDeltaTime;

        Vector2 forward = transform.up;
        Vector2 velocity = body.linearVelocity;
        float forwardSpeed = Vector2.Dot(velocity, forward);

        float speedLimit = maxSpeed * (boosting ? nitroSpeedMultiplier : 1f);
        float accel = acceleration * (boosting ? nitroAccelerationMultiplier : 1f);

        // --- Throttle / reverse ---
        if (throttle > 0f)
        {
            if (forwardSpeed < speedLimit) body.AddForce(forward * (throttle * accel));
        }
        else if (throttle < 0f)
        {
            if (forwardSpeed > 0.5f) velocity = Vector2.MoveTowards(velocity, Vector2.zero, brakePower * 0.6f * dt); // brake while rolling forward
            else if (forwardSpeed > -maxReverseSpeed) body.AddForce(forward * (throttle * reverseAcceleration));
        }

        // --- Handbrake ---
        if (brake) velocity = Vector2.MoveTowards(velocity, Vector2.zero, brakePower * dt);

        // --- Lateral grip: remove sideways velocity (less when braking so the car can slide) ---
        Vector2 right = transform.right;
        float lateral = Vector2.Dot(velocity, right);
        velocity -= right * (lateral * Mathf.Clamp01(brake ? brakingGrip : lateralGrip));

        // --- Soft speed limit (gradually slows down after nitro ends) ---
        if (velocity.sqrMagnitude > speedLimit * speedLimit)
            velocity = Vector2.MoveTowards(velocity, velocity.normalized * speedLimit, 30f * dt);

        body.linearVelocity = velocity;

        // --- Steering (reduced at low speed, inverted when reversing) ---
        float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / steerFullSpeed);
        float direction = forwardSpeed >= -0.1f ? 1f : -1f;
        body.angularVelocity = -steer * steerSpeed * speedFactor * direction;

        if (audioManager != null) audioManager.SetEngine(Speed01, boosting);
    }
}
