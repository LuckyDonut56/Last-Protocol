using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using static PumpMesh;

public sealed class PumpService
{
    readonly ServerRoom room;
    readonly ServerRepair state;
    readonly Camera eye;
    readonly Transform station,tool;
    readonly TMP_Text hint;
    readonly GameObject hud;
    readonly AudioSource sound;
    readonly AudioClip hiss,grind,spin;
    public RectTransform View {get;}
    const float Axis=.398f, Depth=-.79f, Pitch=.012f;
    const int Switch=0, Supply=1, Return=2, Drain=3, Guard=4, Left=5, Right=6;
    readonly Transform[] targets=new Transform[7];
    readonly Transform[] feet=new Transform[2];
    Transform referenceLight;
    Transform motor,shaft,hub,needle,red,green;
    float leftHeight=3,rightHeight=-2;
    float busy,turn,pressure=1,zoom;
    int turning=-1;
    bool jam;

    public PumpService(ServerRoom owner,Camera camera,Transform hx,Transform reference,Mesh wrench)
    {
        room=owner;state=room.repair;eye=camera;station=hx;
        Build(reference,0);
        referenceLight=green;
        Build(hx,1);
        tool=new GameObject("Adjustment spanner",typeof(MeshFilter),typeof(MeshRenderer)).transform;
        tool.SetParent(hx,false);
        tool.GetComponent<MeshFilter>().sharedMesh=wrench;
        tool.GetComponent<MeshRenderer>().sharedMaterial=hx.GetComponent<MeshRenderer>().sharedMaterial;
        tool.gameObject.SetActive(false);
        View=DeckUI.Box(hx,"Pump framing",0,0,1.63f,1.03f);
        View.localPosition=new(0,.47f,-.84f);
        View.localRotation=Quaternion.Euler(6,0,0);
        View.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        hud=new GameObject("Pump controls",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        hud.transform.SetParent(room.transform,false);
        var canvas=hud.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=80;
        var scaler=hud.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);
        hint=DeckUI.Label(hud.transform,"",0,0,540,166,23,UITheme.Main.mint,TextAlignmentOptions.BottomRight);
        var rect=hint.rectTransform;
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.right;
        rect.anchoredPosition=new Vector2(-32,32);
        hud.SetActive(false);
        sound=hx.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        hiss=Effect("Pressure relief",1.24f,0);
        grind=Effect("Binding shaft",.43f,1);
        spin=Effect("Bearing",1.05f,2);
    }

