using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Methods for the WirePuzzle events: sound, red flash, spark, door.
public class WirePuzzleFeedback : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip correctClip;  // click
    [SerializeField] private AudioClip wrongClip;    // crackle
    [SerializeField] private AudioClip solvedClip;   // door unlocked

    [Header("Wrong connection")]
    [SerializeField] private Image redFlash;         // full-panel Image, red, alpha 0
    [SerializeField] private float flashTime = 0.25f;
    [SerializeField] private ParticleSystem spark;   // optional

    [Header("Door")]
    [SerializeField] private Animator doorAnimator;  // optional
    [SerializeField] private string openTrigger = "Open";
    [SerializeField] private GameObject doorLock;    // optional, hidden when solved
    public UnityEvent onDoorUnlocked;                // anything else you want

    // Signature (int, Symbol) matches WirePuzzle.onCorrectConnection / onWrongConnection.
    public void OnCorrect(int wireIndex, Symbol socket)
    {
        Play(correctClip);
    }

    public void OnWrong(int wireIndex, Symbol socket)
    {
        Play(wrongClip);
        if (spark != null) spark.Play();
        if (redFlash != null)
        {
            StopAllCoroutines();
            StartCoroutine(Flash());
        }
    }

    public void OnSolved()
    {
        Play(solvedClip);
        if (doorAnimator != null) doorAnimator.SetTrigger(openTrigger);
        if (doorLock != null) doorLock.SetActive(false);
        onDoorUnlocked?.Invoke();
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator Flash()
    {
        Color c = redFlash.color;
        c.a = 0.5f;
        redFlash.color = c;

        float t = 0f;
        while (t < flashTime)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(0.5f, 0f, t / flashTime);
            redFlash.color = c;
            yield return null;
        }
        c.a = 0f;
        redFlash.color = c;
    }
}
