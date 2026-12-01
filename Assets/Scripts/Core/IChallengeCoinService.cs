using System;

namespace Core
{
    public interface IChallengeCoinService : IService
    {
        int CoinsInLevel { get; }
        int CollectedInLevel { get; }
        int FoundIn(string scenePath);
        int TotalFound { get; }
        event Action ProgressChanged;
    }
}
