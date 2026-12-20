using System;

internal static class RewardedAdProviders
{
    internal static IRewardedAdProvider Create()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return new AdMobRewardedAdProvider();
#elif UNITY_WEBGL && !UNITY_EDITOR
        return new PlaygamaRewardedAdProvider(new WebPlatform.RewardedBridge());
#else
        return new NullRewardedAdProvider();
#endif
    }
}

internal sealed class NullRewardedAdProvider : IRewardedAdProvider
{
    public void Initialize() { }
    public RewardedAdAvailability GetAvailability(RewardedPlacement placement) => RewardedAdAvailability.Unavailable;
    public bool IsReady(RewardedPlacement placement) => false;
    public void Show(RewardedPlacement placement, Action<RewardedAdOutcome> notify)
        => notify(RewardedAdOutcome.Unavailable);
    public void Dispose() { }
}
