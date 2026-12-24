using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;

public static class VentBuilder
{
    const string Folder="Assets/VentPrototype";
    public const string ScenePath="Assets/Scenes/VentPrototype.unity";
    static Transform duct;
    static Material steel, dark, trim, mint, brass;
    static Material Finish(string name,Color color,float glow=0)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Smoothness",.31f);
            if(glow>0){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*glow); }
            AssetDatabase.CreateAsset(m,path);
        }
        return m;
    }

    static Transform Part(Transform parent,string name,Vector3 pos,Vector3 size,Material mat,bool solid=false)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name;
        g.transform.SetParent(parent,false);
        g.transform.localPosition=pos;
        g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g.transform;
    }

    static Transform Group(Transform parent,string name,Vector3 pos)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        return t;
    }

    struct Vertex
    {
        public Vector3 position,normal,local;
        public Vector2 uv;
        public Vector4 tangent;
        public Vertex Mix(Vertex b,float k)=>new Vertex {
            position=Vector3.Lerp(position,b.position,k),local=Vector3.Lerp(local,b.local,k),
            normal=Vector3.Lerp(normal,b.normal,k).normalized,uv=Vector2.Lerp(uv,b.uv,k),
            tangent=Vector4.Lerp(tangent,b.tangent,k)
        };
    }

    // Keep the part of each triangle outside the duct. Only clip the two wall copies.
    static void Cut(string name)
    {
        var f=GameObject.Find(name).GetComponent<MeshFilter>();
        var src=f.sharedMesh;
        var verts=src.vertices; var normals=src.normals; var uv=src.uv; var tangents=src.tangents;
        var points=verts.Select((p,i)=>new Vertex{position=p,
            local=duct.InverseTransformPoint(f.transform.TransformPoint(p)), normal=normals[i],
            uv=uv[i],tangent=tangents.Length==0 ? Vector4.zero:tangents[i]}).ToArray();
        var output=new List<Vertex>();
        var mesh=new Mesh{name=name+" with maintenance hatch"};
        var sections=new List<int[]>();
        var bound=new Bounds(new Vector3(0,.404f,2.17f),new Vector3(1.064f,.818f,3.26f));
        for(int sub=0;sub<src.subMeshCount;sub++){
            var ids=new List<int>();
            void Emit(List<Vertex> polygon){
                if(polygon.Count<3)return;
                int first=output.Count;output.AddRange(polygon);
                for(int j=2;j<polygon.Count;j++){
                    ids.Add(first);ids.Add(first+j-1);ids.Add(first+j);
                }
            }
            var tri=src.GetTriangles(sub);
            for(int i=0;i<tri.Length;i+=3){
                var p=new List<Vertex>{points[tri[i]],points[tri[i+1]],points[tri[i+2]]};
                for(int face=0;face<6 && p.Count>0;face++){
                    int axis=face/2,sign=face%2==0?1:-1;
                    float D(Vertex v)=>sign*(v.local[axis]-bound.center[axis])-bound.extents[axis];
                    var inside=new List<Vertex>();var outside=new List<Vertex>();
                    var prev=p[p.Count-1];
                    foreach(var v in p){
                        float a=D(prev),b=D(v);
                        if((a<0)!=(b<0)){
                            var split=prev.Mix(v,a/(a-b));
                            inside.Add(split);outside.Add(split);
                        }
                        (b<0?inside:outside).Add(v);
                        prev=v;
                    }
                    Emit(outside); p=inside;
                }
            }
            sections.Add(ids.ToArray());
        }
        mesh.SetVertices(output.Select(v=>v.position).ToArray());
        mesh.SetNormals(output.Select(v=>v.normal).ToArray());
        mesh.SetUVs(0,output.Select(v=>v.uv).ToArray());
        mesh.SetTangents(output.Select(v=>v.tangent).ToArray());
        mesh.subMeshCount=sections.Count;
        for(int i=0;i<sections.Count;i++)mesh.SetTriangles(sections[i],i);
        string path=Folder+"/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);mesh=old;}
        else AssetDatabase.CreateAsset(mesh,path);
        f.sharedMesh=mesh;
        // The hall has two overlapping MeshColliders referencing its original wall.
        foreach(var collider in f.GetComponents<MeshCollider>())
            if(collider.sharedMesh==src) collider.sharedMesh=mesh;
    }

    static void Frame(float z)
    {
        foreach(float s in new[]{-1f,1f}){
            Part(duct,"Posts",new Vector3(s*.515f,.4f,z),new Vector3(.06f,.8f,.07f),trim);
            Part(duct,"Rails",new Vector3(0,.4f+s*.375f,z),new Vector3(1,.05f,.07f),trim);
        }
    }

    public static void Build()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","VentPrototype");
        steel=Finish("Galvanized",new Color(.27f,.35f,.36f),.11f);
        trim=Finish("Ribs",new Color(.41f,.48f,.47f),.18f);
        dark=Finish("Graphite",new Color(.085f,.12f,.13f),.06f);
        mint=Finish("Guide",new Color(.28f,.89f,.72f),1.7f);
        brass=Finish("Fasteners",new Color(.95f,.65f,.23f),.65f);
        duct=Group(null,"VentilationSystem",new Vector3(-6,-1.055f,6.04f));
        duct.rotation=Quaternion.Euler(0,108,0);
        var ship=PrefabUtility.GetOutermostPrefabInstanceRoot(GameObject.Find("Cryo room"));
        if(ship)PrefabUtility.UnpackPrefabInstance(ship,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        Cut("Cryo room");Cut("Hall");
        GameObject.Find("Vent.005").SetActive(false);
        foreach(float s in new[]{-1f,1f}){
            Part(duct,"Side",new Vector3(s*.538f,.4f,2.17f),new Vector3(.05f,.82f,3.14f),steel,true);
            Part(duct,"Deck",new Vector3(0,.4f+s*.403f,2.17f),new Vector3(1.1f,.044f,3.14f),steel,true);
            Part(duct,"Guide strip",new Vector3(s*.475f,.052f,2.17f),new Vector3(.012f,.01f,3.12f),mint);
        }
        for(int i=0;i<=5;i++)Frame(.60f+i*.628f);
        var ramp=Part(duct,"Hall threshold",new Vector3(0,-.076f,4.06f),new Vector3(1.04f,.035f,.72f),steel,true);
        ramp.localRotation=Quaternion.Euler(12,0,0);
        for(int i=0;i<16;i++)Part(duct,"Tread",new Vector3(0,.021f,.7f+i*.195f),new Vector3(.84f,.006f,.04f),dark);
        var cover=Group(duct,"Access grille",new Vector3(0,.4f,.55f));
        cover.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.09f,.81f,.065f);
        var gate=cover.gameObject.AddComponent<VentCover>();
        var plate=Group(cover,"Grille",Vector3.zero);
        Part(plate,"Backing",Vector3.zero,new Vector3(1.07f,.79f,.035f),dark);
        for(int i=-4;i<=4;i++){
            var slat=Part(plate,"Louvre",new Vector3(0,.068f*i,-.041f),new Vector3(.87f,.042f,.052f),steel);
            slat.localRotation=Quaternion.Euler(-25,0,0);
        }
        gate.screws=new Transform[4];
        int n=0;
        foreach(float x in new[]{-.48f,.48f})foreach(float y in new[]{-.333f,.333f}){
            var bolt=Group(plate,"Screw",new Vector3(x,y,-.056f));
            gate.screws[n++]=bolt;
            var head=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            head.transform.SetParent(bolt,false);
            head.transform.localRotation=Quaternion.Euler(90,0,0);
            head.transform.localScale=new Vector3(.07f,.018f,.07f);
            head.GetComponent<Renderer>().sharedMaterial=brass;
            Object.DestroyImmediate(head.GetComponent<Collider>());
            Part(bolt,"Slot",new Vector3(0,0,-.019f),new Vector3(.054f,.011f,.004f),dark);
        }
        Part(plate,"Identification",new Vector3(0,.35f,-.022f),new Vector3(.22f,.015f,.012f),mint);
        var player=Object.FindAnyObjectByType<PlayerController>();
        player.gameObject.AddComponent<VentCrawl>();
        gate.player=player;
        gate.cabinet=Object.FindAnyObjectByType<PanelDoorOpener>();
        Object.FindAnyObjectByType<PanelCloseupController>().enabled=false;
        foreach(var door in Object.FindObjectsByType<DoorsControllers>())
            if(new SerializedObject(door).FindProperty("WirePuzzle").objectReferenceValue)Object.DestroyImmediate(door);
        var pickup=Object.FindAnyObjectByType<ItemPickup>();
        gate.tool=pickup.transform;
        gate.screwdriver=pickup.itemData;
        Debug.Log("VENT tool "+pickup.name+" "+pickup.GetComponent<Renderer>().bounds+" cabinet "+gate.cabinet.GetComponent<Renderer>().bounds+" bob "+player.GetComponent<PlayerCameraBobbing>());
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new System.Exception("Cannot save prototype");
        Debug.Log("VENT BUILT");
    }
}
