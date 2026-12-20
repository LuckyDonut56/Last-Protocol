using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class SceneFade : MonoBehaviour
{
    float volume;
    Image curtain;

    void Awake()
    {
        volume = AudioListener.volume;
        AudioListener.volume = 0;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        curtain = new GameObject("Black", typeof(Image)).GetComponent<Image>();
        curtain.transform.SetParent(transform, false);
        curtain.rectTransform.anchorMin = Vector2.zero;
        curtain.rectTransform.anchorMax = Vector2.one;
        curtain.rectTransform.sizeDelta = Vector2.zero;
        curtain.raycastTarget = false;
        curtain.color = Color.black;
    }

    IEnumerator Start()
    {
        yield return null;
        for (float time = 0; time < 1.25f; time += Mathf.Min(Time.unscaledDeltaTime, .05f))
        {
            float amount = Mathf.SmoothStep(0, 1, time / 1.25f);
            curtain.color = new Color(0, 0, 0, 1 - amount);
            AudioListener.volume = volume * amount;
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDestroy() => AudioListener.volume = volume;
}
