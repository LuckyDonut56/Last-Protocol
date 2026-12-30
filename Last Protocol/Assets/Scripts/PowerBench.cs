using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// All targets are in cassette coordinates. The bench itself has a nonuniform scale.
public sealed class PowerBench
{
    readonly ServerRoom room;
    readonly ServerRepair state;
    readonly Camera eye;
    readonly Transform unit,cover,board,oldBoard,driver;
    readonly Transform[] screws=new Transform[4];
    readonly TMP_Text hint;
    readonly GameObject hud;
    readonly Material finish;
    readonly Vector3 lidRest=new(.734f,-.67f,0);
    readonly Vector3 boardRest=new(-.69f,-.503f,-.425f);
    readonly float[] ports={.285f,.659f,1.105f};
    readonly string[] names={"FL-01","PM-24","VR-01"};
    readonly string[] results={"FL-01   0.3 Ом","PM-24   OL • обрыв","VR-01   0.3 Ом"};
    public RectTransform View { get; }
    Multimeter meter;
    int node=-1,connected;
    Transform moving;
    Vector3 from,to;
    float start,duration;
    bool turning;
    string notice;
    float until;

    public PowerBench(ServerRoom room,Camera eye,Transform unit,MeterPanel panel,
        Mesh lidMesh,Mesh screwMesh,Mesh powerMesh,Mesh driverMesh)
    {
        this.room=room;
        state=room.repair;
        this.eye=eye;
        this.unit=unit;
        finish=unit.GetComponent<MeshRenderer>().sharedMaterial;
        var hit=unit.gameObject.AddComponent<BoxCollider>();
        hit.center=new Vector3(0,.044f,.736f);
        hit.size=new Vector3(.63f,.712f,1.52f);
        var front=Part("Face 5",panel.GetComponent<MeshFilter>().sharedMesh,unit);
        MeterPanel.AddLabels(front,5);
        cover=Part("Top cover",lidMesh,unit);
        for(int i=0;i<4;i++)
        {
            screws[i]=Part("Captive screw "+i,screwMesh,cover);
            screws[i].localPosition=new Vector3(i%2==0?-.268f:.268f,.401f,i<2?.194f:1.45f);
        }
        board=Part("PM-24",powerMesh,unit);
        oldBoard=Part("Removed PM-24",powerMesh,unit);
        oldBoard.localPosition=boardRest;
        oldBoard.gameObject.SetActive(false);
        driver=Part("Driver",driverMesh,unit);
        driver.gameObject.SetActive(false);
        for(int i=0;i<3;i++)
        {
            Mark(i==1?board:unit,i);
            if(i==1) Mark(oldBoard,i);
        }

        // Empty framing plane for DeviceScreen. No screen covers the parts.
        View=DeckUI.Box(unit,"Inspection framing",0,0,2.38f,2.01f);
        View.localPosition=new Vector3(.045f,.21f,.73f);
        View.localRotation=Quaternion.Euler(68,0,0);
        View.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        hud=new GameObject("Bench controls",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        hud.transform.SetParent(room.transform,false);
        var canvas=hud.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=80;
        var scaler=hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);
        var strip=DeckUI.Panel(hud.transform,"Action",0,0,1060,55,new Color32(9,24,28,234));
        strip.anchorMin=strip.anchorMax=new Vector2(.5f,0);
        strip.anchoredPosition=Vector2.up*49;
        hint=DeckUI.Label(strip,"",0,0,1000,48,25,DeckUI.Paper);
        hint.enableAutoSizing=true;
        hint.fontSizeMin=17;
        hint.fontSizeMax=25;
        hud.SetActive(false);
    }

    Transform Part(string name,Mesh mesh,Transform parent)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=finish;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    public void MarkSpare(Transform mount)=>Mark(mount,1);

