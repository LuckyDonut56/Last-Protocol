using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public sealed class SceneFade : MonoBehaviour
{
    public static bool Waking { get; private set; }
    Image curtain;
    Volume focus;
    VolumeProfile profile;
    Canvas hud;

    void Awake()
    {
        Waking = true;
        AudioListener.volume = 0;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        curtain = DeckUI.ScreenPanel(transform,UITheme.Main.background).GetComponent<Image>();
        if (Preferences.Detail != 0)
        {
            focus = gameObject.AddComponent<Volume>();
            focus.priority = 100;
            focus.isGlobal = true;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            focus.sharedProfile = profile;
            var blur = profile.Add<DepthOfField>(true);
            blur.mode.Override(DepthOfFieldMode.Gaussian);
            blur.gaussianStart.Override(.1f);
            blur.gaussianEnd.Override(1);
            blur.gaussianMaxRadius.Override(1.45f);
        }
    }

    IEnumerator Start()
    {
        hud = FindAnyObjectByType<HotbarUI>()?.GetComponentInParent<Canvas>();
        if (hud) hud.enabled = false;
        DeckUI.Label(transform,"[ ПРОБЕЛ ]  ПРОПУСТИТЬ",0,-Screen.height*.39f,Screen.width*.36f,Screen.height*.06f,
            Mathf.Max(14,Screen.height*.018f),DeckUI.Paper);
        var breath = gameObject.AddComponent<AudioSource>();
        breath.clip = Resources.Load<AudioClip>("Deck/Breath");
        breath.volume = .45f;
        breath.Play();
        for (float t=0; t<3.65f; t+=Mathf.Min(.05f,Time.unscaledDeltaTime))
        {
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true) break;
            float amount = Mathf.SmoothStep(0,1,t/3.5f);
            curtain.color = UITheme.Alpha(UITheme.Main.background,1-amount);
            if (focus) focus.weight = 1-amount;
            AudioListener.volume = Preferences.Level * Mathf.SmoothStep(0,1,t/1.6f);
            yield return null;
        }
        if (hud) hud.enabled = true;
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (profile) Destroy(profile);
        Waking = false;
        AudioListener.volume = Preferences.Level;
    }
}
