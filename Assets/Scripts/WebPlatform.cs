#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Playgama;
using Playgama.Modules.Advertisement;
using Playgama.Modules.Platform;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The template initializes Bridge before loading Unity. This callback runs once per player,
// not once per level. The menu owns the short-lived readiness coroutine.
internal static class WebPlatform
{
    internal static string PlatformId { get; private set; } = "unknown";
    internal static string DeviceType { get; private set; } = "unknown";
    internal static string Language { get; private set; } = "en";
    internal static bool ExternalLinksAllowed { get; private set; }

    private static PlatformModule subscribed;

    [DllImport("__Internal")]
    private static extern int TBH_HasRewardBindings();

    internal sealed class RewardedBridge : IPlaygamaRewardedBridge
    {
        private System.Action<RewardedState> listener;
        private AdvertisementModule module;

        public bool CanRequest => subscribed != null && TBH_HasRewardBindings() != 0 &&
            Bridge.advertisement.isRewardedSupported;

        public void Show(string placement, System.Action<string, string> onState)
        {
            var source = module = Bridge.advertisement;
            listener = state => onState(state.ToString(), source.rewardedPlacement);
            source.rewardedStateChanged += listener;
            source.ShowRewarded(placement);
        }

        public void Detach()
        {
            if (module != null) module.rewardedStateChanged -= listener;
            module = null;
            listener = null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Connect()
    {
        if (subscribed != null) return;
        subscribed = Bridge.platform;
        subscribed.pauseStateChanged += HostLifecycle.SetHostPaused;
        subscribed.audioStateChanged += HostLifecycle.SetAudioEnabled;
        subscribed.gameObject.AddComponent<WebGLInputVisibility>();
        // Capture the page state before scene Awake and playOnAwake, even without a menu.
        int initial = WebGLInputVisibility.Connect();
        HostLifecycle.Begin((initial & 1) != 0, (initial & 2) != 0, subscribed.isAudioEnabled);
    }

    internal static void Shutdown()
    {
        if (subscribed != null)
        {
            subscribed.pauseStateChanged -= HostLifecycle.SetHostPaused;
            subscribed.audioStateChanged -= HostLifecycle.SetAudioEnabled;
        }
        PlaygamaRewardedAdProvider.Shutdown();
        subscribed = null;
        HostLifecycle.End();
    }

    [DllImport("__Internal")]
    private static extern int TBH_CanNotifyPlatform();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnFirstScene()
    {
        var menu = Object.FindAnyObjectByType<MenuController>();
        if (menu != null && menu.gameObject.scene.name == "MainMenu" && menu.menuPanel != null)
            menu.StartCoroutine(WaitForMenu(menu));
    }

    private static IEnumerator WaitForMenu(MenuController menu)
    {
        // Wait for a rendered frame and the actual StartGame binding, not just sceneLoaded.
        var frame = new WaitForEndOfFrame();
        var hits = new List<RaycastResult>();
        var buttons = menu.menuPanel.GetComponentsInChildren<Button>(true);
        var start = System.Array.Find(buttons, HasStartAction);
        if (start == null)
        {
            Debug.LogError("Cannot report game readiness without the StartGame button.");
            yield break;
        }

        while (start != null)
        {
            yield return frame;
            var events = EventSystem.current;
            if (start == null || !start.isActiveAndEnabled || !start.IsInteractable() ||
                events == null || !events.isActiveAndEnabled || events.currentInputModule == null ||
                !events.currentInputModule.isActiveAndEnabled || TBH_CanNotifyPlatform() == 0) continue;

            var rect = (RectTransform)start.transform;
            var canvas = start.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            events.RaycastAll(new PointerEventData(events) { position = point }, hits);
            if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Button>() != start) continue;

            var platform = Bridge.platform;
            PlatformId = platform.id;
            DeviceType = Bridge.device.type.ToString();
            Language = platform.language;
            ExternalLinksAllowed = platform.isExternalLinksAllowed;
            platform.SendMessage(PlatformMessage.GameReady);
            yield break;
        }
    }

    private static bool HasStartAction(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            if (button.onClick.GetPersistentTarget(i) is MenuController &&
                button.onClick.GetPersistentMethodName(i) == nameof(MenuController.StartGame)) return true;
        return false;
    }
}
#endif
