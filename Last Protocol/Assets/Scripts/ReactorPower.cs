using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class ReactorPower : MonoBehaviour
{
    public Renderer fuel;
    public Light core;
    public Light[] beacons, ceiling;
    public int Power { get; private set; } = 30;
    MaterialPropertyBlock tint;
    int fuelSlot,capSlot;
    readonly Color amber=new Color(1,.56f,.045f);
    readonly Color coolant=new Color(.19f,.96f,.9f);
    readonly Color emergency=new Color(1,.115f,.047f);
    readonly Color white=new Color(1,.965f,.92f);
    AudioSource hum;
    bool switching;
    static readonly int HabitationLighting = Shader.PropertyToID("_HabitationEmergency");
    LightController alarm;

    // These rooms bake the fixtures into their meshes. Drive their shader without extra point lights.
    void UpdateHabitationAlarm()
    {
        float pulse = alarm ? Mathf.PingPong(Time.time * alarm.speed, 1f) : .5f;
        Shader.SetGlobalVector(HabitationLighting, new Vector4(1f, .32f + .68f * pulse, 1f, 0f));
    }

    Volume blackout;

    void OnDestroy()
    {
        if (blackout) Destroy(blackout.gameObject);
        Shader.SetGlobalVector(HabitationLighting, Vector4.zero);
    }

    void Awake()
    {
        alarm = FindAnyObjectByType<LightController>();
        UpdateHabitationAlarm();
        tint=new MaterialPropertyBlock();
        fuelSlot=Array.FindIndex(fuel.sharedMaterials,m=>m.name=="Reactor fuel");
        capSlot=Array.FindIndex(fuel.sharedMaterials,m=>m.name=="Core caps");
        hum=gameObject.AddComponent<AudioSource>();
        hum.clip=Resources.Load<AudioClip>("Deck/Hull");
        hum.loop=true;
        hum.spatialBlend=1;
        hum.rolloffMode=AudioRolloffMode.Linear;
        hum.maxDistance=10;
        hum.volume=.22f;
        hum.pitch=.66f;
        hum.Play();
        foreach(var lamp in ceiling)
        {
            lamp.color=emergency;
            lamp.intensity=3.6f;
        }
        SetCore(amber,.25f);
    }

    void SetCore(Color color,float level)
    {
        core.color=coolant;
        core.intensity=level*5.6f;
        tint.SetColor("_BaseColor",coolant*level);
        tint.SetColor("_EmissionColor",coolant.linear*(1.9f*level*level));
        if (fuelSlot>=0) fuel.SetPropertyBlock(tint,fuelSlot);
        tint.SetColor("_BaseColor",color);
        tint.SetColor("_EmissionColor",color.linear*(.45f+level));
        if (capSlot>=0) fuel.SetPropertyBlock(tint,capSlot);
    }

    void Update()
    {
        if(switching || Power==100 || Time.timeScale==0) return;
        UpdateHabitationAlarm();
        float wave=.5f+.5f*Mathf.Sin(Time.time*3);
        SetCore(amber,.16f+.095f*wave);
        foreach(var lamp in beacons) lamp.intensity=2.6f+3.4f*wave;
        foreach(var lamp in ceiling) lamp.intensity=2.6f+2.4f*wave;
    }

    public IEnumerator Restore(Action refresh)
    {
        switching=true;
        var alarms=FindObjectsByType<LightController>();
        var lights=Array.ConvertAll(alarms,a=>a.GetComponent<Light>());
        foreach(var actor in alarms) actor.StopAlarm();
        foreach(var lamp in lights) lamp.intensity=0;
        foreach(var lamp in beacons)
        {
            lamp.enabled=false;
            var mesh=lamp.transform.parent.GetComponent<Renderer>();
            int index=Array.FindIndex(mesh.sharedMaterials,m=>m.name=="Beacon");
            if(index>=0)
            {
                var off=new MaterialPropertyBlock();
                off.SetColor("_EmissionColor",Color.black);
                off.SetColor("_BaseColor",new Color(.23f,.07f,.04f));
                mesh.SetPropertyBlock(off,index);
            }
        }
        // The cryo compartment only has an emergency lamp at the hatch.
        Light cryo=null;
        var shell=GameObject.Find("Cryo room");
        if(shell && shell.TryGetComponent<Renderer>(out var surface))
        {
            cryo=new GameObject("Cryo overhead").AddComponent<Light>();
            cryo.transform.SetParent(shell.transform,false);
            cryo.transform.position=surface.bounds.center+Vector3.up*1.24f;
            cryo.type=LightType.Point;
            cryo.color=new Color(.99f,1f,1);
            cryo.range=7;
            cryo.intensity=0;
            cryo.shadows=LightShadows.None;
        }
        var ambient=RenderSettings.ambientLight;
        var reflection=RenderSettings.reflectionIntensity;
        // Fade the world, including baked and emissive surfaces, before the overlay HUD.
        blackout = new GameObject("Reactor blackout").AddComponent<Volume>();
        blackout.isGlobal = true;
        blackout.priority = 1000;
        blackout.weight = 0;
        blackout.profile.Add<ColorAdjustments>().colorFilter.Override(Color.black);

        for(float t=0;t<9;t+=Time.deltaTime)
        {
            float dim=1-Mathf.SmoothStep(0,1,t/1.65f);
            float start=Mathf.SmoothStep(0,1,(t-2.4f)/2.6f);
            float ramp=Mathf.Clamp01((t-2.4f)/6.6f);
            float normal = Mathf.SmoothStep(0f, 1f, (t - 5.5f) / 2.5f);
            // Leave only the core glow visible before room lighting takes over.
            // Share the fade between post-processing and the bay shader to avoid dimming it twice.
            float reveal = Mathf.Lerp(.08f * start, 1f, Mathf.Sqrt(normal));
            blackout.weight = Mathf.Clamp01(1f - dim - reveal);
            float roomLight = reveal > 0f ? normal / reveal : 0f;
            Shader.SetGlobalVector(HabitationLighting, new Vector4(1f - roomLight, 0f, dim, 0f));
            SetCore(t<2?amber:coolant,.21f*dim+start);
            if (cryo) cryo.intensity=8*Mathf.Clamp01(t-6);
            hum.pitch=.6f+.56f*start;
            hum.volume=.18f*dim+.62f*start;
            RenderSettings.reflectionIntensity=reflection*dim+.95f*roomLight;
            RenderSettings.ambientLight=Color.Lerp(ambient*.12f,ambient,dim)+new Color(.63f,.63f,.63f)*roomLight;
            for(int i=0;i<ceiling.Length;i++)
            {
                ceiling[i].color=t<2f?emergency:white;
                ceiling[i].intensity=3.6f*dim+5.8f*roomLight;
            }
            for(int i=0;i<lights.Length;i++)
                lights[i].intensity=4.3f*Mathf.Clamp01((t-5.5f-i*.18f)*2);
            int next=30+Mathf.FloorToInt(ramp*70);
            if(next!=Power) {Power=next;refresh();}
            yield return null;
        }
        Shader.SetGlobalVector(HabitationLighting, Vector4.zero);
        blackout.weight = 0;
        Destroy(blackout.gameObject);
        Power=100;
        switching=false;
        enabled=false;
    }
}

