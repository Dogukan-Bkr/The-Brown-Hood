using System;

public enum RewardedPlacement { Health, Spear, Arrow, Coin }

public enum RewardedAdOutcome { Earned, Closed, Failed, Unavailable }

public enum RewardedAdAvailability { Unavailable, Loading, Ready, TemporarilyUnavailable, PresentationPending }

public interface IRewardedAdProvider : IDisposable
{
    // Starts loading the configured placements. The UI owns one provider per lifetime.
    void Initialize();
    RewardedAdAvailability GetAvailability(RewardedPlacement placement);
    bool IsReady(RewardedPlacement placement);

    // A presentation can produce both Earned and Closed, in either order.
    void Show(RewardedPlacement placement, Action<RewardedAdOutcome> notify);
}