    void Build(Transform hx,int id)
    {
        var b=new PumpMesh(hx,generated);
        var surface=hx.GetComponent<ThermalSurface>();
        surface.center=new(-.29f,Axis,Depth);
        surface.radii=new(.275f,.195f,.21f);
        var wheel=hx.Find("Valve "+id);
        var second=Object.Instantiate(wheel,hx,false);
        second.name="Return valve";
        for(int i=0;i<2;i++)
        {
            float x=i==0?-.556f:.556f;
            var w=i==0?wheel:second;
            w.localPosition=new(x,.695f,-.85f);
            w.localScale=Vector3.one*.57f;
            targets[Supply+i]=w;
            b.Disc(x,.695f,-.733f,.032f,.22f,Steel);
            b.Disc(x,.695f,-.765f,.062f,.044f,Black);
            b.Part("Valve stem",hx,0,0,0);
            b.Box(0,.094f,-.03f,.027f,.042f,.019f,White);
            b.Part("Valve index",w,0,.106f,-.019f);
            b.Box(0,.055f,-.029f,.019f,.041f,.012f,Brass);
            b.Part("Position mark",hx,x,.798f,-.846f);
        }
        // Fixed pump casing and flanges.
        b.Box(0,.155f,Depth,1.26f,.022f,.33f,Black);
        b.Box(.408f,.225f,Depth,.344f,.137f,.218f,Steel);
        b.Disc(.404f,Axis,Depth,.162f,.344f,White,40,true);
        b.Disc(.404f,Axis,-.924f,.131f,.07f,Black);
        b.Disc(.404f,Axis,-.963f,.111f,.025f,Steel);
        b.Disc(.404f,Axis,-.982f,.077f,.026f,White);
        for(int j=0;j<8;j++){
            float a=j*Mathf.PI/4;
            b.Disc(.404f+.094f*Mathf.Cos(a),Axis+.094f*Mathf.Sin(a),-.981f,.012f,.02f,Black,6);
        }
        b.Disc(.215f,Axis,Depth,.129f,.053f,Steel,32,true);
        b.Disc(.17f,Axis,Depth,.042f,.116f,Steel,24,true);
        b.Disc(.57f,.265f,-.935f,.034f,.07f,Brass,6);
        b.Box(.57f,.224f,-.935f,.032f,.08f,.034f,Steel);
        // Control box, rotary isolator and pressure dial.
        b.Box(0,.712f,-.778f,.705f,.208f,.128f,White);
        b.Box(0,.712f,-.846f,.678f,.184f,.012f,Black);
        b.Disc(-.221f,.712f,-.859f,.076f,.019f,Steel);
        b.Disc(.207f,.712f,-.859f,.087f,.024f,Steel);
        b.Disc(.207f,.712f,-.873f,.074f,.01f,White);
        for(int j=-12;j<=12;j++){
            float a=j*11*Mathf.Deg2Rad;
            b.Box(.207f-.06f*Mathf.Sin(a),.712f+.06f*Mathf.Cos(a),-.88f,.0026f,j%3==0?.017f:.008f,.003f,j<-8?0xc63821:Black,j*11);
        }
        b.Disc(0,.712f,-.864f,.038f,.024f,Steel);
        b.Part("Volute and manifold",hx,0,0,0);
        b.Disc(0,0,0,.027f,.012f,0xff4935);
        red=b.Part("Trip",hx,0,.712f,-.88f);red.gameObject.SetActive(false);
        b.Disc(0,0,0,.027f,.012f,0x6affbc);
        green=b.Part("Run",hx,0,.712f,-.88f);
        green.gameObject.SetActive(false);
        b.Disc(0,0,0,.061f,.05f,Black);
        b.Box(0,0,-.038f,.036f,.119f,.035f,0x41494b);
        b.Box(0,.041f,-.057f,.02f,.024f,.005f,Mint);
        targets[Switch]=b.Part("Drive isolator",hx,-.221f,.712f,-.89f);
        b.Box(0,.022f,0,.0045f,.069f,.003f,0xb33522);
        b.Disc(0,0,0,.009f,.009f,Black);
        needle=b.Part("Pressure",hx,.207f,.712f,-.887f);
        needle.localRotation=Quaternion.Euler(0,0,-54);
        b.Box(0,0,0,.083f,.024f,.032f,Brass);
        b.Disc(0,0,-.018f,.012f,.008f,Black,6);
        targets[Drain]=b.Part("Bleed",hx,.57f,.265f,-.988f);

        b.Disc(0,0,0,.125f,.441f,White,40,true);
        for(int j=0;j<14;j++)b.Disc(-.191f+j*.028f,0,0,.137f,.012f,White,40,true);
        b.Disc(-.237f,0,0,.134f,.044f,Black,36,true);
        b.Disc(.218f,0,0,.126f,.036f,Steel,36,true);
        b.Disc(.268f,0,0,.037f,.086f,Steel,24,true);
        motor=b.Part("Electric motor",hx,-.29f,Axis,Depth);
        for(int i=0;i<2;i++)
        {
            float x=-.45f+i*.32f;
            b.Box(0,0,0,.119f,.128f,.145f,Steel);
            b.Box(0,.047f,0,.15f,.028f,.18f,Black);
            feet[i]=b.Part("Saddle",hx,x,.216f,Depth);
            b.Disc(0,0,.035f,.055f,.115f,Black);
            b.Disc(0,0,-.019f,.045f,.017f,Steel);
            b.Disc(0,0,-.044f,.032f,.041f,Brass,6);
            b.Box(0,.016f,-.066f,.006f,.02f,.003f,Black);
            targets[Left+i]=b.Part("Adjuster",hx,x,.217f,-.917f);
        }
        for(int i=0;i<2;i++)
        {
            b.Disc(0,0,0,.084f,.064f,Black,36,true);
            b.Disc(0,0,0,.086f,.045f,Steel,36,true);
            b.Box(0,0,-.086f,.064f,.025f,.005f,Black);
            b.Box(0,0,-.09f,.064f,.01f,.005f,White);
            b.Box(0,.085f,0,.064f,.005f,.012f,White);
            if(i==0)shaft=b.Part("Motor coupling",motor,.329f,0,0);
            else hub=b.Part("Pump coupling",hx,.118f,Axis,Depth);
        }
        b.Box(0,0,0,.274f,.221f,.036f,0x3a4246);
        b.Box(0,.111f,.115f,.274f,.022f,.26f,White);
        b.Box(0,-.105f,0,.274f,.014f,.047f,Steel);
        for(int j=-4;j<=4;j++)b.Box(j*.026f,0,-.019f,.012f,.123f,.004f,Black);
        foreach(float x in new[]{-.115f,.115f})b.Disc(x,.085f,-.02f,.01f,.009f,Steel,6);
        targets[Guard]=b.Part("Coupling guard",hx,.077f,Axis,-.93f);
    }

