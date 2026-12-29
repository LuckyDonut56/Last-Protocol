using TMPro;
using UnityEngine;

// One diagnostic face per power module. The third pair is an isolated test loop.
public sealed class MeterPanel : MonoBehaviour
{
    [SerializeField] int module;
    [SerializeField] float nominalOutput;
    [SerializeField] bool circuitOpen;
    ReactorPower supply;
    public const int TestLoop = 2;
    public int Module => module;
    public bool CircuitOpen => circuitOpen;
    public bool Isolated { get; set; }
    public void Repair() => circuitOpen=false;
    public float Voltage(int row)
    {
        if (Isolated || row == TestLoop || !supply || supply.Power < 100) return 0;
        return row == 0 ? 24f : circuitOpen ? 0f : nominalOutput;
    }

    public Vector3 Contact(int row,int side) =>
        transform.TransformPoint(.126f*side,.091f*(1-row),-.029f);

    public bool Target(Vector3 hit,out int row,out int side)
    {
        Vector3 local=transform.InverseTransformPoint(hit);
        row=Mathf.Clamp(1-Mathf.RoundToInt(local.y/.091f),0,2);
        side=local.x<0 ? -1 : 1;
        return Mathf.Abs(Mathf.Abs(local.x)-.126f)<.055f &&
               Mathf.Abs(local.y-.091f*(1-row))<.045f;
    }

    void Start()
    {
        supply=FindAnyObjectByType<ReactorPower>();
        var face=DeckUI.Box(transform,"Diagnostics",0,0,900,800);
        face.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        face.localScale=Vector3.one*.0004f;
        face.localPosition=new Vector3(0,0,-.013f);
        string[] labels={"ВХОД","ВЫХОД","ЦЕПЬ"};
        for(int i=0;i<3;i++)
        {
            float y=(1-i)*227.5f;
            DeckUI.Label(face,labels[i],0,y,420,98,62,DeckUI.Paper);
            if(i==TestLoop) continue;
            DeckUI.Label(face,"-", -205,y,68,84,66,DeckUI.Paper);
            DeckUI.Label(face,"+",205,y,68,84,62,DeckUI.Paper);
        }
        DeckUI.Label(face,"24 V",0,358,390,70,48,UITheme.Main.mint);
    }
}
