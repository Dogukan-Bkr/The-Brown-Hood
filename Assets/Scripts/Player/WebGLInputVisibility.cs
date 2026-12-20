#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;

// Lives on the existing vendor object, including when no player or gameplay canvas exists.
internal sealed class WebGLInputVisibility : MonoBehaviour
{
    [DllImport("__Internal", EntryPoint = "TBH_GameplayCanvas")]
    internal static extern int GameplayCanvas(int active);

    [DllImport("__Internal", EntryPoint = "TBH_StartVisibilityWatch")]
    internal static extern int Connect();

    [DllImport("__Internal", EntryPoint = "TBH_ConsumeHidden")]
    internal static extern int ConsumeHidden();

    [DllImport("__Internal", EntryPoint = "TBH_StopVisibilityWatch")]
    private static extern void Stop();

    [Preserve]
    private void OnPageHidden(string value) => HostLifecycle.SetHidden(value == "true");

    [Preserve]
    private void OnRewardUncertain(string _) => PlaygamaRewardedAdProvider.Uncertain();

    private void Update() => PlaygamaRewardedAdProvider.Tick(Time.realtimeSinceStartupAsDouble);

    private void OnDestroy()
    {
        Stop();
        WebPlatform.Shutdown();
    }
}
#endif
