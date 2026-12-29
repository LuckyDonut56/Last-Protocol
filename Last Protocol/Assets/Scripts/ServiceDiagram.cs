using UnityEngine;
using UnityEngine.UI;

// Line drawings use the same 730 x 220 plate on every page.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ServiceDiagram : MaskableGraphic
{
    public enum Figure { Meter, Thermal, Power, Racks, Pump, Reactor, Leaves, Cryo, Vault, Hatch, Engine, Spectrum }
    static readonly Color32 Ink=new Color32(21,59,53,255);
    static readonly Color32 Green=new Color32(22,129,102,255);
    static readonly Color32 Fine=new Color32(123,172,156,255);
    Figure figure;

    public void SetFigure(Figure value)
    {
        figure=value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        void Line(float x,float y,float u,float v,float width=4,Color32? tint=null)
        {
            var a=new Vector2(x,y);
            var b=new Vector2(u,v);
            var n=Vector2.Perpendicular(b-a).normalized*(width*.5f);
            int i=vh.currentVertCount;
            Color32 c=tint??Ink;
            vh.AddVert(a+n,c,Vector2.zero);
            vh.AddVert(b+n,c,Vector2.zero);
            vh.AddVert(b-n,c,Vector2.zero);
            vh.AddVert(a-n,c,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }
        void Box(float x,float y,float w,float h)
        {
            float a=x-w/2,b=x+w/2,c=y-h/2,d=y+h/2;
            Line(a,c,b,c); Line(b,c,b,d); Line(b,d,a,d); Line(a,d,a,c);
        }
        void Ring(float x,float y,float r,float width=4)
        {
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
                Line(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r,width);
            }
        }
        void Fan(float x,float y,float r)
        {
            Ring(x,y,r); Ring(x,y,r*.22f);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                Line(x+Mathf.Cos(a)*r*.25f,y+Mathf.Sin(a)*r*.25f,
                    x+Mathf.Cos(a+.55f)*r*.84f,y+Mathf.Sin(a+.55f)*r*.84f,6,Green);
            }
        }
        void Grille(float x,float y,float w,float h)
        {
            Box(x,y,w,h);
            for(int i=-3;i<=3;i++) Line(x-w*.36f,y+i*h*.105f,x+w*.36f,y+i*h*.105f,3,Green);
        }
        void Monitor(float x,float y)
        {
            Box(x,y,121,84);
            Line(x-48,y,x-19,y,4,Green); Line(x-19,y,x-6,y+23,4,Green);
            Line(x-6,y+23,x+9,y-21,4,Green); Line(x+9,y-21,x+20,y,4,Green);
            Line(x+20,y,x+49,y,4,Green);
        }
        // Numbered leaders correspond to the three callouts beneath the drawing.
        void Keys(Vector2 a,Vector2 b,Vector2 c)
        {
            void Mark(int id,float x,float y,Vector2 p)
            {
                Line(x+(x<0?22:-22),y,p.x,p.y,2,Green);
                Ring(x,y,20,3);
                if(id==1){Line(x,y-10,x,y+10,3);Line(x,y+10,x-6,y+4,3);}
                else
                {
                    for(int k=-1;k<=1;k++)Line(x-6,y+k*9,x+6,y+k*9,3);
                    Line(x+6,y+10,x+6,y,3);
                    float side=id==2?-6:6;
                    Line(x+side,y,x+side,y-10,3);
                }
            }
            Mark(1,-314,58,a);Mark(2,314,58,b);Mark(3,314,-58,c);
        }
        for(int i=-12;i<=12;i++)Line(i*22,-96,i*22,96,1,new Color32(200,225,214,255));
        for(int i=-4;i<=4;i++)Line(-274,i*22,274,i*22,1,new Color32(200,225,214,255));
        switch(figure)
        {
            case Figure.Meter:
                Box(-54,0,146,182);Box(-54,52,114,42);
                Line(-84,51,-31,51,5,Green);
                Ring(-54,-12,29);Line(-54,-12,-38,8,7,Green);
                for(int i=0;i<2;i++)
                {
                    float x=94+58*i,y=-83+18*i;
                    Ring(-82+i*54,-66,8);
                    Line(-82+i*54,-74,x,y,4,i==0?Ink:Green);
                    Line(x,y,x,31,14,i==0?Ink:Green);Line(x,31,x,67);
                }
                Keys(new(-111,49),new(-29,-7),new(152,-15));break;
            case Figure.Thermal:
                Box(-135,29,72,77);Box(-11,29,176,120);Box(-43,-63,58,64);
                Box(-11,29,145,93);Ring(-11,33,21);
                Line(-46,33,24,33,3,Green);Line(-11,0,-11,65,3,Green);
                for(int i=0;i<9;i++)Line(144,-70+i*16,193,-70+i*16,15,Color.Lerp(Ink,Color.white,i/9f));
                Keys(new(-168,47),new(10,34),new(195,-55));break;
            case Figure.Power:
                Box(0,0,390,174);Box(-135,0,67,125);Ring(-135,10,18);
                Line(-135,9,-143,-32,10,Green);
                for(int i=0;i<3;i++)
                {
                    int x=-50+86*i;
                    Grille(x,17,69,94);Ring(x-14,-55,8);Ring(x+14,-55,8);
                }
                Keys(new(-137,11),new(122,28),new(136,-54));break;
            case Figure.Racks:
                for(int j=-1;j<=1;j+=2)
                {
                    for(int i=-1;i<=1;i++)Box(j*73,i*57,66,51);
                    Fan(-198,j*44,37);Grille(198,j*44,78,80);
                }
                Keys(new(-199,45),new(101,70),new(228,-52));break;
            case Figure.Pump:
                Grille(-133,0,157,114);Box(-133,-67,188,18);
                Line(-54,0,85,0,11);Box(12,0,53,56);Line(11,-29,11,29,6,Green);
                Fan(150,0,64);Box(222,25,25,33);
                Keys(new(-169,45),new(14,24),new(159,-31));break;
            case Figure.Reactor:
                Box(0,0,466,164);Grille(-167,0,75,120);
                for(int i=0;i<4;i++)
                {
                    int x=-84+50*i;
                    Box(x,0,33,110); Line(x,-45,x,34-i*15,14,Green);
                }
                Box(166,0,74,123); Line(166,-43,166,43,7);Line(142,31,190,31,16,Green);
                Keys(new(-196,38),new(72,54),new(165,-19));break;
            case Figure.Leaves:
                for(int i=-1;i<=1;i++)
                {
                    float x=i*126;
                    Box(x,-23,106,40);Line(x,0,x,57);
                    Line(x,13,x-34,50,12,Green); Line(x,32,x+30,69,12,Green);
                    Line(x,-44,x,-67);
                }
                Line(-230,-66,221,-66,7,Green);Line(-230,-66,-230,61,7,Green);
                Keys(new(-229,42),new(161,0),new(216,-66));break;
            case Figure.Cryo:
                Box(-86,0,274,120);Box(-85,1,228,91); Ring(-141,0,32);
                Line(-106,0,16,0,23,Green);Ring(52,55,12);Monitor(186,-15);
                Keys(new(-221,47),new(52,58),new(244,-40));break;
            case Figure.Vault:
                Box(-91,0,252,186);
                for(int i=0;i<16;i++)Ring(-177+i%4*56,-64+i/4*43,16);
                Line(57,83,57,-83,6,Green);Line(57,0,111,0,6,Green);Monitor(172,0);
                Keys(new(-178,62),new(57,61),new(232,-34));break;
            case Figure.Hatch:
                Ring(-186,53,33);Box(-186,-21,76,76);
                for(int i=-1;i<=1;i+=2)Line(-186+20*i,-60,-186+20*i,-95,18);
                Box(6,0,176,164);Ring(6,0,54);Ring(6,0,69);Ring(193,-19,61);Fan(193,-19,42);
                Keys(new(-213,49),new(89,63),new(226,-31));break;
            case Figure.Engine:
                Box(-146,0,115,154);Line(-89,0,20,0,8,Green);Line(20,-50,20,50,8,Green);
                for(int i=-1;i<=1;i+=2)
                {
                    Line(20,50*i,91,50*i,8,Green);Grille(149,50*i,114,73);
                }
                Keys(new(-202,34),new(61,50),new(204,-54));break;
            case Figure.Spectrum:
                Line(-246,0,-140,0,9,Green);Line(-140,-61,-91,62);Line(-91,62,-42,-61);Line(-42,-61,-140,-61);
                for(int i=-3;i<=3;i++)Line(-83,0,57,i*25,4,Green);
                Box(163,0,154,144);
                for(int i=0;i<6;i++)Line(107+i*21,Mathf.Sin(i*4)*30+18,107+i*21,-48,7,Green);
                Keys(new(-220,2),new(50,71),new(232,-41));break;
        }
    }
}
