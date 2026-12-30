using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A small depth-tested view of the ship, independent of visible lighting.
public sealed class ThermalSensor : System.IDisposable
{
    const int Width=320, Height=220;
    static readonly int Profile=Shader.PropertyToID("_HeatProfile");
    static readonly int Center=Shader.PropertyToID("_HeatCenter");
    static readonly int Radius=Shader.PropertyToID("_HeatRadius");
    readonly Material material;
    readonly CommandBuffer commands=new CommandBuffer {name="Thermal imager"};
    readonly RenderTexture raw;
    readonly HashSet<Renderer> known=new();
    Transform excluded;
    float refreshAt;
    readonly Plane[] planes=new Plane[6];
    readonly List<(Renderer renderer, ThermalSurface surface, int parts)> objects=new();
    readonly ReactorPower reactor;
    readonly Matrix4x4 projection=Matrix4x4.Perspective(41f,(float)Width/Height,.045f,32f);
    readonly System.Action<AsyncGPUReadbackRequest> receive;
    Texture2D fallback;
    bool waiting, disposed;
    int generation, requestGeneration;

    public Texture Image => raw;
    public Material Display {get;}
    public int Temperature { get; private set; } = -1;

    public ThermalSensor()
    {
        material=new Material(Resources.Load<Shader>("Deck/Thermography"));
        reactor=Object.FindAnyObjectByType<ReactorPower>();
        raw=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        Display=new Material(Resources.Load<Shader>("Deck/ThermalDisplay"));
        raw.Create();
        receive=Receive;
    }

    public void Prepare(Transform player)
    {
        ++generation;
        Temperature=-1;
        excluded=player;
        objects.Clear();
        known.Clear();
        Discover();
    }

    void Discover()
    {
        refreshAt=Time.unscaledTime+.25f;
        foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!known.Add(renderer) || renderer.transform.IsChildOf(excluded) || !renderer.TryGetComponent<MeshFilter>(out var filter) ||
                !filter.sharedMesh || renderer.shadowCastingMode==ShadowCastingMode.ShadowsOnly) continue;
            objects.Add((renderer,renderer.GetComponentInParent<ThermalSurface>(),filter.sharedMesh.subMeshCount));
        }
    }

    public void Capture(Camera eye,bool whiteHot)
    {
        if(waiting) return;
        if(Time.unscaledTime>=refreshAt) Discover();
        var view=eye.worldToCameraMatrix;
        GeometryUtility.CalculateFrustumPlanes(projection*view,planes);
        material.SetMatrix("_SensorVP",GL.GetGPUProjectionMatrix(projection,true)*view);
        Display.SetFloat("_WhiteHot",whiteHot?1:0);
        commands.Clear();
        commands.SetRenderTarget(raw);
        commands.ClearRenderTarget(true,true,new Color(0,.6f,0,1));
        bool powered=reactor && reactor.Power==100;
        var ambient=new Vector4(21,0,0,1);
        commands.SetGlobalVector(Profile,ambient);
        foreach(var (renderer,surface,parts) in objects)
        {
            if(!renderer || !renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy ||
                !GeometryUtility.TestPlanesAABB(planes,renderer.bounds)) continue;
            bool fuel=reactor && renderer==reactor.fuel;
            if(surface)
            {
                bool spot=powered && surface.hotSpot>0;
                commands.SetGlobalVector(Profile,new Vector4(powered?surface.operating:surface.standby,
                    surface.hotSpot,spot?1:0,surface.fault?-1:0));
                if(spot)
                {
                    commands.SetGlobalMatrix("_ToThermalSurface",surface.transform.worldToLocalMatrix * renderer.localToWorldMatrix);
                    commands.SetGlobalVector(Center,surface.center);
                    commands.SetGlobalVector(Radius,surface.radii);
                }
            }
            else if(fuel) commands.SetGlobalVector(Profile,new Vector4(31+.54f*reactor.Power,0,0,0));
            for(int i=0;i<parts;i++) commands.DrawRenderer(renderer,material,i,0);
            if(surface || fuel) commands.SetGlobalVector(Profile,ambient);
        }
        Graphics.ExecuteCommandBuffer(commands);
        // Read the actual centre pixel, including occlusion and the heat gradient.
        if(SystemInfo.supportsAsyncGPUReadback)
        {
            waiting=true;
            requestGeneration=generation;
            AsyncGPUReadback.Request(raw,0,Width/2,1,Height/2,1,0,1,TextureFormat.RGBA32,receive);
        }
        else
        {
            if(!fallback) fallback=new Texture2D(1,1,TextureFormat.RGBA32,false,true);
            var previous=RenderTexture.active;
            RenderTexture.active=raw;
            fallback.ReadPixels(new Rect(Width/2,Height/2,1,1),0,0,false);
            RenderTexture.active=previous;
            Sample(fallback.GetPixel(0,0));
        }
    }

    void Receive(AsyncGPUReadbackRequest request)
    {
        waiting=false;
        if(disposed || generation!=requestGeneration) return;
        if(request.hasError) Temperature=-1;
        else Sample(request.GetData<Color32>()[0]);
    }

    void Sample(Color32 pixel)
    {
        Temperature=Mathf.RoundToInt(pixel.r*(100f/255));
        if(pixel.b>127 && Temperature>=65 && ServerRoom.Current)
            ServerRoom.Current.DetectHeat();
    }

    public void Dispose()
    {
        disposed=true;
        commands.Release();
        Object.Destroy(raw);
        Object.Destroy(Display);
        Object.Destroy(material);
        if(fallback) Object.Destroy(fallback);
    }
}
