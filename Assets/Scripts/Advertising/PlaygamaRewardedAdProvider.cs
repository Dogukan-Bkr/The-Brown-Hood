#if UNITY_WEBGL || UNITY_EDITOR
using System;
using UnityEngine;

// A bridge instance owns one subscription. Only the player implementation references the SDK.
internal interface IPlaygamaRewardedBridge
{
    bool CanRequest { get; }
    void Show(string placement, Action<string, string> onState);
    void Detach();
}

internal sealed class PlaygamaRewardedAdProvider : IRewardedAdProvider
{
    // Fullscreen ownership outlives the shop. The SDK exposes global events, not ad handles.
    private static Presentation current;
    private static double nextRequest;
    private static bool disabled;
    private readonly IPlaygamaRewardedBridge bridge;
    private bool initialized, disposed;

    internal PlaygamaRewardedAdProvider(IPlaygamaRewardedBridge bridge) => this.bridge = bridge;

    public void Initialize() => initialized = !disposed;

    private static string Id(RewardedPlacement placement) => placement switch
    {
        RewardedPlacement.Coin => "coin",
        RewardedPlacement.Arrow => "arrow",
        RewardedPlacement.Spear => "spear",
        RewardedPlacement.Health => "health",
        _ => null
    };

    public RewardedAdAvailability GetAvailability(RewardedPlacement placement)
    {
        if (!initialized || disposed || disabled || !HostLifecycle.Active || Id(placement) == null)
            return RewardedAdAvailability.Unavailable;
        if (current != null) return RewardedAdAvailability.PresentationPending;
        if (HostLifecycle.ExternalPause || Time.realtimeSinceStartupAsDouble < nextRequest)
            return RewardedAdAvailability.TemporarilyUnavailable;
        try
        {
            return bridge.CanRequest ? RewardedAdAvailability.Ready : RewardedAdAvailability.Unavailable;
        }
        catch (Exception error)
        {
            Disable(error);
            return RewardedAdAvailability.Unavailable;
        }
    }

    public bool IsReady(RewardedPlacement placement) => GetAvailability(placement) == RewardedAdAvailability.Ready;

    public void Show(RewardedPlacement placement, Action<RewardedAdOutcome> notify)
    {
        if (!IsReady(placement))
        {
            notify?.Invoke(RewardedAdOutcome.Unavailable);
            return;
        }

        var offer = new Presentation(this, Id(placement), notify);
        current = offer;
        HostLifecycle.SetPresentation(true);
        try { bridge.Show(offer.Id, offer.OnState); }
        catch (Exception error)
        {
            if (current != offer) return;
            Debug.LogWarning($"Rewarded request threw ({error.GetType().Name}).");
            // Bridge 2.5.3 emits Loading synchronously before entering the native platform.
            if (!offer.Loading) offer.Finish(true);
            else offer.Abandon();
        }
    }

    public void Dispose()
    {
        disposed = true;
        // The UI already terminated its transaction. Still listen for actual dismissal.
        if (current?.Owner == this) current.ForgetReceiver();
    }

    internal static void Tick(double now)
    {
        if (current != null && now >= current.Deadline) current.Abandon();
    }

    internal static void Uncertain() => current?.Abandon();

    internal static void Shutdown()
    {
        current?.ForgetReceiver();
        current?.Finish(true);
        nextRequest = 0;
        disabled = false;
    }

    private static void Disable(Exception error)
    {
        disabled = true;
        Debug.LogWarning($"Rewarded bridge disabled ({error.GetType().Name}).");
    }

    private sealed class Presentation
    {
        internal readonly PlaygamaRewardedAdProvider Owner;
        internal readonly string Id;
        internal readonly double Deadline = Time.realtimeSinceStartupAsDouble + 120;
        internal bool Loading { get; private set; }
        private bool opened, rewarded, abandoned, finishing;
        private Action<RewardedAdOutcome> receiver;

        internal Presentation(PlaygamaRewardedAdProvider owner, string id, Action<RewardedAdOutcome> notify)
        {
            Owner = owner;
            Id = id;
            receiver = notify;
        }

        internal void ForgetReceiver() => receiver = null;

        internal void OnState(string state, string placement)
        {
            if (current != this || finishing) return;
            if (placement != Id) { Abandon(); return; }
            if (Time.realtimeSinceStartupAsDouble >= Deadline) Abandon();
            switch (state)
            {
                case "Loading" when !opened: Loading = true; break;
                case "Opened" when Loading: opened = true; break;
                case "Rewarded" when opened: rewarded = true; break;
                case "Closed" when Loading: Finish(false); break;
                case "Failed": Finish(true); break;
                default: Abandon(); break;
            }
        }

        internal void Abandon()
        {
            if (abandoned || finishing || current != this) return;
            abandoned = true;
            var notify = receiver;
            receiver = null;
            Debug.LogWarning("Rewarded result uncertain. Waiting for dismissal.");
            notify?.Invoke(RewardedAdOutcome.Failed);
        }

        internal void Finish(bool failed)
        {
            if (finishing || current != this) return;
            finishing = true;
            // Never retry automatically. Allow the SDK to finish dispatching before reuse.
            nextRequest = Time.realtimeSinceStartupAsDouble + (failed ? 5 : 1);
            try { Owner.bridge.Detach(); }
            catch (Exception error) { Disable(error); }
            try
            {
                // A confirmed reward is provisional until close. A failure always vetoes it.
                if (!failed && rewarded && !abandoned) receiver?.Invoke(RewardedAdOutcome.Earned);
            }
            finally
            {
                var notify = receiver;
                receiver = null;
                current = null;
                HostLifecycle.SetPresentation(false);
                notify?.Invoke(failed ? RewardedAdOutcome.Failed : RewardedAdOutcome.Closed);
            }
        }
    }
}
#endif
