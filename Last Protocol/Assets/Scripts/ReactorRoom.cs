using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static ReactorPoint.Kind;

public sealed class ReactorRoom : MonoBehaviour
{
    [SerializeField] DoorsControllers entrance;
    public Transform panel, door, cover, screw, spare, socket;
    public Transform[] stations;
    public ItemData fuse;
    public AudioClip unlock, click, connect;
    public ReactorPower supply;
    public readonly PressureLoop loop = new PressureLoop();
    public enum Phase { Standby, Diagnose, SparePart, Unscrew, Insert, Balance, Starting, Online }
    public Phase Stage { get; private set; }
    public int Power => supply.Power;
    public bool MissionStarted => Stage != Phase.Standby;
    public bool Inspecting => focus != null;
    public string Objective => Stage switch
    {
        Phase.Diagnose or Phase.SparePart or Phase.Unscrew or Phase.Insert or Phase.Balance
            => "Восстановите работу реактора на палубе 01",
        Phase.Starting => "Восстановление питания   " + Power + "%",
        Phase.Online when Time.time < showUntil => "Питание восстановлено   100%",
        _ => null
    };

    ItemData screwdriver;
    PlayerController player;
    PauseMenu pause;
    AudioSource audioFx;
    AudioClip venting;
    Light taskLight;
    ReactorDisplay display;
    DeviceScreen focus;
    ReactorPoint current;
    bool animating, handVisible;
    float showUntil,ready,lastAngle;
    bool dragging;
    readonly float[] turns=new float[4];
    readonly Transform[] lids=new Transform[4];
    Transform lever;
    Camera eye;
    InventoryManager bag => InventoryManager.Instance;

    void Awake()
    {
        OpenLocker();
        entrance.BindReactor(this);
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        pause = FindAnyObjectByType<PauseMenu>();
        screwdriver = FindAnyObjectByType<VentCover>().screwdriver;
        audioFx = gameObject.AddComponent<AudioSource>();
        audioFx.playOnAwake = false;
        venting = AirRelease();
        taskLight = new GameObject("Work light").AddComponent<Light>();
        taskLight.transform.SetParent(transform,false);
        taskLight.type = LightType.Point;
        taskLight.shadows = LightShadows.None;
        taskLight.color = new Color(.88f,.97f,1f);
        taskLight.range = 1.65f;
        taskLight.enabled = false;
        eye=player.GetComponentInChildren<Camera>();
        BuildControls();
        display = new ReactorDisplay(this);
        display.Refresh();
    }

