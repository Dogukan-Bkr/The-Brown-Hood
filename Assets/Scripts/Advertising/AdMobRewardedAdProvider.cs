#if UNITY_ANDROID || (UNITY_EDITOR && BROWN_HOOD_OFFLINE_ADS)
using System;
using System.Collections.Generic;
using System.Linq;
using GoogleMobileAds.Api;
using UnityEngine;

internal sealed class AdMobRewardedAdProvider : IRewardedAdProvider
{
    private readonly Dictionary<RewardedPlacement, Slot> slots = new();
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
                else if (adapters.Values.Any(adapter => adapter.InitializationState != AdapterState.Ready))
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
        var slot = new Slot(placement, id);
        slots.Add(placement, slot);
        slot.Load();
    }

    public bool IsReady(RewardedPlacement placement)
        => slots.TryGetValue(placement, out var slot) && slot.IsReady();

    public void Show(RewardedPlacement placement, Action<RewardedAdOutcome> notify)
    {
        if (slots.TryGetValue(placement, out var slot) && slot.IsReady())
            slot.Show(notify);
        else
            notify(RewardedAdOutcome.Unavailable);
    }

    public void Dispose()
    {
        disposed = true;
        foreach (var slot in slots.Values) slot.Dispose();
        slots.Clear();
    }

    private sealed class Slot : IDisposable
    {
        private readonly RewardedPlacement placement;
        private readonly string id;
        private RewardedAd current;
        // Keep the last closed native ad alive for mediators that confirm after closing.
        private RewardedAd lastClosed;
        private Action<RewardedAdOutcome> presentation;
        private bool currentEarned;
        private bool disposed;

        internal Slot(RewardedPlacement placement, string id)
        {
            this.placement = placement;
            this.id = id;
        }

        internal void Load()
        {
            try { RewardedAd.Load(id, new AdRequest(), OnLoaded); }
            catch (Exception error) { Debug.LogWarning($"Ad load failed for {placement} ({error.GetType().Name})."); }
        }

        private void OnLoaded(RewardedAd ad, LoadAdError error)
        {
            if (disposed || error != null || ad == null)
            {
                ad?.Destroy();
                if (!disposed) Debug.LogError($"Ad load failed for {placement}.");
                return;
            }
            current = ad;
            ad.OnAdFullScreenContentClosed += OnClosed;
            ad.OnAdFullScreenContentFailed += OnFailed;
        }

        internal bool IsReady()
        {
            try { return current != null && current.CanShowAd(); }
            catch (Exception error)
            {
                Debug.LogWarning($"Ad readiness check failed for {placement} ({error.GetType().Name}).");
                return false;
            }
        }

        internal void Show(Action<RewardedAdOutcome> notify)
        {
            bool failed = false;
            presentation = outcome =>
            {
                if (outcome == RewardedAdOutcome.Failed) failed = true;
                notify(outcome);
            };
            var shown = current;
            try
            {
                shown.Show(reward =>
                {
                    // A mediator may already have queued confirmation when its native handle is retired.
                    if (disposed || failed) return;
                    if (shown == current) currentEarned = true;
                    try { notify(RewardedAdOutcome.Earned); }
                    finally
                    {
                        if (shown == lastClosed)
                        {
                            lastClosed = null;
                            shown.Destroy();
                        }
                    }
                });
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Ad presentation failed for {placement} ({error.GetType().Name}).");
                if (current == shown) OnFailed(null);
            }
        }

        private void OnClosed()
        {
            var notify = presentation;
            var closed = Detach();
            if (currentEarned)
                closed?.Destroy();
            else
            {
                var retired = lastClosed;
                lastClosed = closed;
                retired?.Destroy();
            }
            currentEarned = false;
            try { notify?.Invoke(RewardedAdOutcome.Closed); }
            finally { if (!disposed) Load(); }
        }

        private void OnFailed(AdError error)
        {
            var notify = presentation;
            var failedAd = Detach();
            currentEarned = false;
            try { notify?.Invoke(RewardedAdOutcome.Failed); }
            finally { failedAd?.Destroy(); }
        }

        private RewardedAd Detach()
        {
            var ad = current;
            if (ad != null)
            {
                ad.OnAdFullScreenContentClosed -= OnClosed;
                ad.OnAdFullScreenContentFailed -= OnFailed;
            }
            current = null;
            presentation = null;
            return ad;
        }

        public void Dispose()
        {
            disposed = true;
            Detach()?.Destroy();
            lastClosed?.Destroy();
            lastClosed = null;
        }
    }
}
#endif
