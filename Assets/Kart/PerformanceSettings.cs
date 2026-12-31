using UnityEngine;

// Keeps the game light enough for laptops with built-in graphics.
public static class PerformanceSettings
{
    const string QualityLevel = "Performant";
    const int FrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        int level = System.Array.IndexOf(QualitySettings.names, QualityLevel);
        if (level >= 0)
        {
            QualitySettings.SetQualityLevel(level, true);
        }

        // Unity ignores the frame rate limit while vSync is on.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRate;
    }
}
