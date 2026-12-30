using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ServerPoint.Kind;

public sealed class ServerRoom : MonoBehaviour
{
    public enum Phase { Waiting, Electrical, Removed, Bench, Repaired, Installed, Cooling, Aligned, Ready, Starting, Online }
    public static ServerRoom Current {get;private set;}
    public Phase Stage {get;private set;}
    public bool Inspecting => focus!=null;
    public bool HasPower => reactor && reactor.Power==100;
    public bool MainOff {get;private set;}
    public bool Isolated {get;private set;}
    public bool BothOn => !MainOff && !Isolated;
    public bool Scanned {get;private set;}
    public bool Measured => measurements==3;
    public bool HasWrench => Has(wrench);
    public bool HasDriver => Has(driver);
    public bool HasSpare => Has(spare);
    public bool ImagerDocked => imager && imager.Docked;
    public Multimeter Meter => System.Array.Find(Bag.slots,s=>s.item && s.item.meter)?.item.meter;
    public int BootCount {get;private set;}
    public ServerPoint.Kind View {get;private set;}
    public readonly ServerRepair repair=new();
    public string Objective => !HasPower ? null : Stage switch
    {
        Phase.Waiting => "Серверная • проверьте терминал на палубе 01",
        Phase.Electrical when !Measured && Isolated => "Включите PDB-02 для измерений",
        Phase.Electrical when !Measured => "Сравните вход и выход блоков питания",
        Phase.Electrical when !Isolated => "Обесточьте неисправную секцию",
        Phase.Electrical => "Извлеките неисправный блок питания",
        Phase.Bench when repair.Assembled => "Заберите блок с верстака",
        Phase.Removed or Phase.Bench => "Отремонтируйте блок на верстаке",
        Phase.Repaired => "Верните блок в щит PDB-02",
        Phase.Installed when Isolated => "Включите питание PDB-02",
        Phase.Installed when MainOff => "Включите питание PDB-01",
        Phase.Installed => "Проверьте запуск на терминале",
        Phase.Cooling when !Scanned => "Сравните насосы тепловизором",
        Phase.Cooling => "Восстановите циркуляцию в контуре B",
        Phase.Aligned => "Проверьте охлаждение на терминале",
        Phase.Ready => "Запустите комплекс у центрального модуля",
        Phase.Starting => "Загрузка серверов   "+BootCount+" / 6",
        _=>null
    };

    InventoryManager Bag=>InventoryManager.Instance;
    [SerializeField] Transform spareMount;
    ThermalImager imager;
    ReactorRoom reactor;
    PlayerController player;
    ItemData driver,wrench,spare,block;
    ServerPoint wrenchPoint, sparePoint;
    MeterPanel[] modules;
    ThermalSurface pump,otherPump;
    PumpService service;
    [SerializeField] Mesh lidMesh,screwMesh,powerMesh,driverMesh,wrenchMesh;
    PowerBench workbench;
    readonly GameObject[] indicators=new GameObject[6];
    GameObject coreLight, startRing;
    Transform startButton;
    readonly System.Collections.Generic.List<Mesh> buttonMeshes=new();
    int measurements;
    ServerDisplay display;
    DeviceScreen focus;
    AudioSource speaker;
    AudioClip relay;
    bool handVisible;
    float previousScale;
    Material green;

    void Awake() => Current=this;

    static Material Finish(Color tint)
    {
        var m=new Material(Resources.Load<Shader>("Deck/ServicePart"));
        m.color=tint;
        return m;
    }

