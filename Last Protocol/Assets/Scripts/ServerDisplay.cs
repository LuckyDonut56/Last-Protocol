using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ServerRoom.Phase;
using static ServerPoint.Kind;

public sealed class ServerDisplay
{
    readonly ServerRoom room;
    readonly ServerRepair state;
    readonly RectTransform terminal,bench,pump,core;
    RectTransform page;
    bool powered,log;
    int selected=-1;
    static readonly Color ink=new Color32(10,30,35,255),panel=new Color32(25,57,62,255),
        mint=new Color32(153,237,207,255), amber=new Color32(255,198,108,255),paper=new Color32(232,242,236,255);

    public ServerDisplay(ServerRoom owner,Transform monitor,Transform desk,Transform motor,Transform hub)
    {
        room=owner; state=room.repair;
        var tilt=Quaternion.Euler(8,0,0);
        terminal=Surface(monitor,tilt*new Vector3(0,0,-.146f),tilt,1.18f);
        bench=Surface(desk,new Vector3(0,1.115f,0),Quaternion.Euler(90,0,0),1.18f);
        pump=Surface(motor,new Vector3(0,1.1f,-.94f),Quaternion.identity,1.29f);
        core=Surface(hub,new Vector3(0,1.966f,-.89f),Quaternion.identity,.99f);
        core.sizeDelta=new Vector2(1200,354);
        Refresh();
    }

    static RectTransform Surface(Transform parent,Vector3 pos,Quaternion rot,float width)
    {
        var r=DeckUI.Box(parent,"Service screen",0,0,1200,736);
        r.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        r.localPosition=pos;
        r.localRotation=rot;
        r.localScale=Vector3.one*(width/1200);
        r.gameObject.AddComponent<GraphicRaycaster>().enabled=false;
        return r;
    }

    public RectTransform Screen(ServerPoint.Kind kind)=>kind switch
    {
        ServerPoint.Kind.Bench=>bench,Pump=>pump,_=>terminal
    };

    public void Tick()
    {
        if(powered!=room.HasPower) Refresh();
    }

    void Begin(RectTransform screen,bool active)
    {
        screen.GetComponent<GraphicRaycaster>().enabled=active;
        if(screen.childCount>0)
        {
            var old=screen.GetChild(screen.childCount-1).gameObject;
            old.SetActive(false);
            UnityEngine.Object.Destroy(old);
        }
        page=DeckUI.ScreenPanel(screen,ink);
        page.name="Service content";
    }

    TMP_Text Text(string value,float x,float y,float width,float size,Color color,float height=66,bool center=false)
    {
        var t=DeckUI.Label(page,value,x,y,width,height,size,color,center?TextAlignmentOptions.Center:TextAlignmentOptions.Left);
        t.textWrappingMode=TextWrappingModes.Normal;
        t.enableAutoSizing=true;
        t.fontSizeMin=size*.77f;t.fontSizeMax=size;
        return t;
    }
    void Bar(float x,float y,float width,float height,Color color)
    {
        DeckUI.Panel(page,"Line",x,y,width,height,color);
    }
    void Button(string text,float x,float y,float width,Action action,bool primary=false)
    {
        Color fill=primary?mint:panel;
        var r=DeckUI.Panel(page,text,x,y,width,76,fill);
        TabletInteraction.Bind(r.GetComponent<Image>(),()=>{
            state.feedback="";
            room.Click();
            action();
            Refresh();
        },fill);
        var t=DeckUI.Label(r,text,0,0,width-16,68,31,primary?ink:paper);
        t.enableAutoSizing=true;t.fontSizeMin=22;t.fontSizeMax=31;
        t.textWrappingMode=TextWrappingModes.Normal;
    }
    void Header(string title)
    {
        Text(title,-74,297,950,42,mint);
        Bar(0,238,1100,2,panel);
        Button("Закрыть",456,300,190,room.Close);
    }
    public void Refresh()
    {
        powered=room.HasPower;
        if(!room.Inspecting) {log=false;state.feedback="";}
        bool work=room.Inspecting && room.View==ServerPoint.Kind.Bench;
        bool align=room.Inspecting && room.View==Pump;
        bench.gameObject.SetActive(work);
        pump.gameObject.SetActive(align);
        Begin(core,false);
        Text(room.Stage==Online?"КОМПЛЕКС В СЕТИ":room.Stage==Ready?"РАЗРЕШЁН ПУСК":"РЕЗЕРВ",0,0,1160,101,
            room.Stage==Online?mint:amber,230,true);
        Begin(terminal,room.Inspecting && room.View==Terminal);
        TerminalPage();
        if(work){ Begin(bench,true);Workbench(); }
        if(align){ Begin(pump,true);Alignment(); }
    }

