using UnityEngine;
using UnityEngine.UI;

// All artwork is drawn in the tablet's 840 x 1080 design coordinates.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TabletInk : MaskableGraphic
{
    public enum Shape { Seal, Plan, Pointer, Heart, Badge, Compass, Mail, Book }
    public Shape shape;
    static readonly Color32 Green = new Color32(22,125,104,255);
    static readonly Color32 Fine = new Color32(113,129,124,255);
    static readonly Color32 Ink = new Color32(16,34,31,255);

    static Vector2 Polar(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    }

    static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
    {
        var offset = Vector2.Perpendicular(b-a).normalized * (width*.5f);
        int i = mesh.currentVertCount;
        mesh.AddVert(a+offset,color,Vector2.zero);
        mesh.AddVert(b+offset,color,Vector2.zero);
        mesh.AddVert(b-offset,color,Vector2.zero);
        mesh.AddVert(a-offset,color,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2);
        mesh.AddTriangle(i,i+2,i+3);
    }

    static void Arc(VertexHelper v,Vector2 center,float radius,float start,float end,float thickness,Color32 tint)
    {
        var last = center + Polar(start)*radius;
        for(float a=start;a<end;a+=3)
        {
            var next = center + Polar(Mathf.Min(a+3,end))*radius;
            Stroke(v,last,next,thickness,tint);
            last = next;
        }
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        if (shape is Shape.Badge or Shape.Compass or Shape.Mail or Shape.Book)
        {
            void Path(params Vector2[] points)
            {
                for(int i=1;i<points.Length;i++) Stroke(v,points[i-1],points[i],5,Ink);
            }
            switch(shape)
            {
                case Shape.Compass:
                    Arc(v,Vector2.zero,44,0,360,5,Ink);
                    Path(new(-17,-27),new(-10,9),new(19,28),new(10,-9),new(-17,-27));
                    Path(new(-10,9),new(10,-9));
                    break;
                case Shape.Book:
                    foreach(int s in new[]{-1,1})
                    {
                        Path(new(0,23),new(s*17,32),new(s*44,32),new(s*44,-27),new(s*17,-27),new(0,-36));
                        Path(new(s*13,12),new(s*32,12));
                        Path(new(s*13,-3),new(s*32,-3));
                    }
                    Path(new(0,23),new(0,-36));
                    break;
                default:
                    Path(new(-44,-30),new(-44,30),new(44,30),new(44,-30),new(-44,-30));
                    if(shape==Shape.Mail) Path(new(-43,26),new(0,-6),new(43,26));
                    else
                    {
                        Arc(v,new(-18,6),10,0,360,5,Ink);
                        Arc(v,new(-18,-20),16,14,166,5,Ink);
                        Path(new(6,9),new(33,9));
                        Path(new(6,-6),new(25,-6));
                    }
                    break;
            }
            return;
        }
        if (shape == Shape.Plan)
        {
            Arc(v,Vector2.zero,72,0,360,2,Fine);
            for(int i=0;i<6;i++)
            {
                float angle = 90-i*60;
                var axis = Polar(angle);
                var center = axis*266;
                Arc(v,Vector2.zero,102,angle+14,angle+46,4,Ink);
                Arc(v,center,102,angle-166,angle+166,4,Ink);
                Arc(v,center,94,angle-157,angle+157,2,Fine);
                foreach(int side in new[]{-1,1})
                {
                    var edge = Vector2.Perpendicular(axis)*(side*24.7f);
                    Stroke(v,axis*98+edge,axis*168+edge,3.5f,Ink);
                    float a = angle+side*90;
                    Arc(v,center,98,a-8,a+8,4,Ink);
                }
                foreach(float d in new[]{111f,116f,150f,155f})
                    Stroke(v,axis*d-Vector2.Perpendicular(axis)*22,axis*d+Vector2.Perpendicular(axis)*22,2,Fine);
            }
        }
        else if (shape == Shape.Seal)
        {
            // A fan of crossing curves on the right edge of the certificate.
            for(int j=0;j<27;j++)
            {
                float k=j/26f;
                Vector2 last=default;
                for(int i=0;i<=60;i++)
                {
                    float t=i/60f;
                    float x = 144 + 210*k + (1-2*k)*290*t*(1-t) + 34*Mathf.Sin(6.28f*t);
                    var point=new Vector2(Mathf.Min(365,x),148-296*t);
                    if(i>0) Stroke(v,last,point,1.35f,new Color32(22,125,104,145));
                    last=point;
                }
            }
            float bar=-334;
            for(int i=0;bar<38;i++)
            {
                int w=2+((i*7+i/3)%5);
                Stroke(v,new Vector2(bar,-37),new Vector2(bar,-81),w,Ink);
                bar+=w+2+i%3;
            }
            Stroke(v,new Vector2(-326,32),new Vector2(-320,25),4,Color.white);
            Stroke(v,new Vector2(-321,25),new Vector2(-308,40),4,Color.white);
        }
        else if (shape==Shape.Pointer)
        {
            foreach(var p in new[]{new Vector2(0,21),new Vector2(16,-14),new Vector2(0,-8),new Vector2(-16,-14)})
                v.AddVert(p,Green,Vector2.zero);
            v.AddTriangle(0,1,2);
            v.AddTriangle(0,2,3);
        }
        else
        {
            v.AddVert(Vector2.zero,Green,Vector2.zero);
            for(int i=0;i<=48;i++)
            {
                float a=i*Mathf.PI/24;
                float x=20*Mathf.Pow(Mathf.Sin(a),3);
                float y=1.2f*(13*Mathf.Cos(a)-5*Mathf.Cos(2*a)-2*Mathf.Cos(3*a)-Mathf.Cos(4*a))+2;
                v.AddVert(new Vector2(x,y),Green,Vector2.zero);
                if(i>0)v.AddTriangle(0,i,i+1);
            }
        }
    }
}