    void Start()
    {
        reactor=FindAnyObjectByType<ReactorRoom>();
        player=FindAnyObjectByType<PlayerController>();
        driver=FindAnyObjectByType<VentCover>().screwdriver;
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.spatialBlend=1;
        speaker.minDistance=3;
        relay=Resources.Load<AudioClip>("Deck/Relay");
        green=Finish(new Color(.19f,1,.7f));
        wrench=Part("Гаечный ключ",Wrench);
        spare=Part("Силовой модуль PM-24",Spare);
        block=Part("Блок питания 5",Module);
        var terminal=transform.Find("Diagnostic station");
        var bench=transform.Find("Service bench");
        var core=transform.Find("LYRA");
        var hx=transform.Find("HX-02");
        pump=hx.GetComponent<ThermalSurface>();
        otherPump=transform.Find("HX-01").GetComponent<ThermalSurface>();
        pump.hotSpot=otherPump.hotSpot=0;
        pump.operating=otherPump.operating=22;
        service=new PumpService(this,player.GetComponentInChildren<Camera>(),hx,otherPump.transform,wrenchMesh);
        modules=GetComponentsInChildren<MeterPanel>();
        foreach(var panel in modules) Point(panel.transform,Module,panel.Module);
        Point(terminal,Terminal);
        Point(bench,Bench);
        MakeStartButton(core);
        Point(hx,Pump);
        for(int i=0;i<2;i++)
        {
            var handle=transform.Find($"PDB-0{i+1}/Isolator {i}");
            Point(handle,Breaker,i+1);
            Box(handle,new Vector3(0,-.1f,-.08f),new Vector3(.42f,.52f,.26f));
        }
        workbench=new PowerBench(this,player.GetComponentInChildren<Camera>(),bench.Find("Spare module"),
            System.Array.Find(modules,m=>m.Module==5),lidMesh,screwMesh,powerMesh,driverMesh);
        imager=FindAnyObjectByType<ThermalImager>();
        wrenchPoint=MakeWrench(bench);
        sparePoint=MakeSpare(spareMount);
        for(int i=0;i<6;i++)
        {
            var rack=transform.Find("SRV-0"+(i+1));
            var lights=new GameObject("Activity");
            lights.transform.SetParent(rack,false);
            for(int j=0;j<12;j++)
                Detail(lights.transform,new Vector3(.291f,.297f+j*.155f,-.522f),new Vector3(.027f,.016f,.009f),green);
            lights.SetActive(false);
            indicators[i]=lights;
        }
        coreLight=new GameObject("Online");
        coreLight.transform.SetParent(core,false);
        foreach(int side in new[]{-1,1})
            for(int n=0;n<14;n++)
                Detail(coreLight.transform,new Vector3(1.06f*side,1.24f+.074f*n,-.782f),new Vector3(.034f,.055f,.012f),green);
        coreLight.SetActive(false);
        display=new ServerDisplay(this,terminal.Find("Diagnostics"),core);
    }

