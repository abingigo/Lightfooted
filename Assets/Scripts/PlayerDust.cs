using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public sealed class PlayerDust : MonoBehaviour
{
    [Tooltip("Puffs are emitted from this. Its own emission is turned off.")]
    [SerializeField] ParticleSystem dust;

    [Tooltip("Where puffs start. Defaults to the controller's ground check.")]
    [SerializeField] Transform feet;

    [Header("Running")]
    [Tooltip("Ground speed needed before running kicks up dust.")]
    [SerializeField, Min(0f)] float runSpeed = 1.5f;
    [Tooltip("Distance run between puffs.")]
    [SerializeField, Min(0.05f)] float runSpacing = 0.4f;

    [Header("Landing")]
    [Tooltip("Landings slower than this make no dust.")]
    [SerializeField, Min(0f)] float landMinSpeed = 4f;
    [SerializeField, Min(0f)] float puffsPerLandSpeed = 0.6f;
    [SerializeField, Min(1)] int maxLandPuffs = 14;

    [Header("Jump")]
    [SerializeField, Min(0)] int jumpPuffs = 4;

    [Header("Puffs")]
    [SerializeField, Min(0f)] float puffSpeed = 1.5f;

    PlayerController controller;
    Rigidbody2D body;
    bool wasGrounded = true;
    Vector2 lastVelocity;
    float travelled;

    void Reset()
    {
        dust = GetComponentInChildren<ParticleSystem>();
        var c = GetComponent<PlayerController>();
        if (c != null) feet = c.groundCheck;
    }

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        if (feet == null) feet = controller.groundCheck;
        if (dust == null) return;
        var main = dust.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = dust.emission;
        emission.enabled = false;
    }

    void Update()
    {
        if (dust == null || feet == null) return;
        bool grounded = controller.IsGrounded;
        Vector2 up = Physics2D.gravity.y * body.gravityScale <= 0f ? Vector2.up : Vector2.down;
        Vector2 velocity = body.linearVelocity;

        if (grounded && !wasGrounded)
        {
            float impact = -Vector2.Dot(lastVelocity, up);
            if (impact >= landMinSpeed)
                Burst(Mathf.Min(maxLandPuffs, Mathf.CeilToInt(impact * puffsPerLandSpeed)), up);
            travelled = 0f;
        }
        else if (!grounded && wasGrounded && Vector2.Dot(velocity, up) > 0.1f)
        {
            Burst(jumpPuffs, up);
        }
        else if (grounded && Mathf.Abs(velocity.x) >= runSpeed)
        {
            travelled += Mathf.Abs(velocity.x) * Time.deltaTime;
            for (; travelled >= runSpacing; travelled -= runSpacing)
                Puff(new Vector2(-Mathf.Sign(velocity.x) * 0.5f, 0f) * puffSpeed + up * (Random.Range(0.1f, 0.4f) * puffSpeed));
        }

        wasGrounded = grounded;
        lastVelocity = velocity;
    }

    void Burst(int count, Vector2 up)
    {
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Puff(new Vector2(side * Random.Range(0.4f, 1f), 0f) * puffSpeed + up * (Random.Range(0f, 0.4f) * puffSpeed));
        }
    }

    void Puff(Vector2 velocity)
    {
        var puff = new ParticleSystem.EmitParams
        {
            position = feet.position,
            velocity = velocity,
            applyShapeToPosition = false
        };
        dust.Emit(puff, 1);
    }
}
