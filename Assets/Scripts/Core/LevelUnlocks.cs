using UnityEngine;

namespace Core
{
    public static class LevelUnlocks
    {
        public const string SecretWord = "LIGHTFOOT";
        private const string UnlockAllKey = "Lightfooted.UnlockAll.v1";

        public static bool AllUnlocked => PlayerPrefs.GetInt(UnlockAllKey, 0) == 1;

        public static int TotalFound =>
            ServiceRegistry.TryGet(out IChallengeCoinService coins) ? coins.TotalFound : 0;

        public static int Required(string scenePath)
        {
            if (!ServiceRegistry.TryGet(out IGameService game) || game.Levels == null) return 0;
            foreach (var level in game.Levels.Levels)
                if (level.ScenePath == scenePath) return level.CoinsToUnlock;
            return 0;
        }

        public static int Missing(string scenePath) =>
            AllUnlocked ? 0 : Mathf.Max(0, Required(scenePath) - TotalFound);

        public static bool IsUnlocked(string scenePath) => Missing(scenePath) == 0;

        public static void UnlockAll()
        {
            PlayerPrefs.SetInt(UnlockAllKey, 1);
            PlayerPrefs.Save();
        }
    }
}