    void TerminalPage()
    {
        Header(log?"Журнал событий   /   до аварии":"Серверная   /   диагностика");
        if(log)
        {
            string[] lines={
                "03:17:52    Запрос научного архива",
                "03:18:03    Вход в систему • капитан Орлов",
                "03:21:46    Экспорт спектральных данных",
                "03:22:11    Передача прервана",
                "03:22:12    Доступ к архиву ограничен",
                "03:24:57    Открыта дверь двигательной",
                "03:31:08    Зарегистрирован удар"};
            for(int i=0;i<lines.Length;i++)Text(lines[i],0,179-i*60,1096,32,paper);
            Button("К диагностике",-325,-296,450,()=>log=false);
            return;
        }
        var phase=room.Stage;
        void Row(string name,string value,int i,bool ok)
        {
            float y=176-i*75;
            Text(name,-284,y,530,32,paper);
            Text(value,268,y,570,32,ok?mint:amber);
        }
        bool supply=phase>=Installed && room.BothOn;
        Row("Ввод сети",powered?"Питание восстановлено":"Резерв • ждём реактор",0,powered);
        Row("Распределение",!powered?"Нет данных":room.MainOff && room.Isolated?"Оба щита отключены":room.MainOff?"PDB-01 отключён":room.Isolated?"PDB-02 отключён":supply?"Норма":"Ошибка питания",1,supply);
        Row("Охлаждение",phase<Cooling?"Нет данных":phase==Cooling?"Малый расход • контур B":"Норма",2,phase>=Aligned);
        Row("Вычисления",phase==Online?"Все стойки в сети":phase==Starting?$"Загрузка {room.BootCount} / 6":"Остановлены",3,phase==Online);
        string detail=phase switch
        {
            Waiting=>"Сначала выполните самопроверку комплекса.",
            Electrical when !room.Measured && !room.Isolated=>"Сравните вход и выход каждого блока. Мультиметр оставлен в общей каюте на палубе 02.",
            Cooling when !room.Scanned && room.ImagerDocked=>"Сравните приводы тепловизором. Он в шкафу инженера у ноутбука в общей каюте на палубе 02.",
            Cooling when !room.Scanned=>"Защита остановила запуск. Сравните температуру приводов тепловизором.",
            Cooling=>"Перед разборкой перекройте контур. Гаечный ключ лежит на верстаке у входа.",
            Online=>"Архив восстановлен. Доступен журнал событий.",
            _=>room.Objective
        };
        Text(powered?detail:"Для диагностики требуется полное питание.",0,-164,1090,29,paper,113);
        if(!powered)return;
        if(phase==Online)Button("Журнал событий",-254,-292,590,()=>log=true,true);
        else if(phase==Waiting || phase==Installed && room.BothOn || phase==Aligned)
            Button(phase==Waiting?"Начать диагностику":phase==Aligned?"Проверить контуры":"Пробный запуск",-254,-292,590,room.Test,true);
    }

