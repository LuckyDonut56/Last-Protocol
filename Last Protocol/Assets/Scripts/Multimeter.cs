using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class Multimeter : MonoBehaviour, IInteractable
{
    enum Mode { Off, Voltage, Resistance, Continuity }
    const float Reach=2.35f;
    const string Controls="R — режим\nЛКМ — щуп    ПКМ — снять\nQ — положить";
    const string TestControls="Колесо / R — режим\nЛКМ — щуп    ПКМ — снять\nQ — положить";
    [SerializeField] Transform dial;
    [SerializeField] Transform[] probes;
    readonly LineRenderer[] leads=new LineRenderer[2];
    readonly Vector3[] curve=new Vector3[15];
    Camera eye;
    PlayerController player;
    ItemData item;
    Collider hitbox;
    Transform model;
    TMP_Text value, units;
    AudioSource buzzer;
    Mode mode=Mode.Voltage;
    bool carried;
    int count, row, firstSide;
    MeterPanel attached, target;
    int targetRow, targetSide;
    float noticeUntil;
    string notice;
    Mode displayedMode;
    int displayedCount=-1;
    float displayedVolts;
    string lastAction, lastControls;
    public string Hint { get; private set; }
    public bool InHand => carried && model && model.gameObject.activeSelf;

    void Start()
    {
        player=FindAnyObjectByType<PlayerController>();
        eye=player.GetComponentInChildren<Camera>();
        model=dial.parent;
        hitbox=GetComponent<Collider>();
        item=ScriptableObject.CreateInstance<ItemData>();
        item.meter=this;
        item.itemName="Мультиметр";
        item.icon=Icon();
        BuildDisplay();
        for(int i=0;i<2;i++)
        {
            var lead=new GameObject("Lead "+i).AddComponent<LineRenderer>();
            lead.transform.SetParent(model,false);
            lead.sharedMaterial=model.GetComponent<MeshRenderer>().sharedMaterial;
            lead.startColor=lead.endColor=i==0 ? new Color32(35,38,42,255) : new Color32(222,62,42,255);
            lead.positionCount=curve.Length;
            lead.startWidth=lead.endWidth=.0032f;
            lead.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            leads[i]=lead;
        }
        buzzer=gameObject.AddComponent<AudioSource>();
        buzzer.playOnAwake=false;
        buzzer.volume=.085f;
        float[] wave=new float[1200];
        for(int i=0;i<wave.Length;i++) wave[i]=Mathf.Sin(2*Mathf.PI*i/16);
        buzzer.clip=AudioClip.Create("Continuity",wave.Length,1,24000,false);
        buzzer.clip.SetData(wave,0);
        buzzer.loop=true;
        Refresh();
        PlaceLeads();
    }

    void BuildDisplay()
    {
        var face=DeckUI.Box(model,"MT-24",0,0,600,1030);
        face.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        face.localPosition=new Vector3(0,0,-.023f);
        face.localScale=Vector3.one*.0002f;
        var ink=UITheme.Main.ink;
        value=DeckUI.Label(face,"",0,264,422,130,101,ink);
        value.font=UITheme.Main.Numbers;
        value.enableAutoSizing=true;
        value.fontSizeMin=66;
        value.fontSizeMax=101;
        units=DeckUI.Label(face,"",0,164,438,65,40,ink);
        DeckUI.Label(face,"MT-24",0,416,350,64,42,DeckUI.Paper);
        string[] labels={"OFF","V","Ом",")))"};
        for(int i=0;i<4;i++)
        {
            float a=(i-1.5f)*53*Mathf.Deg2Rad;
            bool top=i==1 || i==2;
            DeckUI.Label(face,labels[i],(top?240:211)*Mathf.Sin(a),top?117:-55,96,44,36,
                top?ink:DeckUI.Paper);
        }
        DeckUI.Label(face,"COM",-106,-299,144,62,41,DeckUI.Paper);
        DeckUI.Label(face,"V",106,-299,128,62,41,DeckUI.Paper);
    }

    public void Interact()
    {
        var bag=InventoryManager.Instance;
        if(carried || !bag || !bag.AddItem(item)) return;
        carried=true;
        hitbox.enabled=false;
        bag.SelectSlot(System.Array.FindIndex(bag.slots,s=>s.item==item));
        transform.SetParent(eye.transform,false);
        if(mode==Mode.Off) mode=Mode.Voltage;
        Refresh();
    }

    public bool TryDrop()
    {
        if(!carried) return false;
        Vector3 forward=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
        var rotation=Quaternion.LookRotation(Vector3.down,forward);
        for(float reach=1.2f;reach>.45f;reach-=.12f)
        {
            var origin=eye.transform.position;
            var start=origin+forward*reach;
            if(Physics.Linecast(origin,start,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
            if(!Physics.Raycast(start,Vector3.down,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ||hit.normal.y<.99f ||hit.rigidbody) continue;
            var at=hit.point+Vector3.up*.026f;
            if(Physics.CheckBox(at+Vector3.up*.023f,new Vector3(.096f,.158f,.045f),rotation,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
            Disconnect();
            carried=false;
            transform.SetParent(null,false);
            transform.localScale=Vector3.one;
            transform.SetPositionAndRotation(at,rotation);
            model.gameObject.SetActive(true);
            hitbox.enabled=true;
            PlaceLeads();
            return true;
        }
        Warn("Нет места для прибора");
        return false;
    }

    bool Selected()
    {
        var bag=InventoryManager.Instance;
        return carried && bag && bag.enabled && bag.slots[bag.SelectedSlot].item==item &&
            player && player.enabled && Time.timeScale>0;
    }

    void Aim()
    {
        target=null;
        if(!Physics.Raycast(eye.transform.position,eye.transform.forward,out var hit,Reach,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
        if(hit.collider.TryGetComponent(out MeterPanel pad) &&
            pad.Target(hit.point,out targetRow,out targetSide)) target=pad;
    }

    // Only consume scrolling while testing a connector. Otherwise keep hotbar selection.
    public bool HandleInput(float scroll)
    {
        if(!Selected()) return false;
        Aim();
        bool capture=target || count>0;
        var mouse=Mouse.current;
        if(Keyboard.current?.rKey.wasPressedThisFrame==true || (capture && scroll!=0))
        {
            mode=(Mode)(((int)mode+(scroll<0?3:1))%4);
            noticeUntil=0;
            if(mode==Mode.Off) Disconnect();
        }
        if(mouse?.rightButton.wasPressedThisFrame==true) Disconnect();
        else if(mouse?.leftButton.wasPressedThisFrame==true) Connect();
        return capture;
    }

    void Connect()
    {
        if(mode==Mode.Off){Warn("Включите прибор");return;}
        if(count==2){Warn("Снимите щупы перед новым замером");return;}
        if(!target){Warn("Наведитесь на гнездо щита PDB");return;}
        if(count==0)
        {
            attached=target;
            row=targetRow;
            firstSide=targetSide;
        }
        else if(target!=attached || row!=targetRow || firstSide==targetSide)
        {
            Warn("Выберите второе гнездо той же пары");
            return;
        }
        noticeUntil=0;
        count++;
        if(count==2 && mode==Mode.Voltage)
            attached.GetComponentInParent<ServerRoom>()?.Measure(attached,row);
    }

    void Warn(string text)
    {
        notice=text;
        noticeUntil=Time.unscaledTime+1.8f;
    }

    void Disconnect()
    {
        attached=target=null;
        count=0;
        displayedCount=-1;
        noticeUntil=0;
        if(buzzer && buzzer.isPlaying) buzzer.Stop();
    }

    // During bench inspection the same instrument and probes rest on the work surface.
    bool onBench;
    public void BenchReading(Transform unit, int connected, float contactZ, bool fault)
    {
        if(!onBench)
        {
            Disconnect();
            onBench=true;
            model.gameObject.SetActive(true);
            dial.localRotation=Quaternion.Euler(0,0,-26.5f);
            units.text="Ом";
        }
        transform.localScale=Vector3.one*1.35f;
        transform.SetPositionAndRotation(unit.TransformPoint(-.69f,-.243f,1.02f),
            unit.rotation*Quaternion.Euler(90,0,0));
        value.text=connected==2 ? fault?"OL":"0.3" : "---";
        for(int i=0;i<2;i++)
        {
            var probe=probes[i];
            int side=i==0?-1:1;
            if(i<connected)
            {
                var tip=unit.TransformPoint(i==0 ? .152f : .085f,.267f,contactZ);
                var axis=unit.TransformDirection(i==0?-.47f:.47f,-1,.49f);
                probe.SetPositionAndRotation(tip,Quaternion.LookRotation(unit.forward,axis));
            }
            else
            {
                probe.localRotation=Quaternion.identity;
                probe.localPosition=new Vector3(side*.074f,.078f,0);
            }
            var a=model.TransformPoint(side*.021f,-.076f,-.033f);
            var b=probe.TransformPoint(0,-.144f,0);
            var bend=a-unit.forward*.1f+unit.up*.025f;
            var end=i<connected ? b-unit.right*.22f+unit.up*.065f : b-unit.forward*.1f;
            DrawLead(i,a,bend,end,b);
        }
    }

    public void LeaveBench()
    {
        if(!onBench) return;
        onBench=false;
        model.gameObject.SetActive(false);
        Disconnect();
        Refresh();
        PlaceLeads();
    }

    void LateUpdate()
    {
        if(!carried || onBench) return;
        bool visible=Selected();
        if(visible!=model.gameObject.activeSelf) model.gameObject.SetActive(visible);
        if(!visible){Disconnect();return;}
        // Keep the physical instrument inside the lower left of the view at different FOVs.
        float halfHeight=.29f*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
        float scale=Mathf.Min(1,eye.aspect/1.25f)*halfHeight/.2f;
        transform.localScale=Vector3.one*scale;
        transform.localPosition=new Vector3(-halfHeight*eye.aspect*.62f,-halfHeight*.38f,.32f);
        transform.localRotation=Quaternion.Euler(5,-11,5);
        if(count>0 && (!attached || Vector3.Distance(eye.transform.position,attached.transform.position)>Reach+.2f ||
            Vector3.Dot(eye.transform.forward,attached.transform.position-eye.transform.position)<.12f)) Disconnect();
        Refresh();
        PlaceLeads();
    }

    void Refresh()
    {
        float volts=count==2 ? -firstSide*attached.Voltage(row) : 0;
        if(displayedMode!=mode || displayedCount!=count || displayedVolts!=volts)
        {
            UpdateDisplay(volts);
            displayedMode=mode;
            displayedCount=count;
            displayedVolts=volts;
        }
        string action=Time.unscaledTime<noticeUntil ? notice :
            mode==Mode.Off ? "Прибор выключен" :
            count==2 ? "" :
            count==1 ? "Подключите красный щуп" :
            target ? "Подключите чёрный щуп" : "";
        string help=target || count>0 ? TestControls : Controls;
        if(action==lastAction && help==lastControls) return;
        lastAction=action;
        lastControls=help;
        Hint=action.Length==0 ? help : action+"\n"+help;
    }

    void UpdateDisplay(float volts)
    {
        dial.localRotation=Quaternion.Euler(0,0,(1.5f-(int)mode)*53);
        string reading=mode==Mode.Off?"":"---";
        string unit=mode switch { Mode.Voltage=>"V",Mode.Resistance=>"Ом",Mode.Continuity=>"Прозвонка",_=>"" };
        bool sound=false;
        if(count==2 && mode!=Mode.Off)
        {
            if(mode==Mode.Voltage)
            {
                reading=volts==0?"0.0":volts.ToString("0.0",CultureInfo.InvariantCulture);
            }
            else if(row!=MeterPanel.TestLoop)
            {
                reading="!";
                unit="Только «Цепь»";
            }
            else
            {
                reading=attached.CircuitOpen?"OL":"0.3";
                sound=mode==Mode.Continuity && !attached.CircuitOpen;
            }
        }
        if(sound!=buzzer.isPlaying){if(sound)buzzer.Play();else buzzer.Stop();}
        value.text=reading;
        units.text=unit;
    }

    void PlaceLeads()
    {
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            var probe=probes[i];
            if(i<count)
            {
                var pad=attached.transform;
                probe.SetPositionAndRotation(attached.Contact(row,-side*firstSide),
                    Quaternion.LookRotation(-pad.up,pad.forward));
            }
            else
            {
                probe.localRotation=Quaternion.identity;
                probe.localPosition=new Vector3(side*.074f,.078f,0);
            }
            Vector3 a=model.TransformPoint(side*.021f,-.076f,-.033f);
            Vector3 b=probe.TransformPoint(0,-.144f,0);
            Vector3 bend=a-model.up*.086f*model.lossyScale.x-model.forward*.023f;
            Vector3 end=i<count ? b-attached.transform.forward*.12f-Vector3.up*.32f :
                b-model.up*.063f*model.lossyScale.x;
            DrawLead(i,a,bend,end,b);
        }
    }

    void DrawLead(int i,Vector3 a,Vector3 bend,Vector3 end,Vector3 b)
    {
        for(int j=0;j<curve.Length;j++)
        {
            float t=(float)j/(curve.Length-1);
            float u=1-t;
            curve[j]=u*u*u*a+3*u*u*t*bend+3*u*t*t*end+t*t*t*b;
        }
        leads[i].SetPositions(curve);
    }

    static Sprite Icon()
    {
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
        var pixels=new Color32[4096];
        for(int y=5;y<59;y++)
        for(int x=14;x<50;x++)
        {
            Color32 c=new Color32(231,166,61,255);
            if(x>=18&&x<46&&y>=10&&y<55)c=new Color32(39,49,53,255);
            if(x>=21&&x<43&&y>=37&&y<51)c=new Color32(173,238,211,255);
            if((x-32)*(x-32)+(y-24)*(y-24)<60)c=new Color32(164,175,177,255);
            pixels[y*64+x]=c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    void OnDestroy()
    {
        if(buzzer && buzzer.clip) Destroy(buzzer.clip);
        if(!item) return;
        Destroy(item.icon.texture);
        Destroy(item.icon);
        Destroy(item);
    }
}
