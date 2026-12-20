using UnityEngine;

public sealed class MenuAudio : MonoBehaviour
{
    const string Key = "MenuMusicVolume";
    public static MenuAudio Instance { get; private set; }
    public float Volume { get; private set; }
    AudioSource music, effects;
    AudioClip hover, press;
    float fade;

    public static MenuAudio GetOrCreate()
    {
        if (!Instance) new GameObject("Menu audio").AddComponent<MenuAudio>();
        return Instance;
    }

    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Volume = PlayerPrefs.GetFloat(Key, .55f);
        music = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        hover = Resources.Load<AudioClip>("Deck/Hover");
        press = Resources.Load<AudioClip>("Deck/Press");
        music.volume = 0;
        music.loop = true;
        music.clip = Resources.Load<AudioClip>("Deck/Drift");
        music.Play();
    }

    void Update()
    {
        effects.volume = Preferences.Effects;
        fade = Mathf.MoveTowards(fade, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) / 2f);
        music.volume = Volume * Mathf.SmoothStep(0, 1, fade);
    }

    public void SetVolume(float value)
    {
        Volume = value;
        PlayerPrefs.SetFloat(Key, value);
    }

    public void Hover() => effects.PlayOneShot(hover, .14f);
    public void Click(AudioClip clip, float volume) => effects.PlayOneShot(clip ? clip : press, volume);

    public void FadeOut(float amount)
    {
        enabled = false;
        music.volume = Volume * fade * amount;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