    void Workbench()
    {
        Header("Верстак   /   блок 05");
        if(!state.open || state.replaced)
        {
            Bar(0,5,1000,376,panel);
            bool done=state.replaced && state.screws==15;
            string info=done?"Сборка завершена":!room.HasDriver?"Нужна отвёртка":state.replaced?"Затяните винты крышки":"Открутите четыре винта";
            Text(info,0,40,770,40,paper,94,true);
            Text("PDB-02     /     24 V",0,-38,680,28,mint,60,true);
            for(int i=0;i<4;i++)
            {
                int id=i;
                if((state.screws&(1<<i))==0)
                    Button(" + ",i%2==0?-425:425,i<2?132:-122,88,()=>{
                        if(room.HasDriver)state.Screw(id);
                        else state.feedback="Нужна отвёртка из криоотсека.";
                    },true);
            }
            if(done)Button("Забрать блок",-302,-295,492,()=>{if(!room.Collect())state.feedback="Освободите слот инвентаря.";},true);
        }
        else
        {
            Text("Стенд прозвонки   /   выберите узел для проверки",0,179,1090,33,paper);
            string[] names={"Фильтр","Силовой модуль","Стабилизатор"};
            Bar(0,50,836,7,mint);
            for(int i=0;i<3;i++)
            {
                int id=i;
                float x=(i-1)*378;
                Button(names[i],x,50,335,()=>{
                    if(!room.HasMeter){state.feedback="Подключите мультиметр из общей каюты.";return;}
                    selected=id;
                    state.tested|=1<<id;
                },selected==id);
                Text((state.tested&(1<<i))==0?"—":i==1?"OL":"0.3 Ом",x,-40,320,36,i==1?amber:mint,72,true);
            }
            if(selected>=0)
            {
                Text(room.HasSpare?"Запасной модуль подключён к стенду.":"Силовой модуль в шкафу инженера у ноутбука в общей каюте на палубе 02.",0,-146,1090,29,paper);
                Button("Заменить выбранный узел",-245,-292,610,()=>{
                    if(selected!=1)state.feedback="Узел исправен. Проверьте остальные.";
                    else if(room.Replace())state.replaced=true;
                    else state.feedback="Нужен модуль из шкафа инженера на палубе 02.";
                },true);
            }
        }
        Text(state.feedback,0,-227,1090,26,amber,48);
    }

    void Alignment()
    {
        Header("HX-02   /   привод насоса");
        if(!state.drained)
        {
            Text("Контур B",0,163,1090,42,paper);
            Text(state.stopped?"Привод отключён":"Защита сработала • отключите привод",0,76,1090,34,amber);
            Text(state.closed?"Вентили закрыты   /   остаточное давление":"Подача и возврат открыты",0,-12,1090,32,paper);
            Button(!state.stopped?"Отключить привод":!state.closed?"Перекрыть контур":"Сбросить давление",-246,-272,610,()=>{
                if(!state.stopped)state.stopped=true;
                else if(!state.closed){state.closed=true;room.SetFlow(true);}
                else state.drained=true;
            },true);
            return;
        }
        Text(state.aligned?"Центровка проверена. Откройте контур.":!room.HasWrench?"Нужен ключ с верстака у входа.":
            state.mounts!=3?"Ослабьте оба крепления.":"Совместите ось привода с валом насоса.",0,189,1095,32,paper);
        float a=62+state.left*18,b=62+state.right*18;
        Bar(285,62,435,20,mint);
        Bar(286,62,51,70,mint);
        var shaft=DeckUI.Panel(page,"Shaft",-190,(a+b)*.5f,Mathf.Sqrt(480*480+(a-b)*(a-b)),22,amber);
        shaft.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b-a,480)*Mathf.Rad2Deg);
        for(int i=0;i<2;i++)
        {
            int id=i;
            float x=i==0?-383:14;
            if(state.aligned)continue;
            if((state.mounts&(1<<i))==0)
                Button("Крепление "+(i+1),x,-105,302,()=>{
                    if(room.HasWrench)state.mounts|=1<<id;
                });
            else if(state.mounts==3)
            {
                Button("Выше",x-82,-105,153,()=>state.Adjust(id,1));
                Button("Ниже",x+82,-105,153,()=>state.Adjust(id,-1));
            }
        }
        if(state.aligned)Button("Открыть контур и запустить",-219,-290,655,()=>room.SetFlow(false),true);
        else if(state.mounts==3)Button("Проверить вращение",-250,-290,600,()=>{
            if(state.Centered && room.HasWrench)state.aligned=true;
            else state.feedback=room.HasWrench?"Вал заедает. Проверьте высоту обеих опор.":"Возьмите гаечный ключ.";
        },true);
        Text(state.feedback,0,-202,1090,26,amber,56);
    }
}
