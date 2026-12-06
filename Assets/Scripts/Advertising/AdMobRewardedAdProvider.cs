#if UNITY_ANDROID || (UNITY_EDITOR && BROWN_HOOD_OFFLINE_ADS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using UnityEngine;

internal sealed class AdMobRewardedAdProvider : IRewardedAdProvider
{
    private readonly Dictionary<RewardedPlacement, Slot> slots = new();
    private readonly Func<int, CancellationToken, Task> delay;
    private readonly CancellationTokenSource lifetime = new();

    // Android has one fullscreen surface across scene-owned providers.
    private static Presentation fullscreen;

    public AdMobRewardedAdProvider() : this(Task.Delay) { }
    internal AdMobRewardedAdProvider(Func<int, CancellationToken, Task> delay) => this.delay = delay;

    private bool initialized;
    private bool disposed;

    public void Initialize()
    {
        if (initialized || disposed) return;
        initialized = true;
        try
        {
            var ids = ConfigLoader.LoadConfig()?.admob?.rewarded;
            if (ids == null)
            {
                Debug.LogError("AdMob konfigürasyonu yüklenemedi!");
                return;
            }

            // In SDK 9.6 this dispatches load, presentation and reward callbacks on Unity's thread.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(status =>
            {
                if (disposed) return;
                var adapters = status?.getAdapterStatusMap();
                if (adapters == null)
                    Debug.LogError("AdMob SDK returned no initialization status.");
                else if (adapters.Values.Any(adapter => adapter == null || adapter.InitializationState != AdapterState.Ready))
                    Debug.LogError("AdMob SDK initialization failed for some adapters.");
            });

            Add(RewardedPlacement.Spear, ids.spear);
            Add(RewardedPlacement.Arrow, ids.arrow);
            Add(RewardedPlacement.Coin, ids.coin);
            Add(RewardedPlacement.Health, ids.health);
        }
        catch (Exception error)
        {
            Debug.LogError($"AdMob initialization failed ({error.GetType().Name}).");
        }
    }

    private void Add(RewardedPlacement placement, string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        var slot = new Slot(placement, id, delay, lifetime.Token);
        slots.Add(placement, slot);
        slot.Load();
    }

    public RewardedAdAvailability GetAvailability(RewardedPlacement placement)
    {
        if (disposed) return RewardedAdAvailability.Unavailable;
        if (fullscreen != null) return RewardedAdAvailability.PresentationPending;
        return slots.TryGetValue(placement, out var slot) ? slot.Availability : RewardedAdAvailability.Unavailable;
    }

    public bool IsReady(RewardedPlacement placement) => GetAvailability(placement) == RewardedAdAvailability.Ready;

    public void Show(RewardedPlacement placement, Action<RewardedAdOutcome> notify)
    {
        if (IsReady(placement)) slots[placement].Show(notify);
        else notify(RewardedAdOutcome.Unavailable);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        lifetime.Cancel();
        foreach (var slot in slots.Values) slot.Dispose();
        slots.Clear();
        lifetime.Dispose();
    }

    private static void DestroySafely(RewardedAd ad)
    {
        try { ad?.Destroy(); }
        catch (Exception error) { Debug.LogWarning($"Ad cleanup failed ({error.GetType().Name})."); }
    }

    private sealed class Slot : IDisposable
    {
        private static readonly int[] RetryMilliseconds = { 2000, 4000, 8000, 16000, 30000 };
        private readonly RewardedPlacement placement;
        private readonly string id;
        private readonly Func<int, CancellationToken, Task> delay;
        private readonly CancellationToken lifetime;
        private int retryCount;
        private RewardedAdAvailability state;
        private RewardedAd current;
        private RewardedAd lastClosed;

        internal Slot(RewardedPlacement placement, string id, Func<int, CancellationToken, Task> delay,
            CancellationToken lifetime)
        {
            this.placement = placement;
            this.id = id;
            this.delay = delay;
            this.lifetime = lifetime;
        }

        internal RewardedAdAvailability Availability
        {
            get
            {
                if (state != RewardedAdAvailability.Ready) return state;
                try { if (current.CanShowAd()) return state; }
                catch (Exception error) { Debug.LogWarning($"Ad readiness failed for {placement} ({error.GetType().Name})."); }
                var expired = current;
                current = null;
                ScheduleRetry();
                DestroySafely(expired);
                return state;
            }
        }

        internal void Load()
        {
            if (lifetime.IsCancellationRequested || state != RewardedAdAvailability.Unavailable) return;
            state = RewardedAdAvailability.Loading;
            bool completed = false;
            RewardedAd result = null;
            try
            {
                RewardedAd.Load(id, new AdRequest(), (ad, error) =>
                {
                    if (completed)
                    {
                        // A duplicated SDK callback cannot replace or destroy the adopted ad.
                        if (ad != result && ad != current && ad != lastClosed && ad != fullscreen?.Ad) DestroySafely(ad);
                        return;
                    }
                    completed = true;
                    result = ad;
                    if (lifetime.IsCancellationRequested) { DestroySafely(ad); return; }
                    if (error != null || ad == null)
                    {
                        DestroySafely(ad);
                        Debug.LogError($"Ad load failed for {placement}.");
                        if (IsInvalidRequest(error)) state = RewardedAdAvailability.Unavailable;
                        else ScheduleRetry();
                        return;
                    }
                    current = ad;
                    retryCount = 0;
                    state = RewardedAdAvailability.Ready;
                });
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Ad load failed for {placement} ({error.GetType().Name}).");
                if (!completed)
                {
                    completed = true;
                    ScheduleRetry();
                }
            }
        }

        private static bool IsInvalidRequest(LoadAdError error)
        {
            // Android AdRequest 23.6: invalid request, missing app ID, invalid ad string.
            try
            {
                return error != null && error.GetDomain() == "com.google.android.gms.ads" &&
                       error.GetCode() is 1 or 8 or 11;
            }
            catch (Exception metadataError)
            {
                Debug.LogWarning($"Ad error details unavailable ({metadataError.GetType().Name}).");
                return false;
            }
        }

        private void ScheduleRetry()
        {
            if (lifetime.IsCancellationRequested || retryCount == RetryMilliseconds.Length)
            {
                state = RewardedAdAvailability.Unavailable;
                return;
            }
            state = RewardedAdAvailability.TemporarilyUnavailable;
            _ = RetryAfter(RetryMilliseconds[retryCount++]);
        }

        private async Task RetryAfter(int milliseconds)
        {
            try
            {
                // Called on Unity's thread. The continuation returns to that context even when timeScale is zero.
                await delay(milliseconds, lifetime);
                if (lifetime.IsCancellationRequested) return;
                state = RewardedAdAvailability.Unavailable;
                Load();
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
            catch (Exception error)
            {
                state = RewardedAdAvailability.Unavailable;
                Debug.LogWarning($"Ad retry stopped for {placement} ({error.GetType().Name}).");
            }
        }

        internal void Show(Action<RewardedAdOutcome> notify)
        {
            var presentation = new Presentation(this, current, notify);
            current = null;
            state = RewardedAdAvailability.PresentationPending;
            fullscreen = presentation;
            presentation.Show();
        }

        internal bool Disposed => lifetime.IsCancellationRequested;

        internal void Finish(Presentation shown, RewardedAdOutcome outcome, Action<RewardedAdOutcome> notify,
            bool nativeEnded)
        {
            state = RewardedAdAvailability.Unavailable;
            var release = nativeEnded ? shown.Ad : null;
            if (!Disposed && outcome == RewardedAdOutcome.Closed && !shown.Earned)
            {
                release = lastClosed;
                lastClosed = shown.Ad;
            }
            try { if (!Disposed) notify?.Invoke(outcome); }
            finally
            {
                try { DestroySafely(release); }
                finally { Load(); }
            }
        }

        internal void ReleaseIfLastClosed(RewardedAd ad)
        {
            if (ad != lastClosed) return;
            lastClosed = null;
            DestroySafely(ad);
        }

        public void Dispose()
        {
            if (fullscreen?.Owner == this) fullscreen.ForgetListener();
            DestroySafely(current);
            DestroySafely(lastClosed);
            current = lastClosed = null;
            state = RewardedAdAvailability.Unavailable;
        }
    }

    // Event handlers belong to this particular SDK object. A late terminal event cannot end another show.
    private sealed class Presentation
    {
        internal readonly Slot Owner;
        internal readonly RewardedAd Ad;
        internal bool Earned { get; private set; }
        private Action<RewardedAdOutcome> notify;
        private bool failed;

        internal Presentation(Slot owner, RewardedAd ad, Action<RewardedAdOutcome> notify)
        {
            Owner = owner;
            Ad = ad;
            this.notify = notify;
        }

        internal void Show()
        {
            Ad.OnAdFullScreenContentClosed += Closed;
            Ad.OnAdFullScreenContentFailed += Failed;
            try { Ad.Show(_ => Confirm()); }
            catch (Exception error)
            {
                Debug.LogWarning($"Ad presentation failed ({error.GetType().Name}).");
                if (fullscreen != this || failed) return;
                // A throw after JNI handoff cannot prove the native screen is gone.
                failed = true;
                var listener = notify;
                ForgetListener();
                Owner.Finish(this, RewardedAdOutcome.Failed, listener, false);
            }
        }

        private void Confirm()
        {
            if (Owner.Disposed || failed) return;
            Earned = true;
            try { notify?.Invoke(RewardedAdOutcome.Earned); }
            finally { Owner.ReleaseIfLastClosed(Ad); }
        }

        internal void ForgetListener() => notify = null;
        private void Closed() => End(RewardedAdOutcome.Closed);
        private void Failed(AdError error) => End(RewardedAdOutcome.Failed);

        private void End(RewardedAdOutcome outcome)
        {
            if (fullscreen != this) return;
            fullscreen = null;
            Ad.OnAdFullScreenContentClosed -= Closed;
            Ad.OnAdFullScreenContentFailed -= Failed;
            if (failed)
            {
                // The synchronous exception already notified the shop and requested its replacement.
                DestroySafely(Ad);
                return;
            }
            failed = outcome == RewardedAdOutcome.Failed;
            var listener = notify;
            if (failed) ForgetListener();
            Owner.Finish(this, outcome, listener, true);
        }
    }
}
#endif
