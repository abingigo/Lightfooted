using UnityEngine;

namespace Collectables
{
    public abstract class CollectDefinition : ScriptableObject
    {
        [SerializeField] private Collectable prefabOverride;
        [SerializeField] private Sprite sprite;

        [Tooltip("Multiplied into every sprite on the collectable. White keeps the prefab's colours.")]
        [SerializeField] private Color tint = Color.white;

        [Tooltip("Shown in a popup where this is collected. Empty = no popup.")]
        [SerializeField] private string pickupMessage;

        public Collectable PrefabOverride => prefabOverride;
        public Sprite Sprite => sprite;
        public Color Tint => tint;
        public string PickupText => pickupMessage;
        
        /// Seconds after pickup before a collectable placed in the scene comes back. 0 or less = never.
        /// Collectables made by a CollectableSpawner ignore this and use the spawner's own respawn.
        public virtual float RespawnDelay => 0f;

        public abstract bool TryApply(Collector collector);

        public virtual bool TryApply(Collector collector, Collectable source) => TryApply(collector);
    }
}
