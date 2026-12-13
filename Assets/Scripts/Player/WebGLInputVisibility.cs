#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

// Browser visibility can change without Unity receiving a focus callback.
internal static class WebGLInputVisibility
{
    [DllImport("__Internal", EntryPoint = "TBH_GameplayCanvas")]
    internal static extern int GameplayCanvas(int active);

    [DllImport("__Internal", EntryPoint = "TBH_StartVisibilityWatch")]
    internal static extern void Start();

    [DllImport("__Internal", EntryPoint = "TBH_ConsumeHidden")]
    internal static extern int ConsumeHidden();

    [DllImport("__Internal", EntryPoint = "TBH_StopVisibilityWatch")]
    internal static extern void Stop();
}
#endif
