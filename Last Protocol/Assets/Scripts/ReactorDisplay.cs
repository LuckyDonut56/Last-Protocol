using UnityEngine;
using TMPro;
using UnityEngine.UI;
using static ReactorRoom.Phase;

public sealed class ReactorDisplay
{
    readonly ReactorRoom room;
    readonly TMP_Text title,footer,power,temperature;
    readonly TMP_Text[] pressures=new TMP_Text[4], states=new TMP_Text[4];
    readonly TMP_Text faultLabel;
    readonly RectTransform faultBand;
    readonly Image messageBand;
    readonly Transform[] wheels=new Transform[4],needles=new Transform[4];
    readonly Renderer[] gauges=new Renderer[4];
    readonly int[] lamps=new int[4];
    readonly float[] angle=new float[4];
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();

    readonly Color mint=UITheme.Main.mint, paper=UITheme.Main.paper;
    readonly Color dark=new Color32(4,20,18,255), yellow=new Color32(255,191,79,255);
    public readonly RectTransform panel;
    public readonly RectTransform[] service=new RectTransform[4];
    public readonly RectTransform[] valves=new RectTransform[4];


    static RectTransform Surface(Transform parent,Vector3 pos,float width,float height)
    {
        var rect=DeckUI.Box(parent,"Display",0,0,width,height);
        rect.localPosition=pos;
        rect.localScale=Vector3.one*.0005f;
        var canvas=rect.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        return rect;
    }

    // Line diagram on the control screen. All strokes share the canvas material.
    void ReactorDiagram(RectTransform screen)
    {
        var diagram=DeckUI.Box(screen,"Reactor diagram",-333,51,258,245);
        void Stroke(float x,float y,float w,float h) =>
            DeckUI.Panel(diagram,"Line",x,y,w,h,mint);
        void Outline(float x,float y,float w,float h)
        {
            Stroke(x,y+h/2,w,2);
            Stroke(x,y-h/2,w,2);
            Stroke(x-w/2,y,2,h);
            Stroke(x+w/2,y,2,h);
        }
        Outline(0,0,144,176);
        Outline(0,91,157,12);
        Outline(0,-91,157,12);
        Outline(0,-105,194,16);
        Outline(0,104,121,14);
        Stroke(0,-115,234,3);
        Stroke(0,64,144,2);
        Stroke(0,-64,144,2);
        for(int i=-1;i<=1;i++)
        {
            Outline(i*36,0,17,100);
            Stroke(i*36,0,5,85);
        }
        foreach(int side in new[]{-1,1})
        {
            Outline(side*97,3,11,190);
            Outline(side*82,104,43,9);
            Outline(side*97,46,19,7);
            Outline(side*97,-46,19,7);
            Stroke(side*97,99,11,3);
            Stroke(side*97,-94,11,4);
        }
    }

