using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Preferences
{
    public static float Master => PlayerPrefs.GetFloat("Master", .85f);
    public static float Effects => PlayerPrefs.GetFloat("Effects", .85f);
    public static float Sensitivity => PlayerPrefs.GetFloat("Sensitivity", 1f);
    public static int Detail => Mathf.Clamp(PlayerPrefs.GetInt("Detail",1),0,2);
    public static readonly int[] Limits = {30,60,120,-1};
    public static int Limit => Mathf.Clamp(PlayerPrefs.GetInt("Limit",3),0,3);
    public static float Level => Master * (SceneManager.GetActiveScene().name == "SampleScene" ? Effects : 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
        if (!Application.isEditor && PlayerPrefs.HasKey("Fullscreen"))
            Screen.fullScreen = PlayerPrefs.GetInt("Fullscreen") == 1;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Limits[Limit];
        ApplyGraphics();
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        AudioListener.volume = scene.name == "SampleScene" ? 0 : Level;
        if (scene.name == "SampleScene" &&
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-frameStats") >= 0)
            new GameObject("Frame statistics").AddComponent<FrameStats>();
    }

    static UniversalRenderPipelineAsset original, runtime;
    public static void ApplyGraphics()
    {
        if (!original) original = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!original) return;
        if (!runtime) runtime = Object.Instantiate(original);
        runtime.renderScale = Detail == 0 ? .78f : 1f;
        runtime.shadowDistance = Detail == 0 ? 10 : Detail == 1 ? 18 : 26;
        runtime.additionalLightsShadowmapResolution = Detail == 0 ? 1024 : Detail == 1 ? 2048 : 4096;
        QualitySettings.renderPipeline = runtime;
    }
}
