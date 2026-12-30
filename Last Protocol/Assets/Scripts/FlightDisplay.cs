using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FlightDisplay
{
    readonly UITheme theme = UITheme.Main;
    readonly Color green = UITheme.Main.mint;
    readonly Color red = UITheme.Main.warning;
    readonly Color grid = new Color32(18,58,49,255);
    readonly Transform root, table;
    readonly TMP_Text title, output, prompt, feedback;
    readonly TMP_Text[] values = new TMP_Text[3];
    readonly RectTransform[] bars = new RectTransform[3];
    readonly RectTransform[] dots = new RectTransform[12];
    readonly Row[] rows;
    readonly FlightBelt belt;
    public readonly GameObject screen;
    readonly RectTransform lockScreen;
    readonly TMP_Text code, codeHint;

    class Row
    {
        public RectTransform line, marker;
        public Image band, diamond;
        public GameObject stripe;
        public TMP_Text x,y,time,risk,id;
        public RectTransform symbol;
    }

    TMP_Text Text(Transform parent,string s,float x,float y,float w,float size,Color color,bool left=false)
    {
        var t = DeckUI.Label(parent,s,x,y,w,size*1.6f,size,color,
            left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
        t.font = theme.Numbers;
        t.richText = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    RectTransform Box(Transform parent,float x,float y,float w,float h,Color color) =>
        DeckUI.Panel(parent,"Panel",x,y,w,h,color);

    public FlightDisplay(FlightBelt model)
    {
        belt = model;
        screen = new GameObject("Flight control",typeof(Canvas));
        screen.layer = 5;
        var canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        root = DeckUI.ScreenPanel(screen.transform,theme.background);
        var left = Box(root,-417,0,990,984,theme.surface);
        Box(root,507,0,810,984,theme.surface);
        title = Text(left,"",-2,405,920,56,green,true);
        output = Text(left,"",0,0,910,28,theme.paper,true);
        output.rectTransform.sizeDelta = new Vector2(910,660);
        output.alignment = TextAlignmentOptions.TopLeft;
        feedback = Text(left,"",0,-347,910,25,green,true);
        Box(left,0,-420,930,82,theme.background);
        prompt = Text(left,"",0,-420,880,32,theme.mint,true);
        table = DeckUI.Box(left,"Scan",0,0,930,660);
        Box(table,0,292,930,76,theme.idle);
        string[] headers = {"ЦЕЛЬ","X","Y","R","ВРЕМЯ","РИСК"};
        int[] columns = {-405,-255,-125,-10,120,325};
        for(int i=0;i<6;i++) Text(table,headers[i],columns[i],292,124,31,theme.muted);
        DrawGrid();
        rows = new Row[belt.contacts.Length];
        for(int i=0;i<rows.Length;i++)
        {
            var row = rows[i] = new Row();
            row.line = Box(table,0,200-i*94,930,88,Color.clear);
            row.band = row.line.GetComponent<Image>();
            row.stripe = Box(row.line,-462,0,6,88,theme.warning).gameObject;
            string name = "A"+(i+1);
            Text(row.line,name,columns[0],0,100,36,theme.paper);
            row.x = Text(row.line,"",columns[1],0,130,36,theme.paper);
            row.y = Text(row.line,"",columns[2],0,130,36,theme.paper);
            Text(row.line,belt.contacts[i].radius.ToString(),columns[3],0,80,36,theme.paper);
            row.time = Text(row.line,"",columns[4],0,110,36,theme.paper);
            row.risk = Text(row.line,"",columns[5],0,175,36,green);
            row.stripe.transform.SetAsLastSibling();
            row.marker = DeckUI.Box(root,name,0,0,24,24);
            row.diamond = Box(row.marker,0,0,19,19,theme.warning).GetComponent<Image>();
            row.diamond.transform.localRotation = Quaternion.Euler(0,0,45);
            row.symbol = Circle(row.marker,26,green);
            Circle(row.symbol,18,theme.ink);
            Circle(row.symbol,8,green);
            row.id = Text(row.marker,name,47,0,60,32,green);
            Box(row.stripe.transform,682,0,19,19,theme.warning).localRotation = Quaternion.Euler(0,0,45);
        }
        string[] gauges = {"КОРПУС","ТОПЛИВО","ЭНЕРГИЯ"};
        for(int i=0;i<3;i++)
        {
            int x = 507+(i-1)*258;
            Text(root,gauges[i],x,-315,220,28,theme.paper,true);
            values[i] = Text(root,"",x,-379,220,60,theme.paper,true);
            Box(root,x,-449,220,13,theme.disabled);
            bars[i] = Box(root,x,-449,220,13,green);
            if(i<2) Box(root,x+129,-380,2,168,theme.disabled);
        }
        lockScreen = DeckUI.ScreenPanel(screen.transform,theme.background);
        Text(lockScreen,"Требуется сертификат доступа",0,90,1740,58,green);
        code = Text(lockScreen,"",0,-25,1200,64,theme.paper);
        codeHint = Text(lockScreen,"",0,-144,1740,34,theme.muted);
    }

    public void SetLock(bool locked,string digits="",string error="")
    {
        root.gameObject.SetActive(!locked);
        lockScreen.gameObject.SetActive(locked);
        code.text = digits.PadRight(8,'_').Insert(4,"-");
        codeHint.color = red;
        codeHint.text = error;
    }

    static RectTransform Circle(Transform parent,float size,Color color)
    {
        var r=DeckUI.Box(parent,"Contact",0,0,size,size);
        r.gameObject.AddComponent<SliderThumb>().color=color;
        return r;
    }

    static readonly Vector2 Center = new Vector2(507,123);
    const int Unit = 16;
    void DrawGrid()
    {
        var plot = DeckUI.Panel(root,"Radar",Center.x,Center.y,640,640,theme.ink);
        for(int i=-20;i<=20;i++)
        {
            var color = i==0 ? theme.disabled : i%5==0 ? new Color32(35,82,70,255) : grid;
            float width = i==0 ? 2.5f : 1.3f;
            Box(plot,i*Unit,0,width,640,color);
            Box(plot,0,i*Unit,640,width,color);
            if(i%10!=0) continue;
            string tick = i.ToString("+0;-0;0");
            Text(plot,tick,i*Unit,-347,70,23,theme.muted);
            Text(plot,tick,-360,i*Unit,70,23,theme.muted);
        }
        Box(plot,0,0,640,2,theme.disabled);
        Box(plot,0,0,2,640,theme.disabled);
        Text(plot,"X",360,0,50,28,green);
        Text(plot,"Y",0,347,50,28,green);
        Box(plot,0,0,28,7,theme.paper);
        Box(plot,0,0,7,28,theme.paper);
        for(int i=0;i<dots.Length;i++) dots[i]=Box(plot,0,0,6,6,green);
    }

    public void Show(string command,string message,bool scan=false)
    {
        title.text = "> "+command;
        output.fontSize = command=="help" ? 36 : 28;
        output.lineSpacing = command=="help" ? 22 : 0;
        output.text = message;
        table.gameObject.SetActive(scan);
    }

    public void Refresh(string input,string note,Vector2 preview)
    {
        prompt.text = "> "+input+(Time.unscaledTime%1<.6f ? "_" : "");
        bool danger = false;
        for(int i=0;i<rows.Length;i++)
        {
            var row=rows[i];
            var c=belt.contacts[i];
            float remaining=belt.Remaining(i);
            bool visible=belt.Started && remaining>0;
            var p=c.position-belt.Ship;
            row.line.gameObject.SetActive(visible);
            row.marker.gameObject.SetActive(visible && Mathf.Abs(p.x)<=20 && Mathf.Abs(p.y)<=20);
            if(!visible) continue;
            bool risk=c.Threat(belt.Ship);
            danger |= belt.PreviewThreat(i,preview);
            row.marker.anchoredPosition=Center+p*Unit;
            row.id.rectTransform.anchoredPosition=new Vector2(p.x>15 ? -47:47,0);
            row.diamond.gameObject.SetActive(risk);
            row.symbol.gameObject.SetActive(!risk);
            row.id.color=row.risk.color=risk ? red:green;
            row.stripe.SetActive(risk);
            row.band.color=risk ? new Color32(49,41,38,255):Color.clear;
            row.risk.text=risk ? "УДАР":"МИМО";
            row.x.text=p.x.ToString("+0;-0;0");
            row.y.text=p.y.ToString("+0;-0;0");
            row.time.text=Mathf.CeilToInt(remaining)+" с";
        }
        for(int i=0;i<dots.Length;i++)
        {
            dots[i].gameObject.SetActive(preview!=Vector2.zero);
            if(preview==Vector2.zero) continue;
            dots[i].anchoredPosition=preview*Unit*((i+1f)/dots.Length);
            dots[i].GetComponent<Image>().color=danger ? red:green;
        }
        feedback.color=preview!=Vector2.zero && danger ? red:green;
        feedback.text=preview!=Vector2.zero ? (danger ? "Прогноз манёвра — столкновение":"Прогноз манёвра — безопасно") :
            note!="" ? note : belt.CourseSafe && !belt.Done ? "Угроз нет. Esc — выйти из терминала" :
            belt.ReadyIn>0 ? $"Двигатели будут готовы через {belt.ReadyIn:0.0} с" : "F1 — команды     Backspace — назад     Esc — выход";
        Gauge(0,belt.Hull,100,249);
        Gauge(1,belt.Fuel,200,507);
        Gauge(2,belt.Energy,100,765);
    }

    void Gauge(int i,int value,int max,float x)
    {
        values[i].text=value+(i==1?"":"%");
        float width=220f*value/max;
        bars[i].sizeDelta=new Vector2(width,13);
        bars[i].anchoredPosition=new Vector2(x-110+width/2,-449);
    }
}

