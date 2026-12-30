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
    bool powered,log;
    static readonly Color ink=new Color32(10,30,35,255),panel=new Color32(25,57,62,255),
        mint=new Color32(153,237,207,255), amber=new Color32(255,198,108,255),paper=new Color32(232,242,236,255);

    public ServerDisplay(ServerRoom owner,Transform monitor,Transform hub)
    {
        room=owner;
        var tilt=Quaternion.Euler(8,0,0);
        terminal=Surface(monitor,tilt*new Vector3(0,0,-.146f),tilt,1.18f);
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
        if(!room.Inspecting) log=false;
        Begin(core,false);
        Text(room.Stage==Online?"КОМПЛЕКС В СЕТИ":room.Stage==Starting?"ЗАПУСК":room.Stage==Ready?"РАЗРЕШЁН ПУСК":"РЕЗЕРВ",0,0,1160,101,
            room.Stage==Online?mint:amber,230,true);
        Begin(terminal,room.Inspecting && room.View==Terminal);
        TerminalPage();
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
}
