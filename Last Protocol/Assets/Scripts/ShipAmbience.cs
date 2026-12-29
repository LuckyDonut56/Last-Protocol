using UnityEngine;

public sealed class ShipAmbience : MonoBehaviour
{
    AudioSource hull, alarm, relay, strain;
    WirePuzzle puzzle;
    ReactorRoom reactor;
    float nextCreak;

    AudioSource Source(string clip, float gain, Transform anchor = null, float radius = 8, bool loop = true)
    {
        var emitter = new GameObject(clip);
        emitter.transform.SetParent(anchor ? anchor : transform, false);
        var source = emitter.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Deck/"+clip);
        source.loop = loop;
        source.volume = gain;
        if (anchor)
        {
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = radius;
            source.dopplerLevel = 0;
        }
        if (loop)
        {
            source.time = Random.value * source.clip.length * .95f;
            source.Play();
        }
        return source;
    }

    void Start()
    {
        reactor = FindAnyObjectByType<ReactorRoom>();
        puzzle = FindAnyObjectByType<WirePuzzle>(FindObjectsInactive.Include);
        var panel = FindAnyObjectByType<PanelCloseupController>();
        hull = Source("Hull", .19f);
        strain = Source("Strain", .12f, null, 0, false);
        if (panel)
        {
            relay = Source("Relay", .085f, panel.transform, 3.8f);
            alarm = Source("Alarm", .065f, panel.transform, 9);
        }
        foreach (var mesh in FindObjectsByType<MeshRenderer>())
            if (mesh.name.StartsWith("Vent")) Source("Vent", .19f, mesh.transform, 6);
        nextCreak = Time.time + 12;
    }

    void Update()
    {
        if (alarm && ((puzzle && puzzle.IsSolved) || (reactor && reactor.Power==100)))
        {
            alarm.volume = Mathf.MoveTowards(alarm.volume, 0, Time.deltaTime*.1f);
            relay.volume = Mathf.MoveTowards(relay.volume, .025f, Time.deltaTime*.1f);
            if (alarm.volume == 0) { alarm.Stop(); alarm = null; }
        }
        hull.pitch = Mathf.Lerp(hull.pitch, transform.position.z < -7 ? .8f : 1, Time.deltaTime);
        if (Time.time < nextCreak) return;
        strain.panStereo = Random.Range(-.7f,.7f);
        strain.pitch = Random.Range(.77f,1.08f);
        strain.Play();
        nextCreak = Time.time + Random.Range(19f,36f);
    }
}
