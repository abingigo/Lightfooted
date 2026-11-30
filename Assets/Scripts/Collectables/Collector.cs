using System;
using UnityEngine;

namespace Collectables
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Collector : MonoBehaviour
    {
        public AudioSource coinAudio;
        public AudioClip coinSound;

        public event Action<CollectDefinition, Collectable> Collected;
        internal void NotifyCollected(CollectDefinition definition, Collectable source)
        {
            if (definition is ChallengeCoinDef)
                coinAudio.PlayOneShot(coinSound);

            Collected?.Invoke(definition, source);
        }
    }
}