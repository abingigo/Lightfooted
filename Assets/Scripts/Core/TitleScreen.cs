using UnityEngine;

namespace Core
{
    /// On at boot: the menu scene shows the title and lets the player move. Off once Play is pressed, for the rest of the session.
    public static class TitleScreen
    {
        public static bool Showing { get; private set; } = true;

        public static void Dismiss() => Showing = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Showing = true;
    }
}
