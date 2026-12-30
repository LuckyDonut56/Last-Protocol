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
    public bool Removed { get; set; }
    public bool Isolated { get; set; }
    public void Repair() => circuitOpen=false;
    public float Voltage(int row)
    {
        if (Removed || Isolated || row == TestLoop || !supply || supply.Power < 100) return 0;
        return row == 0 ? 24f : circuitOpen ? 0f : nominalOutput;
    }

    public Vector3 Contact(int row,int side) =>
        transform.TransformPoint(.174f*side,.125f*(1-row),-.033f);

    public bool Target(Vector3 hit,out int row,out int side)
    {
        Vector3 local=transform.InverseTransformPoint(hit);
        row=Mathf.Clamp(1-Mathf.RoundToInt(local.y/.125f),0,2);
        side=local.x<0 ? -1 : 1;
        return !Removed && Mathf.Abs(Mathf.Abs(local.x)-.174f)<.055f &&
               Mathf.Abs(local.y-.125f*(1-row))<.045f;
    }

    void Start()
    {
        supply=FindAnyObjectByType<ReactorPower>();
        AddLabels(transform,module);
    }

    public static Canvas AddLabels(Transform parent,int number)
    {
        var face=DeckUI.Box(parent,"Diagnostics",0,0,1350,1300);
        face.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        face.localScale=Vector3.one*.0004f;
        face.localPosition=new Vector3(0,0,-.022f);
        string[] labels={"ВХОД","ВЫХОД","ЦЕПЬ"};
        for(int i=0;i<3;i++)
        {
            float y=(1-i)*312.5f;
            DeckUI.Label(face,labels[i],0,y,420,98,62,DeckUI.Paper);
            if(i==TestLoop) continue;
            DeckUI.Label(face,"-", -272,y,68,84,66,DeckUI.Paper);
            DeckUI.Label(face,"+",272,y,68,84,62,DeckUI.Paper);
        }
        DeckUI.Label(face,"24 V",0,510,390,70,56,UITheme.Main.mint);
        var id=DeckUI.Label(face,number.ToString(),0,767,300,264,218,new Color32(23,31,34,255));
        id.rectTransform.localPosition+=Vector3.forward*95;
        return face.GetComponent<Canvas>();
    }
}