    int Pick(Ray ray)
    {
        for(int i=0;i<targets.Length;i++)
        {
            var t=targets[i];
            if(!t.gameObject.activeSelf)continue;
            var plane=new Plane(station.forward,t.position);
            if(!plane.Raycast(ray,out float d))continue;
            var p=station.InverseTransformVector(ray.GetPoint(d)-t.position);
            if(i==Guard){
                if(Mathf.Abs(p.x)<.14f && Mathf.Abs(p.y)<.13f)return i;
            }
            else if(p.magnitude<(i is Supply or Return?.132f:i==Switch?.082f:.063f))return i;
        }
        return -1;
    }

    string ActionFor(int i)
    {
        if(!state.stopped)return i==Switch?"Отключить привод":null;
        if(state.aligned && !state.uncovered && state.valves==0)return i==Switch?"Включить привод":null;
        if(i is Supply or Return && !state.uncovered)
        {
            bool shut=(state.valves & (1<<(i-Supply)))!=0;
            if(shut==state.aligned)return shut?"Открыть вентиль":"Закрыть вентиль";
        }
        if(i==Drain && state.valves==3 && !state.drained)return "Сбросить давление";
        if(i==Guard && state.drained && !state.aligned && !state.uncovered)return "Снять кожух";
        if(state.uncovered && !state.aligned && i is Left or Right){
            if(!room.HasWrench)return "Нужен гаечный ключ";
            return (state.mounts & (1<<(i-Left)))==0?"Ослабить крепление":state.mounts==3?"Регулировка":null;
        }
        return null;
    }

    void Use(int i,bool reverse)
    {
        if(ActionFor(i)==null || busy>0)return;
        if(i>=Left && !room.HasWrench)return;
        if(i>=Left && state.mounts==3 && (i==Left?state.left:state.right)==(reverse?-4:4))return;
        if(reverse && (i<Left || state.mounts!=3))return;
        room.Click();
        busy=.28f;
        switch(i)
        {
            case Switch:
                state.stopped=!state.stopped;
                if(!state.stopped)room.SetFlow(false);
                break;
            case Supply:case Return:
                state.valves^=1<<(i-Supply);
                if(state.valves==3)room.SetFlow(true);
                if(state.aligned)state.drained=false;
                busy=.59f;
                break;
            case Drain:
                state.drained=true;busy=1.24f;sound.PlayOneShot(hiss);break;
            case Guard:
                state.uncovered=true;break;
            default:
                turning=i;
                turn=reverse?1:-1;
                if(state.mounts==3)state.Adjust(i-Left,reverse?-1:1);
                else state.mounts|=1<<(i-Left);
                break;
        }
    }

    void TestRotation()
    {
        if(!state.uncovered || busy>0)return;
        if(state.aligned){
            state.uncovered=false;
            room.Click();busy=.3f;return;
        }
        if(state.mounts!=3)return;
        jam=!state.Centered;
        state.aligned=!jam;
        busy=jam?.43f:1.05f;
        sound.PlayOneShot(jam?grind:spin);
    }

    public void Exit()
    {
        hud.SetActive(false);
        tool.gameObject.SetActive(false);
        zoom=0;
    }

