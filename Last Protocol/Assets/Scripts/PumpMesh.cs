using System.Collections.Generic;
using UnityEngine;

// A single vertex-coloured mesh per rigid assembly, using the bay's finish channels.
sealed class PumpMesh
{
    readonly List<Vector3> vertices=new(), finish=new(), bay=new();
    readonly List<Color32> colours=new();
    readonly List<int> indices=new();
    readonly Transform station;
    readonly Material material;
    readonly List<Mesh> generated;
    public PumpMesh(Transform station,List<Mesh> generated)
    {
        this.station=station;
        this.generated=generated;
        material=station.GetComponent<MeshRenderer>().sharedMaterial;
    }
    public const int Steel=0xbec5c8, White=0xe6e5df, Black=0x20272a, Mint=0x69c5aa, Brass=0xe5a34e;
    public void Box(float x,float y,float z,float w,float h,float depth,int colour,float angle=0)
    {
        Prism(new(x,y,z),new(w*.707107f,h*.707107f,depth*.5f),Quaternion.Euler(0,0,angle),colour,4);
    }
    public void Disc(float x,float y,float z,float radius,float depth,int colour,int sides=32,bool axial=false)
    {
        Prism(new(x,y,z),new(radius,radius,depth*.5f),Quaternion.Euler(0,axial?90:0,0),colour,sides);
    }
    void Prism(Vector3 centre,Vector3 size,Quaternion rotation,int colour,int sides)
    {
        Vector3 Point(int i,float z)
        {
            float a=(i+.5f)*2*Mathf.PI/sides;
            return centre+rotation*Vector3.Scale(size,new(Mathf.Cos(a),Mathf.Sin(a),z));
        }
        void Add(Vector3 p)
        {
            vertices.Add(p);
            colours.Add(new Color32((byte)(colour>>16),(byte)(colour>>8),(byte)colour,255));
            finish.Add(new Vector3(0,0,colour==Steel?5:colour==0xff4935||colour==0x6affbc?2:0));
        }
        for(int i=0;i<sides;i++)
        {
            int k=vertices.Count;
            var a=Point(i,-1);var b=Point(i+1,-1);
            var c=Point(i+1,1);var d=Point(i,1);
            Add(a);Add(b);Add(c);Add(d);
            Add(centre-rotation*Vector3.forward*size.z);Add(b);Add(a);
            Add(centre+rotation*Vector3.forward*size.z);Add(d);Add(c);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            for(int j=4;j<10;j++)indices.Add(k+j);
        }
    }
    public Transform Part(string name,Transform parent,float x,float y,float z,bool keepReadable=false)
    {
        var t=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
        t.SetParent(parent,false);
        t.localPosition=new(x,y,z);
        var mesh=new Mesh{name=name};
        var matrix=station.parent.worldToLocalMatrix*t.localToWorldMatrix;
        foreach(var p in vertices)bay.Add(matrix.MultiplyPoint3x4(p));
        generated.Add(mesh);
        mesh.SetVertices(vertices);mesh.SetColors(colours);
        mesh.SetUVs(0,finish);mesh.SetUVs(1,bay);
        mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        mesh.UploadMeshData(!keepReadable);
        t.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        vertices.Clear();finish.Clear();bay.Clear();indices.Clear();colours.Clear();
        return t;
    }
}
