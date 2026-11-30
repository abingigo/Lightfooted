using Core;
using UnityEngine;

namespace Collectables
{
    [RequireComponent(typeof(Collectable))]
    public sealed class CollectableState : CheckpointState
    {
        private const string Collected = "collected";

        // A collectable that respawns is saved as present, so it is back after a checkpoint retry.
        public override string Capture()
        {
            var collectable = GetComponent<Collectable>();
            return collectable.IsCollected && !collectable.Respawns ? Collected : string.Empty;
        }

        public override void Restore(string data)
        {
            if (data == Collected) RestoreConsumed();
        }

        public override void RestoreConsumed() => gameObject.SetActive(false);
    }
}
