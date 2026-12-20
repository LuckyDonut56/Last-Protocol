using UnityEngine;

// Optional local diagnostics for a Windows launch with -frameStats.
public sealed class FrameStats : MonoBehaviour
{
    int frames;
    float elapsed, longest;
    void Update()
    {
        if (SceneFade.Waking || Time.timeScale == 0 || !Application.isFocused)
        {
            frames = 0;
            elapsed = longest = 0;
            return;
        }
        frames++;
        elapsed += Time.unscaledDeltaTime;
        longest = Mathf.Max(longest, Time.unscaledDeltaTime);
        if (elapsed < 5f) return;
        Debug.Log($"FPS {frames/elapsed:F1}, worst frame {longest*1000:F1} ms, {Screen.width}x{Screen.height}, quality {Preferences.Detail}");
        frames = 0;
        elapsed = longest = 0;
    }
}