    static AudioClip AirRelease()
    {
        const int rate=24000;
        var samples=new float[rate/3];
        var random=new System.Random(124);
        float low=0;
        for (int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            float noise=(float)random.NextDouble()*2-1;
            low+=.35f*(noise-low);
            samples[i]=(noise-low)*Mathf.Min(1,t*90)*Mathf.Exp(-15*t);
        }
        var clip=AudioClip.Create("Pressure relief",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    void OnDestroy() { if(venting) Destroy(venting); }

    public void BeginMission()
    {
        if (MissionStarted) return;
        Stage = Phase.Diagnose;
        display.Refresh();
    }

    public bool Needs(ItemData item) => item == fuse || (item == screwdriver && Stage <= Phase.Unscrew);
    bool Has(ItemData item) => System.Array.Exists(bag.slots,s=>s.item==item);
    void BuildControls()
    {
        for(int i=0;i<4;i++)
        {
            var station=stations[i];
            if(i!=2)
            {
                Instantiate(stations[2].Find("Fuse holder"),station,false);
                var working=Instantiate(socket,station,false);
                working.gameObject.SetActive(true);
            }
            lids[i]=i==2 ? cover : Instantiate(cover,station,false);
            var hatch=new GameObject("Fuse access");
            hatch.transform.SetParent(station,false);
            hatch.transform.localPosition=new Vector3(0,.45f,-.457f);
            hatch.AddComponent<BoxCollider>().size=new Vector3(.47f,.29f,.13f);
            var point=hatch.AddComponent<ReactorPoint>();
            point.kind=Hatch;
            point.circuit=i;
        }
        var bracket=new GameObject("Power switch");
        bracket.transform.SetParent(panel,false);
        bracket.transform.localPosition=new Vector3(.584f,-.015f,-.19f);
        bracket.AddComponent<ReactorPoint>().kind=Lever;
        var box=bracket.AddComponent<BoxCollider>();
        box.center=Vector3.back*.055f;
        box.size=new Vector3(.25f,.54f,.36f);
        var mount=new GameObject("Switch light");
        var lamp=mount.AddComponent<Light>();
        lamp.type=LightType.Point;
        lamp.range=1.3f;
        lamp.intensity=.45f;
        lamp.color=new Color(.83f,1,.93f);
        lamp.shadows=LightShadows.None;
        mount.transform.SetParent(bracket.transform,false);
        mount.transform.localPosition=new Vector3(-.21f,.32f,-.54f);
        var steel=screw.GetComponent<Renderer>().sharedMaterial;
        var wheel=stations[0].Find("Valve wheel").GetComponent<Renderer>();
        var yellow=System.Array.Find(wheel.sharedMaterials,m=>m.name=="Valve yellow");
        lever=new GameObject("Handle").transform;
        lever.SetParent(bracket.transform,false);
        lever.localRotation=Quaternion.Euler(-52,0,0);

        // Only the moving assembly rotates. The recessed slide belongs to the console mesh.
        void Rod(string name,Vector3 position,Vector3 axis,float diameter,float length,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name=name;
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(lever,false);
            part.transform.localPosition=position;
            part.transform.localRotation=Quaternion.FromToRotation(Vector3.up,axis);
            part.transform.localScale=new Vector3(diameter,length*.5f,diameter);
            part.GetComponent<Renderer>().sharedMaterial=material;
        }
        var grip=Vector3.back*.205f;
        Rod("Pivot",Vector3.zero,Vector3.right,.062f,.068f,steel);
        Rod("Shaft",grip*.5f,Vector3.back,.025f,.205f,yellow);
        Rod("Bushing",Vector3.back*.041f,Vector3.back,.035f,.043f,steel);
        Rod("Grip",grip,Vector3.right,.055f,.155f,yellow);
        Rod("Collar",grip,Vector3.right,.062f,.025f,yellow);
        Rod("Left cap",grip+Vector3.left*.084f,Vector3.right,.059f,.015f,steel);
        Rod("Right cap",grip+Vector3.right*.084f,Vector3.right,.059f,.015f,steel);
    }

    public bool Available(ReactorPoint p)
    {
        if (Inspecting || animating || Stage==Phase.Starting) return false;
        return p.kind switch
        {
            Panel => true,
            Locker => false,
            Spare => Stage is Phase.Diagnose or Phase.SparePart,
            Lever => Stage!=Phase.Online,
            _ => Stage!=Phase.Online
        };
    }

    public string ActionLabel(ReactorPoint p) => p.kind switch
    {
        Spare => "Взять",
        Panel => "Пульт",
        Lever => "Поднять",
        Hatch => "Осмотреть",
        _ => "Настроить"
    };

    public string Hint(ReactorPoint p)
    {
        if (p.kind==Spare && !System.Array.Exists(bag.slots,s=>s.IsEmpty())) return "Инвентарь заполнен";
        if (p.kind==Lever && (Stage!=Phase.Balance || !loop.Balanced)) return "Запуск заблокирован";
        if (p.kind==Hatch && turns[p.circuit]<1 && !Has(screwdriver)) return "Нужна отвёртка";
        return null;
    }

    public void Use(ReactorPoint p)
    {
        switch (p.kind)
        {
            case Spare:
                if (!bag.AddItem(fuse)) return;
                spare.gameObject.SetActive(false);
                Stage=turns[2]>=1 ? Phase.Insert : Phase.Unscrew;
                audioFx.PlayOneShot(click,.45f);
                display.Refresh();
                return;
            case Panel:
                if (Stage==Phase.Diagnose) Stage=Phase.SparePart;
                Focus(p,display.panel);
                break;
            case Lever: StartCoroutine(Restart()); return;
            case Hatch: Focus(p,display.service[p.circuit]); break;
            case Valve: Focus(p,display.valves[p.circuit]); break;
        }
        display.Refresh();
    }

    void OpenLocker()
    {
        door.GetComponent<Collider>().enabled=false;
        door.localRotation=Quaternion.Euler(0,108,0);
        // Keep the solid base, but allow the interaction ray to reach the open shelf.
        var locker = door.parent.GetComponent<BoxCollider>();
        locker.size=new Vector3(.81f,.97f,.55f);
        locker.center=new Vector3(0,-.42f,0);
    }

    IEnumerator OpenLid(int i)
    {
        animating=true;
        var lid=lids[i];
        var origin=lid.localPosition;
        var pivot=origin-Vector3.right*.225f;
        for(float t=0;t<1;)
        {
            t=Mathf.Min(1,t+Time.deltaTime*2.4f);
            var rotation=Quaternion.Euler(0,Mathf.SmoothStep(0,115,t),0);
            lid.SetLocalPositionAndRotation(pivot+rotation*(origin-pivot),rotation);
            yield return null;
        }
        if(i==2 && Stage==Phase.Unscrew) Stage=Phase.Insert;
        animating=false;
    }

    IEnumerator Install()
    {
        animating=true;
        if (bag.Consume(fuse))
        {
            socket.gameObject.SetActive(true);
            var end=socket.localPosition;
            for (float t=0;t<1;t+=Time.deltaTime*2)
            {
                socket.localPosition=end-Vector3.forward*(.17f*(1-t));
                yield return null;
            }
            socket.localPosition=end;
            audioFx.PlayOneShot(connect,.58f);
            Stage=Phase.Balance;
        }
        display.Refresh();
        yield return new WaitForSeconds(.32f);
        animating=false;
        Leave();
    }

    void Focus(ReactorPoint point,RectTransform screen)
    {
        focus=new DeviceScreen(screen);
        current=point;
        focus.Focus(player);
        if (point.kind==Valve || point.kind==Hatch)
        {
            taskLight.transform.position=screen.TransformPoint(Vector3.zero)
                +point.transform.TransformDirection(new Vector3(-.26f,.24f,-.44f));
            taskLight.intensity=point.kind==Hatch ? .64f : .86f;
            taskLight.enabled=true;
        }
        handVisible=bag.handPoint.gameObject.activeSelf;
        bag.handPoint.gameObject.SetActive(false);
        player.enabled=pause.enabled=bag.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=point.kind!=Panel;
        dragging=false;
        ready=Time.time+.5f;
    }

    void Leave()
    {
        if (focus==null) return;
        focus.Restore();
        if(taskLight) taskLight.enabled=false;
        focus=null;
        current=null;

        if(bag && bag.handPoint) bag.handPoint.gameObject.SetActive(handVisible);
        if(player) player.enabled=true;
        if(pause) pause.enabled=true;
        if(bag) bag.enabled=true;
    }

    void OnDisable() => Leave();

    void LateUpdate()
    {
        if (!Inspecting) return;
        focus.Tick();
        if(animating) return;
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){Leave();return;}
        var mouse=Mouse.current;
        if(Time.time<ready || mouse==null || current.kind==Panel) return;
        int i=current.circuit;
        var pos=mouse.position.ReadValue();
        if(current.kind==Hatch)
        {
            var bolt=lids[i].GetChild(0);
            var center=(Vector2)eye.WorldToScreenPoint(bolt.position);
            if(turns[i]<1 && mouse.leftButton.isPressed && Vector2.Distance(pos,center)<Screen.height*.085f)
            {
                if(turns[i]==0) audioFx.PlayOneShot(unlock,.5f);
                turns[i]=Mathf.Min(1,turns[i]+Time.deltaTime);
                bolt.localRotation=Quaternion.Euler(0,0,-720*turns[i]);
                bolt.localPosition=Vector3.back*(.021f+.075f*turns[i]);
                if(turns[i]>=1) StartCoroutine(OpenLid(i));
            }
            else if(i==2 && Stage==Phase.Insert && mouse.leftButton.wasPressedThisFrame &&
                Vector2.Distance(pos,eye.WorldToScreenPoint(socket.position))<Screen.height*.26f)
                StartCoroutine(Install());
            return;
        }
        var wheel=stations[i].Find("Valve wheel");
        var offset=pos-(Vector2)eye.WorldToScreenPoint(wheel.position);
        float angle=Mathf.Atan2(offset.y,offset.x)*Mathf.Rad2Deg;
        if(mouse.leftButton.wasPressedThisFrame)
        {
            dragging=offset.magnitude<Screen.height*.23f;
            lastAngle=angle;
            if(dragging) audioFx.PlayOneShot(click,.25f);
        }
        if(!mouse.leftButton.isPressed) dragging=false;
        if(!dragging) return;
        float delta=Mathf.DeltaAngle(angle,lastAngle);
        lastAngle=angle;
        if(offset.magnitude<Screen.height*.025f || Mathf.Abs(delta)<.001f) return;
        float applied=loop.Turn(i,delta/6f);
        display.Rotate(i,applied*6f);
        display.Refresh();
        if(!audioFx.isPlaying) audioFx.PlayOneShot(venting,.09f);
    }
    IEnumerator Restart()
    {
        Stage=Phase.Starting;
        display.Refresh();
        audioFx.PlayOneShot(connect,.6f);
        for(float t=0;t<1;t+=Time.deltaTime*2)
        {
            lever.localRotation=Quaternion.Euler(Mathf.SmoothStep(-52,52,t),0,0);
            yield return null;
        }
        lever.localRotation=Quaternion.Euler(52,0,0);
        yield return supply.Restore(display.Refresh);
        Stage=Phase.Online;
        showUntil=Time.time+5;
        display.Refresh();
    }
}