    public void Tick(bool active)
    {
        float dt=Time.unscaledDeltaTime;
        busy=Mathf.Max(0,busy-dt);
        if(busy==0){turning=-1;jam=false;}
        bool running=room.Stage>=ServerRoom.Phase.Aligned;
        bool fault=room.Stage==ServerRoom.Phase.Cooling && !state.stopped;
        referenceLight.gameObject.SetActive(room.Stage>=ServerRoom.Phase.Cooling);
        red.gameObject.SetActive(fault);
        green.gameObject.SetActive(running);
        pressure=Mathf.MoveTowards(pressure,state.drained?0:1,dt*.85f);
        needle.localRotation=Quaternion.Euler(0,0,132-186*pressure);
        void Rotate(Transform t,float angle,float speed)
        {
            t.localRotation=Quaternion.RotateTowards(t.localRotation,Quaternion.Euler(0,0,angle),dt*speed);
        }
        leftHeight=Mathf.MoveTowards(leftHeight,state.left,dt*4);
        rightHeight=Mathf.MoveTowards(rightHeight,state.right,dt*4);
        Rotate(targets[Switch],state.stopped?90:0,410);
        Rotate(targets[Drain],state.drained && !state.uncovered && !state.aligned && busy>0?90:0,400);
        for(int i=0;i<2;i++){
            Rotate(targets[Supply+i],(state.valves&(1<<i))!=0?135:0,240);
            float offset=Pitch*(i==0?leftHeight:rightHeight);
            var nut=targets[Left+i];
            feet[i].localPosition=new(nut.localPosition.x,.216f+offset*.5f,Depth);
            feet[i].localScale=new(1,1+offset/.128f,1);
            nut.localPosition=new(nut.localPosition.x,.217f,(state.mounts&(1<<i))!=0 && !state.aligned?-.928f:-.917f);
            nut.localRotation=Quaternion.Euler(0,0,-45*(i==0?leftHeight:rightHeight));
        }
        var guard=targets[Guard];
        guard.gameObject.SetActive(!state.uncovered);
        float tilt=Mathf.Atan2(Pitch*(rightHeight-leftHeight),.32f)*Mathf.Rad2Deg;
        float vibration=running?.0012f*Mathf.Sin(Time.time*79):0;
        motor.localPosition=new(-.29f,Axis+Pitch*(leftHeight+rightHeight)*.5f+vibration,Depth);
        motor.localRotation=Quaternion.Euler(0,0,tilt);
        float phase=jam?17*Mathf.Sin(busy*7.3f):state.aligned && state.uncovered?360*(1-Mathf.Pow(busy/1.05f,2)):0;
        shaft.localRotation=Quaternion.Euler(phase,0,0);
        hub.localRotation=state.aligned?shaft.localRotation:Quaternion.identity;
        if(!active)return;
        hud.SetActive(true);
        zoom=Mathf.MoveTowards(zoom,state.uncovered?1:0,dt*2);
        float t=Mathf.SmoothStep(0,1,zoom);
        View.sizeDelta=Vector2.Lerp(new(1.63f,1.03f),new(1.43f,.74f),t);
        View.localPosition=Vector3.Lerp(new(0,.47f,-.84f),new(-.055f,.347f,-.875f),t);
        int hit=Mouse.current==null?-1:Pick(eye.ScreenPointToRay(Mouse.current.position.ReadValue()));
        string label=ActionFor(hit);
        tool.gameObject.SetActive(turning>=Left);
        if(turning>=Left){
            tool.localPosition=targets[turning].localPosition+Vector3.back*.061f;
            tool.localRotation=Quaternion.Euler(0,0,(turning==Left?-64:64)+turn*(.5f-busy/.28f)*45)*Quaternion.Euler(-90,0,0);
            tool.localScale=Vector3.one*.81f;
            tool.localPosition-=tool.localRotation*Vector3.forward*.16f;
        }
        string prompt=label==null?"":label=="Нужен гаечный ключ"?label+"\n":
            label=="Регулировка"?"ЛКМ — по часовой\nПКМ — против часовой\n":"ЛКМ — "+label+"\n";
        if(state.uncovered && state.mounts==3)prompt+=state.aligned?"E — вернуть кожух\n":"E — проверить вращение\n";
        hint.text=(busy>0?"":prompt)+"Esc — выйти";
        if(busy>0)return;
        if(Keyboard.current?.eKey.wasPressedThisFrame==true)TestRotation();
        else if(Mouse.current?.leftButton.wasPressedThisFrame==true)Use(hit,false);
        else if(Mouse.current?.rightButton.wasPressedThisFrame==true)Use(hit,true);
    }

    static AudioClip Effect(string name,float seconds,int kind)
    {
        const int rate=24000;
        float[] data=new float[(int)(rate*seconds)];
        var rng=new System.Random(184);
        float smooth=0;
        for(int i=0;i<data.Length;i++){
            float u=(float)i/data.Length;
            float noise=(float)rng.NextDouble()*2-1;
            smooth+=.14f*(noise-smooth);
            float wave=kind==0?(noise-smooth)*.13f:kind==1?
                (.19f*noise+.15f*Mathf.Sin(i*.101f))*(.6f+.4f*Mathf.Sin(i*.005f)):
                smooth*.21f+.045f*Mathf.Sin(i*.052f*(1-.48f*u));
            data[i]=wave*Mathf.Min(1,i*.004f)*(1-u);
        }
        var clip=AudioClip.Create(name,data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    public void Dispose()
    {
        Object.Destroy(hiss);Object.Destroy(grind);Object.Destroy(spin);
        foreach(var mesh in generated)Object.Destroy(mesh);
    }
    readonly System.Collections.Generic.List<Mesh> generated=new();
}
