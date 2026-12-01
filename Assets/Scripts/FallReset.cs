using UnityEngine;

public sealed class FallReset : MonoBehaviour
{
    [Tooltip("Moved back to where it started when it falls too far. Defaults to the object tagged Player.")]
    [SerializeField] Rigidbody2D player;

    [Tooltip("How far below its start the player can fall before being moved back.")]
    [SerializeField, Min(0.5f)] float fallDistance = 10f;

    Vector2 start;

    void Start()
    {
        if (player == null)
        {
            var found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.GetComponent<Rigidbody2D>();
        }
        if (player == null)
        {
            Debug.LogWarning($"{name}: FallReset found no player.", this);
            enabled = false;
            return;
        }
        start = player.position;
    }

    void FixedUpdate()
    {
        if (player.position.y > start.y - fallDistance) return;
        player.position = start;
        player.linearVelocity = Vector2.zero;
    }
}
