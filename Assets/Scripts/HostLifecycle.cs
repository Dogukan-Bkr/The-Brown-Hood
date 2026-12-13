using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only the web player starts a session. Tests can exercise the same policy without an SDK.
internal static class HostLifecycle
{
    [Flags]
    private enum Reason { Host = 1, Hidden = 2, Menu = 4, Presentation = 8 }

    private static Reason reasons;
    private static float previousScale;
    private static bool audioAllowed;
    private static bool listenerHeld;
    private static bool previousListenerPause;

    internal static bool Active { get; private set; }
    internal static bool Paused => reasons != 0;
    internal static bool ExternalPause => (reasons & ~Reason.Menu) != 0;

    internal static void Begin(bool hostPaused, bool hidden, bool enabled)
    {
        if (Active) return;
        Active = true;
        audioAllowed = enabled;
        SceneManager.activeSceneChanged += OnSceneChanged;
        SetHostPaused(hostPaused);
        SetHidden(hidden);
        ApplyAudio();
    }

    internal static void SetHostPaused(bool paused) => Set(Reason.Host, paused);
    internal static void SetHidden(bool hidden) => Set(Reason.Hidden, hidden);
    internal static void SetPresentation(bool showing) => Set(Reason.Presentation, showing);

    internal static void SetMenu(bool open)
    {
        if (Active) Set(Reason.Menu, open);
        else Time.timeScale = open ? 0f : 1f; // Existing native and Editor behaviour.
    }

    private static void OnSceneChanged(Scene previous, Scene next) => Set(Reason.Menu, false);

    private static void Set(Reason reason, bool on)
    {
        if (!Active) return;
        bool wasPaused = Paused;
        reasons = on ? reasons | reason : reasons & ~reason;
        if (Paused == wasPaused) return;

        if (Paused) previousScale = Time.timeScale;
        Time.timeScale = Paused ? 0f : previousScale;
        var player = PlayerMovementController.instance;
        if (player != null) player.OnPauseBoundary();
        ApplyAudio();
    }

    internal static void SetAudioEnabled(bool enabled)
    {
        if (!Active || audioAllowed == enabled) return;
        audioAllowed = enabled;
        ApplyAudio();
    }

    private static void ApplyAudio()
    {
        // The user's mixer levels and source playback positions belong to AudioManager.
        bool hold = Paused || !audioAllowed;
        if (hold == listenerHeld) return;
        if (hold) previousListenerPause = AudioListener.pause;
        AudioListener.pause = hold || previousListenerPause;
        listenerHeld = hold;
    }

    internal static void End()
    {
        if (!Active) return;
        SceneManager.activeSceneChanged -= OnSceneChanged;
        if (Paused) Time.timeScale = previousScale;
        reasons = 0;
        audioAllowed = true;
        ApplyAudio();
        Active = false;
    }
}
