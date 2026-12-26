using UnityEngine;
using TMPro;
using UnityEngine.UI;
using static ReactorRoom.Phase;

public sealed class ReactorDisplay
{
    readonly ReactorRoom room;
    readonly TMP_Text title,footer,power,temperature;
    readonly TMP_Text[] pressures=new TMP_Text[4], states=new TMP_Text[4];
    readonly Transform[] wheels=new Transform[4],needles=new Transform[4];
    readonly Renderer[] gauges=new Renderer[4];
    readonly int[] lamps=new int[4];
    readonly float[] angle=new float[4];
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();

    readonly Color mint=UITheme.Main.mint, red=UITheme.Main.warning, paper=UITheme.Main.paper;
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

    public ReactorDisplay(ReactorRoom r)
    {
        room=r;
        panel=Surface(r.panel,new Vector3(0,.083f,-.123f),840,540);
        DeckUI.Panel(panel,"Back",0,0,840,540,dark);
        footer=DeckUI.Label(panel,"",0,-212,790,88,28,red);
        title=DeckUI.Label(panel,"",0,218,796,68,44,red);
        title.fontStyle=FontStyles.Bold;
        power=DeckUI.Label(panel,"",-196,145,340,52,29,paper,TextAlignmentOptions.Left);
        temperature=DeckUI.Label(panel,"",174,145,390,52,29,paper,TextAlignmentOptions.Right);
        DeckUI.Label(panel,"СИСТЕМА ОХЛАЖДЕНИЯ",-176,85,390,50,28,paper,TextAlignmentOptions.Left);
        DeckUI.Label(panel,"Норма 50–60 кПа",209,85,320,50,28,paper,TextAlignmentOptions.Right);
        for (int i=0;i<4;i++)
        {
            var station=r.stations[i];
            wheels[i]=station.Find("Valve wheel");
            needles[i]=station.Find("Needle");
            gauges[i]=station.Find("Pressure station").GetComponent<Renderer>();
            lamps[i]=System.Array.FindIndex(gauges[i].sharedMaterials,m=>m.name=="Signal");
            valves[i]=Surface(station,new Vector3(0,1.21f,-.495f),3200,2880);
            var badge=Surface(station,new Vector3(-.145f,1.235f,-.224f),290,120);
            DeckUI.Label(badge,"0"+(i+1),0,0,260,120,93,paper);
            int y=23-i*56;
            DeckUI.Panel(panel,"Row",0,y,784,51,new Color32(12,40,34,255));
            DeckUI.Label(panel,"Контур 0"+(i+1),-251,y,220,50,29,paper,TextAlignmentOptions.Left);
            pressures[i]=DeckUI.Label(panel,"",9,y,190,50,29,mint,TextAlignmentOptions.Left);
            states[i]=DeckUI.Label(panel,"",250,y,230,50,29,mint,TextAlignmentOptions.Left);
        }
        for(int i=0;i<4;i++)
        {
            service[i]=Surface(r.stations[i],new Vector3(0,.45f,-.39f),1440,1170);
            var band=r.stations[i].Find("Target band");
            band.localScale=new Vector3(1,.42f,1);
            band.localPosition+=new Vector3(0,.100f,-.002f);
            block.SetColor("_BaseColor",new Color(0,.45f,0));
            block.SetColor("_EmissionColor",new Color(0,.64f,0));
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
        title.color=stage==Online?mint:stage==Starting?yellow:red;
        footer.color=stage<Balance?red:mint;
        power.text="Мощность   "+room.Power+"%";
        temperature.text="Температура   "+(870-(room.Power-30)*6)+" °C";
        for (int i=0;i<4;i++)
        {
            bool fault=i==2 && stage<Balance;
            bool ok=!fault && room.loop.Normal(i);
            Color color=fault?red:ok?mint:yellow;
            pressures[i].text=room.loop[i].ToString("F1",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+" кПа";
            states[i].text=fault?"ОТКАЗ":ok?"Норма":room.loop[i]<50?"Ниже нормы":"Выше нормы";
            pressures[i].color=states[i].color=color;
            if (lamps[i]>=0)
            {
                block.SetColor("_BaseColor",color);
                block.SetColor("_EmissionColor",color.linear*.8f);
                gauges[i].SetPropertyBlock(block,lamps[i]);
            }
            needles[i].localRotation=Needle(i);
        }
        footer.text=stage switch
        {
            Standby or Diagnose or SparePart or Unscrew or Insert => "Предохранитель контура 3 неисправен.",
            Balance when room.loop.Balanced => "Все контуры в норме.\nПоднимите рычаг справа от пульта",
            Balance => "",
            Starting => "Идёт восстановление питания…",
            _ => "Все системы работают в штатном режиме."
        };
    }
}