    static ItemData Part(string title,ServerPoint.Kind kind)
    {
        var data=ScriptableObject.CreateInstance<ItemData>();
        data.itemName=title;
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
        var pixels=new Color32[4096];
        void Fill(int x,int y,int w,int h,Color32 tint)
        {
            for(int j=y;j<y+h;j++)
                for(int i=x;i<x+w;i++) pixels[j*64+i]=tint;
        }
        var dark=new Color32(24,33,40,255);
        var metal=new Color32(190,205,207,255);
        var mint=new Color32(109,230,180,255);
        if(kind==Module)
        {
            // White cassette with a dark face and three pairs of sockets.
            Fill(11,4,42,56,metal);
            Fill(11,4,42,47,Color.white);
            Fill(15,8,34,35,dark);
            Fill(28,45,8,4,dark);
            for(int i=0;i<3;i++)
            {
                int y=13+i*10;
                Fill(18,y,6,6,i==0?mint:metal);
                Fill(28,y+2,8,2,Color.white);
                Fill(40,y,6,6,i==0?mint:new Color32(248,73,52,255));
            }
        }
        else if(kind==Spare)
        {
            // PM-24 board, aluminium fins, copper winding and edge contacts.
            var copper=new Color32(250,158,58,255);
            Fill(3,11,58,43,new Color32(38,128,87,255));
            Fill(7,24,50,26,dark);
            for(int i=0;i<6;i++) Fill(9+i*4,25,2,24,metal);
            Fill(37,29,17,16,copper);
            for(int i=0;i<4;i++) Fill(39+i*4,29,1,16,new Color32(159,72,32,255));
            for(int i=0;i<8;i++) Fill(13+i*5,7,3,7,copper);
        }
        else
        {
            // Match the diagonal tool pose and insulated grip of the screwdriver.
            var red=new Color32(210,24,31,255);
            var shine=new Color32(245,248,247,255);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float along=(x-y)*.707107f;
                float across=(x+y-63)*.707107f;
                float width=Mathf.Abs(across);
                float head=along+23;
                float radius=Mathf.Sqrt(head*head+across*across);
                Color32 colour=default;
                if(along>=-18 && along<7 && width<3.7f)
                    colour=across>2?shine:width<1.6f?new Color32(129,149,157,255):metal;
                if(radius<11 && !(head<0 && width<5.4f || head>=0 && head+width*.48f<3.8f))
                    colour=radius>9.5f && across>0?shine:across< -6?new Color32(142,157,164,255):metal;
                if(along>=4 && along<34 && width<5.7f-Mathf.Max(0,along-32))
                {
                    colour=dark;
                    if(along>6 && along<31 && !(width>3.5f && along%4<1.5f))
                        colour=across>2?new Color32(255,66,55,255):across< -2?new Color32(143,12,17,255):red;
                }
                pixels[y*64+x]=colour;
            }
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        data.icon=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f);
        return data;
    }

    ServerPoint Point(Transform target,ServerPoint.Kind kind,int index=0)
    {
        var p=target.gameObject.AddComponent<ServerPoint>();
        p.room=this;p.kind=kind;p.index=index;
        return p;
    }
    static void Box(Transform parent,Vector3 center,Vector3 size)
    {
        var hit=parent.gameObject.AddComponent<BoxCollider>();
        hit.center=center;hit.size=size;
    }
    static Transform Detail(Transform parent,Vector3 pos,Vector3 scale,Material mat)
    {
        var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.transform.SetParent(parent,false);
        part.transform.localPosition=pos;
        part.transform.localScale=scale;
        part.GetComponent<MeshRenderer>().sharedMaterial=mat;
        var collider=part.GetComponent<Collider>();
        collider.enabled=false;
        Destroy(collider);
        return part.transform;
    }
    void MakeStartButton(Transform core)
    {
        var b=new PumpMesh(core,buttonMeshes);
        b.Disc(0,0,0,.112f,.035f,PumpMesh.Black,48);
        b.Disc(0,0,-.019f,.103f,.018f,PumpMesh.Steel,48);
        b.Disc(0,0,-.029f,.092f,.009f,PumpMesh.Black,48);
        var bezel=b.Part("Start switch",core,0,1.622f,-.834f);
        b.Disc(0,0,0,.088f,.004f,0x6affbc,48);
        startRing=b.Part("Ready light",bezel,0,0,-.034f).gameObject;
        startRing.SetActive(false);
        b.Disc(0,0,0,.077f,.036f,0x303a3e,48);
        b.Disc(0,0,-.018f,.068f,.006f,PumpMesh.Black,48);
        // Power symbol on the moving cap.
        for(int i=4;i<=32;i++)
        {
            float a=i*10*Mathf.Deg2Rad;
            b.Box(-.036f*Mathf.Sin(a),.036f*Mathf.Cos(a),-.022f,.008f,.009f,.002f,PumpMesh.White,i*10);
        }
        b.Box(0,.026f,-.022f,.009f,.045f,.002f,PumpMesh.White);
        startButton=b.Part("LYRA start",bezel,0,0,-.047f,true);
        Point(startButton,Core);
        var hit=startButton.gameObject.AddComponent<MeshCollider>();
        hit.sharedMesh=startButton.GetComponent<MeshFilter>().sharedMesh;
        hit.convex=true;
    }

    ServerPoint MakeWrench(Transform bench)
    {
        var t=new GameObject("Spanner").transform;
        t.SetParent(bench,false);
        t.localPosition=new Vector3(-.631f,.994f,-.06f);
        t.localRotation=Quaternion.Euler(0,-13,0);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=wrenchMesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=bench.GetComponent<MeshRenderer>().sharedMaterial;

        // InventoryManager instantiates the active template under the hand point.
        var holder=new GameObject("Held tool templates");
        holder.SetActive(false);
        holder.transform.SetParent(transform,false);
        var root=new GameObject("Wrench in hand").transform;
        root.SetParent(holder.transform,false);
        var held=Instantiate(t,root,false);
        var hand=Bag.handPoint;
        var eye=player.GetComponentInChildren<Camera>().transform;
        held.localPosition=hand.InverseTransformPoint(eye.TransformPoint(.173f,-.086f,.452f));
        held.localRotation=Quaternion.Inverse(hand.rotation)*eye.rotation*
            Quaternion.LookRotation(new Vector3(-.41f,.84f,.35f),Vector3.back);
        held.localScale=Vector3.one*.535f;
        wrench.heldPrefab=root.gameObject;
        Box(t,Vector3.zero,new Vector3(.165f,.064f,.51f));
        return Point(t,Wrench);
    }
    ServerPoint MakeSpare(Transform t)
    {
        workbench.MarkSpare(t);
        var bounds=t.GetComponent<MeshFilter>().sharedMesh.bounds;
        Box(t,bounds.center,bounds.size);
        return Point(t,Spare);
    }

    bool Has(ItemData data)=>data && System.Array.Exists(Bag.slots,s=>s.item==data);
    public bool ReturnPart(ItemData data)
    {
        if(data==driver && Stage<Phase.Repaired) return true;
        if(data==block) return true;
        if(data!=wrench && data!=spare) return false;
        if(Bag.Consume(data)) (data==wrench?wrenchPoint:sparePoint).gameObject.SetActive(true);
        return true;
    }

    public bool Available(ServerPoint p) => !Inspecting && p.kind switch
    {
        Module => Stage==Phase.Electrical && Measured && Isolated && p.index>=4 || Stage==Phase.Repaired && p.index==5,
        Breaker => Stage<=Phase.Installed && (p.index==1 || Stage<=Phase.Electrical || Stage==Phase.Installed),
        Pump => Stage==Phase.Cooling,
        Bench => Stage==Phase.Removed || Stage==Phase.Bench,
        Core => Stage==Phase.Ready,
        _=>true
    };

    public string Label(ServerPoint p) => p.kind switch
    {
        Wrench or Spare => "Взять",
        Module => Stage==Phase.Repaired?"Установить":"Извлечь",
        Breaker => (p.index==1?MainOff:Isolated)?"Включить":"Отключить",
        Core => "Запустить",
        Bench when Stage==Phase.Removed => "Положить блок",
        Bench when repair.Assembled => "Взять",
        Pump or Bench => "Осмотреть",
        _=>"Терминал"
    };
    public string Hint(ServerPoint p)
    {
        if(p.kind==Module && p.index!=5) return "Этот блок исправен";
        if(p.kind==Pump && !Scanned) return "Проверьте привод тепловизором";
        if((p.kind is Wrench or Spare || p.kind==Bench && repair.Assembled || p.kind==Module && Stage==Phase.Electrical)
            && !System.Array.Exists(Bag.slots,s=>s.IsEmpty())) return "Инвентарь заполнен";
        return null;
    }

    public void Measure(MeterPanel panel,int row)
    {
        if(Stage!=Phase.Electrical || Isolated || !panel.CircuitOpen || row==MeterPanel.TestLoop) return;
        measurements|=1<<row;
    }

    public void DetectHeat()
    {
        if(Stage==Phase.Cooling) Scanned=true;
    }

    public void Use(ServerPoint p)
    {
        if(!Available(p) || Hint(p)!=null) return;
        switch(p.kind)
        {
            case Spare: case Wrench:
                if(Bag.AddItem(p.kind==Wrench?wrench:spare))p.gameObject.SetActive(false);
                break;
            case Breaker:
                bool off=p.index==1?!MainOff:!Isolated;
                if(p.index==1) MainOff=off;
                else Isolated=off;
                p.transform.localRotation=Quaternion.Euler(0,0,off?90:0);
                foreach(var panel in modules)
                    if((panel.Module<=3?1:2)==p.index) panel.Isolated=off;
                break;
            case Module:
                var face=p.GetComponent<MeterPanel>();
                if(Stage==Phase.Electrical)
                {
                    if(!Bag.AddItem(block)) return;
                    Stage=Phase.Removed;
                    face.Removed=true;
                    face.GetComponent<MeshRenderer>().enabled=false;
                    face.GetComponentInChildren<Canvas>().enabled=false;
                }
                else
                {
                    if(!Bag.Consume(block))return;
                    face.Removed=false;
                    face.GetComponent<MeshRenderer>().enabled=true;
                    face.GetComponentInChildren<Canvas>().enabled=true;
                    face.Repair();
                    Stage=Phase.Installed;
                }
                break;
            case Bench when repair.Assembled:
                if(!Bag.AddItem(block)) return;
                workbench.Remove();
                Stage=Phase.Repaired;
                break;
            case Bench:
                if(Stage==Phase.Removed)
                {
                    if(!Bag.Consume(block)) return;
                    Stage=Phase.Bench;
                    workbench.Place();
                }
                Open(p.kind);break;
            case Core: StartCoroutine(Boot());break;
            default: Open(p.kind);break;
        }
        Click();
        display.Refresh();
    }

    public void Click() => speaker.PlayOneShot(relay,.48f);
    void Open(ServerPoint.Kind kind)
    {
        View=kind;
        focus=new DeviceScreen(kind==Bench?workbench.View:kind==Pump?service.View:display.Screen);
        focus.Focus(player);
        previousScale=Time.timeScale;
        Time.timeScale=0;
        handVisible=Bag.handPoint.gameObject.activeSelf;
        Bag.handPoint.gameObject.SetActive(false);
        Bag.enabled=player.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }

    public void Close()
    {
        if(!Inspecting) return;
        if(View==Bench) workbench.Exit();
        if(View==Pump) service.Exit();
        focus.Restore();
        focus=null;
        Time.timeScale=previousScale;
        if(Bag)
        {
            Bag.handPoint.gameObject.SetActive(handVisible);
            Bag.enabled=true;
        }
        if(player) player.enabled=true;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        display.Refresh();
    }

    public void Test()
    {
        if(!HasPower) return;
        if(Stage==Phase.Waiting) Stage=Phase.Electrical;
        else if(Stage==Phase.Installed && BothOn)
        {
            Stage=Phase.Cooling;
            otherPump.operating=24;otherPump.hotSpot=34;
            pump.operating=39;pump.hotSpot=78;pump.fault=true;
        }
        else if(Stage==Phase.Aligned)
        {
            Stage=Phase.Ready;
            startRing.SetActive(true);
        }
    }

    public bool Replace()=>Stage==Phase.Bench && repair.CanInstall && Bag.Consume(spare);
    public void SetFlow(bool closed)
    {
        pump.hotSpot=closed?42:repair.aligned?34:78;
        pump.operating=closed?26:repair.aligned?24:39;
        pump.fault=!repair.aligned && !closed;
        if(repair.aligned && !closed) {Stage=Phase.Aligned;Close();}
    }

    IEnumerator Boot()
    {
        Stage=Phase.Starting;
        startRing.SetActive(false);
        for(float t=0;t<1;t+=Time.deltaTime/.26f)
        {
            startButton.localPosition=Vector3.forward*(-.047f+.011f*Mathf.Sin(Mathf.PI*t));
            yield return null;
        }
        startButton.localPosition=Vector3.back*.047f;
        for(int i=0;i<6;i++)
        {
            yield return new WaitForSeconds(.65f);
            indicators[i].SetActive(true);
            BootCount=i+1;
            Click();
            display.Refresh();
        }
        coreLight.SetActive(true);
        startRing.SetActive(true);
        Stage=Phase.Online;
        display.Refresh();
        var fans=gameObject.AddComponent<AudioSource>();
        fans.spatialBlend=1;fans.minDistance=2;fans.loop=true;fans.volume=.25f;
        fans.clip=Resources.Load<AudioClip>("Deck/Hull");fans.Play();
    }

    void LateUpdate()
    {
        if(Inspecting) focus.Tick();
        if(Inspecting && View==Bench) workbench.Tick();
        service?.Tick(Inspecting && View==Pump);
        display?.Tick();
    }

    void OnDisable()=>Close();
    void OnDestroy()
    {
        if(Current==this)Current=null;
        foreach(var data in new[]{block,spare,wrench})if(data)
        {
            Destroy(data.icon.texture);Destroy(data.icon);Destroy(data);
        }
        service?.Dispose();
        foreach(var mesh in buttonMeshes) Destroy(mesh);
        if(green) Destroy(green);
    }
}
