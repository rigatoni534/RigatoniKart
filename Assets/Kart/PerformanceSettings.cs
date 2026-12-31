using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// The frame rate modes. 60 is the default and suits laptops with built-in graphics.
// 30 spends the extra time on better graphics; 120 drops effects to go faster.
public static class PerformanceSettings
{
    public static readonly int[] Modes = { 30, 60, 120 };

    const string Setting = "FrameRate";

    public static int FrameRate { get; private set; } = 60;
    public static bool BestGraphics => FrameRate == 30;
    public static bool LightEffects => FrameRate == 120;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        int saved = PlayerPrefs.GetInt(Setting, 60);
        FrameRate = Array.IndexOf(Modes, saved) >= 0 ? saved : 60;
        ApplyQuality();
    }

    public static void Set(int frameRate)
    {
        FrameRate = frameRate;
        PlayerPrefs.SetInt(Setting, frameRate);
        PlayerPrefs.Save();
        ApplyQuality();
        ApplyToScene();
    }

    static void SceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene();

    static void ApplyQuality()
    {
        int level = Array.IndexOf(QualitySettings.names, BestGraphics ? "High Fidelity" : "Performant");
        if (level >= 0)
        {
            QualitySettings.SetQualityLevel(level, true);
        }

        // Unity ignores the frame rate limit while vSync is on.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRate;
    }

    static void ApplyToScene()
    {
        foreach (Camera camera in UnityEngine.Object.FindObjectsOfType<Camera>())
        {
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = !LightEffects;
        }
        foreach (EyeCandy effect in UnityEngine.Object.FindObjectsOfType<EyeCandy>(true))
        {
            effect.gameObject.SetActive(!LightEffects);
        }
    }
}
