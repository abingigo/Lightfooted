using System;
using UnityEngine;
using UnityEngine.Events;

namespace Collectables
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))] // please set to is_trigger
    public sealed class Collectable : MonoBehaviour
    {
        [SerializeField] private CollectDefinition definition;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Runs after this is collected, e.g. to play a sound.")]
        [SerializeField] private UnityEvent onCollected = new();
        
        private Sprite defaultSprite;
        private SpriteRenderer[] tinted;
        private Color[] baseColors;
        private bool collected;
        private bool pooled;
        
        public CollectDefinition Definition => definition;
        public bool IsCollected => collected;

        /// True when this comes back by itself after being collected (see CollectDefinition.RespawnDelay).
        public bool Respawns => !pooled && definition != null && definition.RespawnDelay > 0f;
        public event Action<Collectable> Collected;

        private void Reset() => spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        private void OnEnable() => collected = false;
        private void Start() => ApplyVisuals();
        private void Awake()
        {
            if (spriteRenderer != null) defaultSprite = spriteRenderer.sprite;
        }
        public void Initialize(CollectDefinition newDefinition)
        {
            definition = newDefinition;
            pooled = true;
            ApplyVisuals();
        }
        private void ApplyVisuals()
        {
            if (tinted == null)
            {
                tinted = GetComponentsInChildren<SpriteRenderer>(true);
                baseColors = System.Array.ConvertAll(tinted, r => r.color);
            }
            var tint = definition != null ? definition.Tint : Color.white;
            for (int i = 0; i < tinted.Length; i++) tinted[i].color = baseColors[i] * tint;
            if (spriteRenderer == null) return;
            var sprite = definition != null ? definition.Sprite : null;
            spriteRenderer.sprite = sprite != null ? sprite : defaultSprite;
        }
        private System.Collections.IEnumerator RespawnAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (this != null) gameObject.SetActive(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || definition == null) return;

            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out Collector collector)) return;
            if (!definition.TryApply(collector, this)) return;

            collected = true;
            gameObject.SetActive(false); 
            // This object is now inactive and can't run the timer itself, so the collector runs it.
            if (Respawns) collector.StartCoroutine(RespawnAfter(definition.RespawnDelay));
            collector.NotifyCollected(definition, this);
            Collected?.Invoke(this);
            onCollected.Invoke();
        }
    }
}