    public ReactorDisplay(ReactorRoom r)
    {
        room=r;
        // Frame the entire console including the start lever during inspection.
        panel=Surface(r.panel,new Vector3(0,0,-.17f),1580,885);
        panel.localScale=Vector3.one*.001f;
        var screen=DeckUI.Panel(panel,"Diagnostics",-130,25,1060,530,dark);
        var left=TextAlignmentOptions.Left;
        var right=TextAlignmentOptions.Right;
        DeckUI.Label(screen,"ARK  /  REACTOR-01",-259,232,484,50,35,paper,left).fontStyle=FontStyles.Bold;
        title=DeckUI.Label(screen,"",254,232,494,50,31,yellow,right);
        title.fontStyle=FontStyles.Bold;
        DeckUI.Panel(screen,"Header rule",0,202,1032,2,mint);
        DeckUI.Panel(screen,"Divider",-159,0,2,372,mint);
        ReactorDiagram(screen);
        power=DeckUI.Label(screen,"",-333,-103,328,65,58,mint);
        power.fontStyle=FontStyles.Bold;
        DeckUI.Label(screen,"МОЩНОСТЬ",-333,-140,320,30,21,paper);
        DeckUI.Panel(screen,"Power rule",-333,-158,210,2,mint);
        temperature=DeckUI.Label(screen,"",-333,-179,320,40,33,mint);
        DeckUI.Label(screen,"СИСТЕМА ОХЛАЖДЕНИЯ",190,165,620,48,35,paper,left).fontStyle=FontStyles.Bold;
        DeckUI.Label(screen,"Норма 50–60 кПа",190,124,620,38,28,mint,left);
        DeckUI.Panel(screen,"Table rule",184,96,650,2,mint);
        faultBand=DeckUI.Panel(screen,"Fault",184,-54,652,52,yellow);
        var warning=DeckUI.Box(faultBand,"Warning",-298,0,40,40);
        DeckUI.Panel(warning,"Base",0,-15,38,3,dark);
        foreach(int side in new[]{-1,1})
            DeckUI.Panel(warning,"Edge",side*9,1,3,38,dark).localRotation=Quaternion.Euler(0,0,side*30);
        DeckUI.Label(warning,"!",0,-3,26,34,25,dark).fontStyle=FontStyles.Bold;
        messageBand=DeckUI.Panel(screen,"Message",0,-227,1032,57,yellow).GetComponent<Image>();
        footer=DeckUI.Label(screen,"",0,-227,1014,56,35,dark);
        footer.fontStyle=FontStyles.Bold;
        for (int i=0;i<4;i++)
        {
            var station=r.stations[i];
            wheels[i]=station.Find("Valve wheel");
            needles[i]=station.Find("Needle");
            gauges[i]=station.Find("Pressure station").GetComponent<Renderer>();
            lamps[i]=System.Array.FindIndex(gauges[i].sharedMaterials,m=>m.name=="Signal");
            valves[i]=Surface(station,new Vector3(0,1.21f,-.495f),3200,2880);
            var badge=Surface(station,new Vector3(0,2.073f,-.231f),1300,290);
            DeckUI.Label(badge,"LOOP-0"+(i+1),0,0,1240,270,205,dark).fontStyle=FontStyles.Bold;
            int y=66-i*60;
            DeckUI.Panel(screen,"Row rule",184,y-30,650,2,mint);
            var label=DeckUI.Label(screen,"Контур 0"+(i+1),-26,y,186,48,30,paper,left);
            if(i==2) faultLabel=label;
            pressures[i]=DeckUI.Label(screen,"",184,y,208,48,30,paper);
            states[i]=DeckUI.Label(screen,"",398,y,205,48,28,mint);
        }
        for(int i=0;i<4;i++)
        {
            service[i]=Surface(r.stations[i],new Vector3(0,.45f,-.39f),1440,1170);
            var band=r.stations[i].Find("Target band");
            block.SetColor("_BaseColor",mint);
            block.SetColor("_EmissionColor",mint.linear*.38f);
            band.GetComponent<Renderer>().SetPropertyBlock(block);
        }
    }

    public void Rotate(int i,float degrees)
    {
        angle[i]-=degrees;
        wheels[i].localRotation=Quaternion.Euler(0,0,angle[i]);
    }

    Quaternion Needle(int i) => Quaternion.Euler(0,0,(55-room.loop[i])*2);
    public void Refresh()
    {
        var stage=room.Stage;
        title.text=stage switch
        {
            Online => "РЕАКТОР В НОРМЕ",
            Starting => "ЗАПУСК РЕАКТОРА",
            _ => "АВАРИЙНЫЙ РЕЖИМ"
        };
        bool failed=stage<Balance;
        title.color=stage==Online?mint:yellow;
        faultBand.gameObject.SetActive(failed);
        faultLabel.rectTransform.anchoredPosition=new Vector2(failed?12:-26,-54);
        faultLabel.color=failed?dark:paper;
        messageBand.enabled=failed;
        footer.color=failed?dark:mint;
        power.text=room.Power+"%";
        temperature.text=(870-(room.Power-30)*6)+" °C";
        for (int i=0;i<4;i++)
        {
            bool fault=i==2 && failed;
            bool ok=!fault && room.loop.Normal(i);
            Color color = fault ? yellow : ok ? mint : (Color)new Color32(184,130,61,255);
            pressures[i].text=room.loop[i].ToString("F1",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+" кПа";
            states[i].text=fault?"ОТКАЗ":ok?"Норма":room.loop[i]<50?"Ниже нормы":"Выше нормы";
            pressures[i].color=fault?dark:paper;
            states[i].color=fault?dark:mint;
            if (lamps[i]>=0)
            {
                block.SetColor("_BaseColor",color);
                block.SetColor("_EmissionColor",color.linear * (fault ? 3.2f : ok ? .8f : .24f));
                gauges[i].SetPropertyBlock(block,lamps[i]);
            }
            needles[i].localRotation=Needle(i);
        }
        footer.text=stage switch
        {
            Standby or Diagnose or SparePart or Unscrew or Insert => "Предохранитель контура 3 неисправен.",
            Balance when room.loop.Balanced => "Все контуры в норме. Поднимите рычаг справа.",
            Balance => "Настройте давление во всех контурах.",
            Starting => "Идёт восстановление питания…",
            _ => "Все системы работают в штатном режиме."
        };
    }
}
