using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ServerRoom.Phase;
using static ServerPoint.Kind;

public sealed class ServerDisplay
{
    readonly ServerRoom room;
    readonly RectTransform terminal,core;
    RectTransform page;
    bool powered,diagnostics;
    int selected,checking=-1;
    float nextStep;
    public RectTransform CoreScreen => core;
    static readonly Color ink=new Color32(10,30,35,255),
        mint=new Color32(153,237,207,255), amber=new Color32(255,198,108,255),paper=new Color32(232,242,236,255);

    public ServerDisplay(ServerRoom owner,Transform monitor,Transform hub)
    {
        room=owner;
        var tilt=Quaternion.Euler(8,0,0);
        terminal=Surface(monitor,tilt*new Vector3(0,0,-.146f),tilt,1.18f);
        terminal.sizeDelta=new Vector2(1920,1178);
        terminal.localScale=Vector3.one*(1.18f/1920);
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

    public RectTransform Screen => terminal;

    public void Tick()
    {
        if(powered!=room.HasPower) Refresh();
        if(checking<0 || Time.unscaledTime<nextStep) return;
        if((checking==1 && room.Stage==Waiting) || (checking==2 && room.Stage==Installed) ||
            (checking==3 && room.Stage==Aligned)) room.Test();
        if(!Passed(checking) || checking==3) checking=-1;
        else selected=++checking;
        nextStep=Time.unscaledTime+.42f;
        Refresh();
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

    void Archive()
    {
            string[] lines={
                "03:17:52    Запрос научного архива",
                "03:18:03    Вход в систему • капитан Орлов",
                "03:21:46    Экспорт спектральных данных",
                "03:22:11    Передача прервана",
                "03:22:12    Доступ к архиву ограничен",
                "03:24:57    Открыта дверь двигательной",
                "03:31:08    Зарегистрирован удар"};
        for(int i=0;i<lines.Length;i++)
            DeckUI.Label(page,lines[i],0,132-i*44,1120,43,30,paper,TextAlignmentOptions.Left);
    }

    static readonly Color bg=new Color32(8,20,18,255), card=new Color32(13,29,26,255),
        border=new Color32(47,79,72,255),muted=new Color32(147,177,168,255),
        caution=new Color32(44,34,18,255), active=new Color32(20,52,45,255);
    static readonly string[] systems={"ВВОД ПИТАНИЯ","РАСПРЕДЕЛЕНИЕ","ОХЛАЖДЕНИЕ","ВЫЧИСЛИТЕЛЬНЫЙ КОМПЛЕКС"};
    int lines;
    bool Testing=>checking>=0;
    bool Running=>room.Stage==Online;
    bool Supply=>lines==6;
    bool Passed(int id)=>id switch
    {
        0=>powered, 1=>Supply, 2=>room.Stage>=Aligned, _=>room.Stage>=Ready
    };
    int Count=>!powered?0:!Supply || room.Stage<Cooling?2:room.Stage<Ready?3:4;
    int Progress=>Testing?checking:room.Stage==Waiting?0:Count;
    int Load=>Mathf.RoundToInt(100f*room.BootCount/6);

    public static void CabinetLabel(Transform parent,int number)
    {
        var plate=DeckUI.Box(parent,"PDB identification",0,0,740,165);
        plate.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        plate.localPosition=new Vector3(-.434f,2.778f,-.818f);
        plate.localScale=Vector3.one*.0011f;
        DeckUI.Panel(plate,"Plate",0,0,740,165,bg);
        DeckUI.Label(plate,$"PDB-0{number}",0,0,720,161,139,paper);
    }
    public void Refresh()
    {
        powered=room.HasPower;
        lines=powered?room.PoweredLines:0;
        if(!room.Inspecting || room.View!=Terminal) checking=-1;
        Begin(core,false);
        if(room.Inspecting && room.View==Core) Archive();
        else DeckUI.Label(page,Running?"КОМПЛЕКС В СЕТИ":room.Stage==Starting?"ЗАПУСК":room.Stage==Ready?"РАЗРЕШЁН ПУСК":"РЕЗЕРВ",
            0,0,1160,230,101,Running?mint:amber);
        Begin(terminal,room.Inspecting && room.View==Terminal);
        page.GetComponent<Image>().color=bg;
        Tab("ОБЗОР",40,185,false);
        Tab("ДИАГНОСТИКА",225,310,true);
        ClickArea(1660,18,220,64,room.Close,card);
        Label("Закрыть  ×",1660,50,220,paper,27,true);
        Rect(0,98,1920,2,border);
        if(diagnostics) Details();else Overview();
        Footer();
    }

    // Layout coordinates are measured from the upper left of the monitor.
    RectTransform Rect(float x,float y,float w,float h,Color c)=>
        DeckUI.Panel(page,"Line",x+w/2-960,589-y-h/2,w,h,c);
    void Frame(float x,float y,float w,float h,Color fill,Color edge)
    {
        Rect(x,y,w,h,edge);
        Rect(x+2,y+2,w-4,h-4,fill);
    }
    void Label(string text,float x,float y,float w,Color color,float size=26,bool center=false)
    {
        var t=DeckUI.Label(page,text,x+w/2-960,589-y,w,size*1.55f,size,color,
            center?TextAlignmentOptions.Center:TextAlignmentOptions.Left);
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.enableAutoSizing=true;t.fontSizeMin=16;t.fontSizeMax=size;
    }
    void ClickArea(float x,float y,float w,float h,Action action,Color fill)
    {
        var image=Rect(x,y,w,h,fill).GetComponent<Image>();
        TabletInteraction.Bind(image,()=>{room.Click();action();Refresh();},fill);
    }
    void Tab(string title,int x,int width,bool details)
    {
        bool on=diagnostics==details;
        ClickArea(x,0,width,98,()=>diagnostics=details,on?active:bg);
        Label(title,x,49,width,on?mint:muted,28,true);
        if(on) Rect(x,94,width,5,mint);
    }
    void Select(int id){diagnostics=true;selected=id;}
    void Meter(int x,int y,int count,int total)
    {
        for(int j=0;j<30;j++)Rect(x+j*19,y,15,20,j*total<count*30?mint:active);
    }
    void Footer()
    {
        bool fault=powered && (!Supply || room.Stage==Cooling);
        Color c=fault?amber:mint;
        string title=!powered?"РЕЗЕРВНОЕ ПИТАНИЕ":Testing?"ИДЁТ САМОПРОВЕРКА":
            fault?(diagnostics?"ДИАГНОСТИКА ПРЕРВАНА":"ОБНАРУЖЕНА НЕИСПРАВНОСТЬ"):
            Running?"КОМПЛЕКС В СЕТИ":room.Stage==Starting?"ЗАПУСК КОМПЛЕКСА":
            room.Stage==Ready?"ПУСК РАЗРЕШЁН":"ОЖИДАНИЕ ПРОВЕРКИ";
        string detail=!powered?"Нет напряжения на вводе.":Testing?systems[checking]:
            !room.BothOn?"Питание секции отключено.":!Supply?"Нарушение распределения электропитания.":
            room.Stage==Cooling?"Недостаточная циркуляция в контуре B.":
            room.Stage>=Ready?$"Активные стойки: {room.BootCount} / 6":"Требуется подтверждение состояния систем.";
        Frame(40,1000,1184,140,fault?caution:card,border);
        Rect(40,1000,6,140,c);
        Label(title,84,1043,1110,c,30);
        Label(detail,84,1097,1110,paper);
        bool can=powered&&!Testing && room.Stage<Ready;
        string caption=Testing?"ПРОВЕРКА…":room.Stage==Waiting?"ЗАПУСТИТЬ ДИАГНОСТИКУ":
            room.Stage==Installed && Supply?"ПРОБНЫЙ ЗАПУСК":room.Stage==Aligned?"ПРОВЕРИТЬ КОНТУРЫ":
            room.Stage>=Ready?title:"ПОВТОРИТЬ ПРОВЕРКУ";
        if(can)ClickArea(1252,1000,628,140,()=>{
            diagnostics=true;selected=checking=0;nextStep=Time.unscaledTime+.42f;
        },mint);
        else Rect(1252,1000,628,140,active);
        Label(can?"[ "+caption+" ]":caption,1260,1070,610,can?bg:muted,32,true);
    }

    void Overview()
    {
        Frame(40,134,1184,830,bg,border);
        Frame(1252,134,628,830,card,border);
        Label("СХЕМА СЕРВЕРНОЙ",68,177,510,paper,30);
        Label("Питание",771,177,176,amber,23);
        Label("Охлаждение",972,177,231,muted,23);
        Label("СОСТОЯНИЕ СИСТЕМ",1280,177,555,paper,30);
        Rect(40,215,1184,2,border);Rect(1252,215,628,2,border);
        Color power=Supply?mint:powered?amber:muted;
        Color cool=room.Stage>=Aligned?mint:room.Stage==Cooling?amber:muted;
        Rect(354,294,556,3,border);
        Frame(496,252,272,86,active,mint);
        Label("LYRA",550,295,200,mint,38,true);
        Frame(525,274,43,43,card,mint);
        Rect(535,284,23,23,mint);
        for(int i=0;i<4;i++){
            Rect(518,280+10*i,7,3,mint);Rect(568,280+10*i,7,3,mint);
        }
        ClickArea(496,252,272,86,()=>Select(3),Color.clear);
        for(int group=0;group<2;group++)
        {
            int g=group,mid=354+556*g,hx=g==0?103:1161;
            bool off=g==0?room.MainOff:room.Isolated;
            Color wire=off?muted:power;
            Color flow=g==0 && room.Stage>=Cooling?mint:cool;
            Rect(mid,294,3,86,border);
            Rect(mid-150,380,300,3,border);
            Rect(mid-150,738,300,4,wire);
            Rect(mid,738,3,56,wire);
            for(int j=0;j<3;j++)
            {
                int id=g*3+j+1,x=mid-150+j*150;
                Color line=id<=room.BootCount?mint:muted;
                Rect(x,380,3,49,border);
                Rect(x,694,3,46,wire);
                Frame(x-60,428,120,268,card,line);
                Rect(x-58,430,116,51,active);
                Label($"SRV-0{id}",x-59,456,118,line,24,true);
                for(int k=0;k<7;k++)
                {
                    Rect(x-49,491+k*28,98,21,border);
                    Rect(x-42,498+k*28,9,7,line);
                    Rect(x-22,498+k*28,58,7,bg);
                }
                ClickArea(x-60,428,120,268,()=>Select(3),Color.clear);
            }
            Label($"HX-0{g+1}",hx-52,446,104,flow,22,true);
            Frame(hx-30,490,60,118,card,flow);
            for(int j=0;j<5;j++)Rect(hx-20,506+j*19,40,3,flow);
            Rect(hx,608,2,44,flow);Frame(hx-19,644,39,39,active,flow);
            for(int j=0;j<3;j++)foreach(int y in new[]{500,660})Rect(hx+(g==0?1:-1)*(31+j*4)-2,y,3,2,flow);
            ClickArea(hx-49,424,98,269,()=>Select(2),Color.clear);
            Frame(mid-143,792,286,103,Supply?active:caution,wire);
            Label($"PDB-0{g+1}",mid-126,842,131,wire,29);
            for(int j=0;j<3;j++){
                Frame(mid+21+j*35,818,23,49,bg,wire);
                Rect(mid+26+j*35,off?843:825,13,17,wire);
            }
            ClickArea(mid-143,792,286,103,()=>Select(1),Color.clear);
        }
        void Section(int id,int y,string name,Color color){
            Rect(1284,y-9,16,16,color);Label(name,1317,y,530,color,25);
            Rect(1283,y+114,562,2,border);
            ClickArea(1260,y-27,608,139,()=>Select(id),Color.clear);}
        void Value(int y,string key,string val,Color color){
            Label(key,1282,y,298,paper,24);Label(val,1580,y,270,color,24,true);}
        Section(1,260,"ЭЛЕКТРОПИТАНИЕ",power);
        Value(307,"Ввод сети",powered?"24.0 В":"0.0 В",powered?mint:muted);
        Value(350,"Распределение",Supply?"Включено":powered?"ОШИБКА":"Нет данных",power);
        Section(2,412,"ОХЛАЖДЕНИЕ",cool);
        Value(458,"Контур A",room.Stage<Cooling?"Нет данных":"Работает",room.Stage<Cooling?muted:mint);
        Value(500,"Контур B",Flow(),cool);
        Section(3,567,"ВЫЧИСЛЕНИЯ",Running?mint:muted);
        Value(611,"Активные стойки",$"{room.BootCount} / 6",paper);
        Value(655,"Производительность",Load+"%",paper);
        Section(3,720,"ЦЕНТРАЛЬНЫЙ МОДУЛЬ",Running?mint:amber);
        Value(775,"LYRA",CoreState(),Running?mint:amber);
        Label($"ЗАГРУЗКА КОМПЛЕКСА   {Load}%",1283,872,570,muted,23);
        Meter(1283,912,room.BootCount,6);
    }
    string Flow()=>room.Stage<Cooling?"Нет данных":room.Stage>=Aligned?"Работает":
        room.repair.valves!=0?"Перекрыт":"Малый расход";
    string CoreState()=>Running?"В сети":room.Stage==Starting?"Загрузка":room.Stage==Ready?"Готов":"Резервный режим";


    void Details()
    {
        Frame(40,134,580,830,card,border);
        Label("САМОПРОВЕРКА КОМПЛЕКСА",66,182,537,paper,29);
        Rect(40,225,580,2,border);
        for(int i=0;i<4;i++)
        {
            int index=i,y=248+i*150;
            bool current=i==selected;
            Color c=checking==i?paper:i>=Progress?muted:Passed(i)?mint:amber;
            string state=checking==i?"Идёт проверка…":i>=Progress?
                (Testing || Progress==0?"Ожидание":"Проверка недоступна"):
                Passed(i)?"Проверка пройдена":"Обнаружена неисправность";
            Frame(64,y,532,133,card,current?c:border);
            ClickArea(67,y+3,526,127,()=>Select(index),current?(c==amber?caution:active):bg);
            Label($"0{i+1}",81,y+46,60,c,31,true);
            Label(systems[i],150,y+46,421,c,25);
            Label(state,150,y+91,420,c,24);
            Rect(558,y+19,15,15,c);
        }
        Label($"ПРОВЕРЕНО СИСТЕМ          {Progress} / 4",65,864,530,muted,25);
        Meter(46,908,Progress,4);
        Frame(648,134,1232,830,card,border);
        Label(selected==1?"РАСПРЕДЕЛЕНИЕ ЭЛЕКТРОПИТАНИЯ":systems[selected],680,180,896,paper,31);
        bool valid=selected<Progress;
        Color status=valid?(Passed(selected)?mint:amber):muted;
        Frame(1618,156,230,50,bg,status);
        Label(!valid?"ОЖИДАНИЕ":Passed(selected)?"ИСПРАВНО":"ОШИБКА",1618,181,230,status,24,true);
        Rect(648,225,1232,2,border);
        Label("ПАРАМЕТР",681,260,430,muted,23);
        Label("ЗНАЧЕНИЕ",1180,260,358,muted,23);
        Label("СОСТОЯНИЕ",1560,260,290,muted,23);
        int row=0;
        void Row(string name,string value,bool? ok)
        {
            int y=317+row++*50;
            Rect(680,y-26,1165,2,border);
            Label(name,681,y,487,paper);
            Color c=ok==true?mint:ok==false?amber:muted;
            Label(value,1180,y,363,c);
            Label(ok==true?"ИСПРАВНО":ok==false?"ОШИБКА":"ОЖИДАНИЕ",1560,y,286,c,24);
        }
        string result;
        if(selected==1)
        {
            Row("Входное напряжение",powered?"24.0 В":"0.0 В",powered);
            Row("Питание PDB-01",!powered?"—":room.MainOff?"Выкл.":"Вкл.",powered?(bool?)!room.MainOff:null);
            Row("Питание PDB-02",!powered?"—":room.Isolated?"Выкл.":"Вкл.",powered?(bool?)!room.Isolated:null);
            Row("Выходные линии",powered?$"{lines} / 6":"—",powered?(bool?)Supply:null);
            Row("Нагрузка сети",Load+"%",Running?true:(bool?)null);
            result=!powered?"Нет напряжения на вводе.":!room.BothOn?"Секция питания отключена.":
                Supply?"Все выходные линии под напряжением.":"На одной из линий нет напряжения. Источник неисправности не определён.";
            PowerDiagram();
        }
        else
        {
            if(selected==0){
                Row("Напряжение сети",powered?"24.0 В":"0.0 В",powered);
                Row("Режим питания",powered?"Основной":"Резервный",powered);
                result=powered?"Напряжение на вводе стабильно.":"Основное питание отсутствует.";
            }
            else if(selected==2){
                bool known=room.Stage>=Cooling;
                Row("Циркуляция • контур A",known?"Работает":"Нет данных",known?true:(bool?)null);
                Row("Циркуляция • контур B",Flow(),known?(bool?)Passed(2):null);
                result=!known?"Проверка охлаждения не выполнена.":Passed(2)?"Циркуляция восстановлена.":"Недостаточная циркуляция в контуре B.";
            }
            else{
                Row("Центральный модуль",CoreState(),Passed(3)?true:(bool?)null);
                Row("Стойки в сети",$"{room.BootCount} / 6",Running?true:(bool?)null);
                Row("Загрузка комплекса",Load+"%",Running?true:(bool?)null);
                result=Running?"Все стойки в сети.":room.Stage==Starting?"Загрузка стоек…":Passed(3)?"Комплекс готов к запуску.":"Запуск заблокирован.";
            }
            for(int i=0;i<6;i++){
                int x=692+i*193;
                bool on=selected==0?powered:selected==2?room.Stage>=Cooling && (i<3 || Passed(2)):i<room.BootCount;
                Frame(x,590,174,153,bg,on?mint:border);
                Label($"SRV-0{i+1}",x,626,174,on?mint:muted,24,true);
                for(int j=0;j<4;j++) Rect(x+21,660+j*18,132,8,on?mint:border);
            }
        }
        Frame(679,829,1170,108,status==amber?caution:bg,status);
        Label("РЕЗУЛЬТАТ ПРОВЕРКИ",705,857,1104,status,22);
        Label(Testing?"Выполняется самопроверка…":result,705,901,1115,paper,25);
    }

    void PowerDiagram()
    {
        Frame(679,558,1170,247,bg,border);
        Label("24 V DC",1164,581,200,muted,24,true);
        Rect(978,605,572,2,muted);
        Rect(1264,596,2,11,muted);
        Color c=Supply?mint:powered?amber:muted;
        Rect(844,781,840,3,c);
        for(int g=0;g<2;g++)
        {
            int x=978+572*g;
            Color wire=(g==0?room.MainOff:room.Isolated)?amber:muted;
            Rect(x,605,2,20,wire);
            Frame(x-242,624,484,124,card,wire);
            Label($"PDB-0{g+1}",x-130,650,260,paper,26,true);
            for(int j=0;j<3;j++){
                int m=x-134+j*134;
                Frame(m-55,675,110,54,bg,wire);
                Rect(m-38,691,17,2,wire);
                Rect(m-31,710,17,2,wire);
                Rect(m-31,716,17,2,wire);
                Rect(m-44,701,37,2,wire).localRotation=Quaternion.Euler(0,0,40);
                Label($"0{g*3+j+1}",m,702,48,paper,26,true);
                Rect(m,729,2,53,wire);
                Rect(m-4,778,10,10,c);
            }
        }
    }
}
