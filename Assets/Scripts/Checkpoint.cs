using Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Checkpoint : MonoBehaviour
{
    [Tooltip("Light tinted while this is the active checkpoint. Found on this object if left empty.")]
    [SerializeField] Light2D glow;

    [Tooltip("Glow colour while this is the active checkpoint.")]
    [SerializeField] Color activeColor = new Color(0.45f, 1f, 0.6f, 1f);
    [SerializeField] Sprite flagdown;
    [SerializeField] AudioClip checkpointSound;
    AudioSource checkpointAudio;
    Sprite flagup;
    SpriteRenderer flagRenderer;
    Collider2D trigger;
    Color idleColor;
    IGameService game;

    // Checkpoints already used this run. Each saves only once, and a used one can't be touched again,
    // so the player stays on the newest. Static so it survives the scene reload a retry does.
    static readonly System.Collections.Generic.HashSet<Vector3> used = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetUsed() => used.Clear();

    void Awake()
    {
        checkpointAudio = GetComponent<AudioSource>();
        
        trigger = GetComponent<Collider2D>();
        flagRenderer = GetComponent<SpriteRenderer>();
        flagup = flagRenderer.sprite;
        if (glow == null) glow = GetComponentInChildren<Light2D>();
        if (glow != null) idleColor = glow.color;
    }

    void OnEnable()
    {
        if (ServiceRegistry.TryGet(out game)) game.CheckpointChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (game != null) game.CheckpointChanged -= Refresh;
        game = null;
    }

    bool IsActive =>
        game != null && game.HasCheckpointFor(gameObject.scene.path) &&
        (game.CheckpointPosition - transform.position).sqrMagnitude < 0.0001f;

    void Refresh()
    {
        // No saved checkpoint for this level means the run started over (new level, restart, finish).
        if (game != null && !game.HasCheckpointFor(gameObject.scene.path)) used.Clear();

        bool active = IsActive;
        if (flagdown != null)
        {
            if (active)
            {
            flagRenderer.sprite = flagdown;
            }
            else
            {
                flagRenderer.sprite = flagup;
            }
        }
        if (trigger != null) trigger.enabled = !used.Contains(transform.position);
        if (glow != null) glow.color = active ? activeColor : idleColor;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var body = other.attachedRigidbody != null ? other.attachedRigidbody : other.GetComponentInParent<Rigidbody2D>();
        if (body == null || !body.CompareTag("Player")) return;
        if (game == null || used.Contains(transform.position)) return;
        used.Add(transform.position);
        if (!game.ReportCheckpoint(transform.position))
            {
               
                used.Remove(transform.position);
            }
            else
            {
                checkpointAudio.PlayOneShot(checkpointSound);
            }
    }
}