    // InventoryManager instantiates the active child of this hidden holder.
    // The handheld model shares the meshes but has no bench colliders or controls.
    public GameObject HeldTemplate(Transform hand)
    {
        var holder=new GameObject("Carried equipment");
        holder.SetActive(false);
        holder.transform.SetParent(room.transform,false);
        var root=new GameObject("Power supply 5").transform;
        root.SetParent(holder.transform,false);
        var body=Part("Case",unit.GetComponent<MeshFilter>().sharedMesh,root);
        body.localScale=Vector3.one*.155f;
        body.localPosition=hand.InverseTransformPoint(eye.transform.TransformPoint(.153f,-.132f,.39f));
        body.localRotation=Quaternion.Inverse(hand.rotation)*eye.transform.rotation*Quaternion.Euler(-7,-23,0);
        Object.Instantiate(unit.Find("Face 5"),body,false);
        Object.Instantiate(cover,body,false);
        return root.gameObject;
    }

    void Mark(Transform parent,int i)
    {
        var tag=DeckUI.Box(parent,names[i],0,0,500,130);
        tag.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        tag.localScale=Vector3.one*.0004f;
        tag.localRotation=Quaternion.Euler(90,0,0);
        tag.localPosition=new Vector3(-.06f,.256f,ports[i]);
        DeckUI.Label(tag,names[i],0,0,500,130,91,DeckUI.Paper);
    }

    public void Place()=>unit.gameObject.SetActive(true);
    public void Remove()=>unit.gameObject.SetActive(false);

    void Disconnect()
    {
        connected=0;
        node=-1;
    }

    public void Exit()
    {
        FinishMotion();
        Disconnect();
        if(meter) meter.LeaveBench();
        meter=null;
        hud.SetActive(false);
        until=0;
    }

    void Move(Transform part,Vector3 end,bool screw=false)
    {
        moving=part;
        from=part.localPosition;
        to=end;
        turning=screw;
        start=Time.unscaledTime;
        duration=screw ? .43f : .55f;
        room.Click();
    }

    void FinishMotion()
    {
        if(!moving) return;
        moving.localPosition=to;
        moving.localRotation=Quaternion.identity;
        driver.gameObject.SetActive(false);
        moving=null;
    }

    void Animate()
    {
        float t=Mathf.Clamp01((Time.unscaledTime-start)/duration);
        float u=Mathf.SmoothStep(0,1,t);
        if(turning)
        {
            moving.localPosition=Vector3.Lerp(from,to,u);
            moving.localRotation=Quaternion.Euler(0,(state.Replaced?1:-1)*1080*u,0);
            driver.gameObject.SetActive(true);
            driver.localPosition=moving.localPosition+Vector3.up*.015f;
            driver.localRotation=moving.localRotation;
        }
        else
        {
            // Lift clear of the rim before crossing it, then lower to the mat.
            float high=Mathf.Max(from.y,to.y)+.22f;
            var up=new Vector3(from.x,high,from.z);
            var across=new Vector3(to.x,high,to.z);
            moving.localPosition=t<.25f?Vector3.Lerp(from,up,t*4):
                t<.7f?Vector3.Lerp(up,across,Mathf.SmoothStep(0,1,(t-.25f)/.45f)):
                Vector3.Lerp(across,to,(t-.7f)/.3f);
        }
        if(t>=1)
        {
            FinishMotion();
            if(state.Assembled) room.Close();
        }
    }

    Vector3 At(Ray ray,float y)
    {
        var p=unit.InverseTransformPoint(ray.origin);
        var d=unit.InverseTransformVector(ray.direction);
        return Mathf.Abs(d.y)<.001f?Vector3.positiveInfinity:p+d*((y-p.y)/d.y);
    }

    static bool Over(Vector3 p,float x,float z,float w,float d) =>
        Mathf.Abs(p.x-x)<w/2 && Mathf.Abs(p.z-z)<d/2;

    void Notify(string message)
    {
        notice=message;
        until=Time.unscaledTime+1.6f;
    }

    public void Tick()
    {
        if(!hud.activeSelf)
        {
            hud.SetActive(true);
            meter=room.Meter;
        }
        var mouse=Mouse.current;
        if(mouse==null) return;
        string action;
        if(moving)
        {
            Animate();
            action=turning?"Винт крышки":"Перемещение детали";
        }
        else
        {
            if(mouse.rightButton.wasPressedThisFrame) {Disconnect();until=0;}
            bool click=mouse.leftButton.wasPressedThisFrame;
            if(click) until=0;
            Ray ray=eye.ScreenPointToRay(mouse.position.ReadValue());
            action=state.Open?Inside(ray,click):Outside(ray,click);
        }
        if(!room.Inspecting) return;
        if(meter && state.Open && !state.Replaced && !state.Empty)
            meter.BenchReading(unit,connected,node<0?0:ports[node],node==1);
        else if(meter) meter.LeaveBench();
        hint.text=(Time.unscaledTime<until?notice:action)+"      •      Esc — выйти";
    }

    string Outside(Ray ray,bool click)
    {
        bool onLid=Over(At(ray,.4f),0,.82f,.62f,1.37f);
        if(!state.Replaced && state.Loose==15)
        {
            if(click && onLid) {state.LiftCover();Move(cover,lidRest);}
            return "ЛКМ — снять крышку";
        }
        if(!room.HasDriver) return "Нужна отвёртка из криоотсека";
        for(int i=0;i<4;i++)
        {
            bool loose=(state.Loose & (1<<i))!=0;
            if(loose!=state.Replaced) continue;
            var p=screws[i].localPosition;
            if(Vector3.Distance(At(ray,p.y),p)>.063f) continue;
            if(click)
            {
                state.Turn(i);
                p.y=state.Replaced ? .401f : .444f;
                Move(screws[i],p,true);
            }
            return state.Replaced?"ЛКМ — затянуть винт":"ЛКМ — открутить винт";
        }
        return state.Replaced?"Затяните четыре винта крышки":"Открутите четыре винта крышки";
    }

    string Inside(Ray ray,bool click)
    {
        if(state.Replaced)
        {
            if(click && Over(At(ray,.4f+lidRest.y),lidRest.x,.82f,.64f,1.38f))
            {
                state.CloseCover();
                Move(cover,Vector3.zero);
            }
            return "ЛКМ по крышке справа — установить";
        }
        if(state.Empty)
        {
            if(!room.HasSpare) return "Запасной модуль в шкафу инженера на палубе 02";
            if(click && Over(At(ray,.192f),0,.81f,.5f,.44f) && room.Replace())
            {
                state.Install();
                board.gameObject.SetActive(true);
                board.localPosition=new Vector3(-.67f,.06f,0);
                Move(board,Vector3.zero);
            }
            return "ЛКМ по гнезду — установить запасной PM-24";
        }
        if(!meter) return "Нужен мультиметр со стола инженера на палубе 02";
        var contact=At(ray,.266f);
        for(int i=0;i<3;i++)
        {
            if(!Over(contact,.1185f,ports[i],.14f,.087f)) continue;
            bool black=contact.x>.1185f;
            if(click)
            {
                if(black) {node=i;connected=1;room.Click();}
                else if(node==i && connected==1)
                {
                    connected=2;
                    state.TestNode(i);
                    room.Click();
                    Notify(results[i]);
                }
                else Notify("Сначала подключите чёрный щуп к этой плате");
            }
            if(node==i && connected==2) return results[i]+"   ПКМ — снять щупы";
            return names[i]+(black?"   ЛКМ — чёрный щуп":"   ЛКМ — красный щуп");
        }
        if(connected!=0) return (connected==1?"Подключите красный щуп":results[node])+"   ПКМ — снять щупы";
        if(state.Tested==7)
        {
            if(click && Over(At(ray,.29f),0,.81f,.5f,.434f))
            {
                state.Extract();
                board.gameObject.SetActive(false);
                oldBoard.gameObject.SetActive(true);
                oldBoard.localPosition=Vector3.zero;
                Move(oldBoard,boardRest);
            }
            return "Обрыв в PM-24   ЛКМ по средней плате — извлечь";
        }
        for(int i=0;i<3;i++)
            if((state.Tested & (1<<i))!=0 && Over(At(ray,.275f),0,ports[i]+.13f,.49f,.33f))
                return results[i]+"   Проверьте остальные платы";
        return "Проверьте три платы   ЛКМ по гнёздам — сначала чёрный, затем красный щуп";
    }
}
