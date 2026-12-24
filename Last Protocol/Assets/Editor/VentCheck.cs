using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Linq;
using System;
public static class VentCheck
{
    static IEnumerator test;
    public static void Play(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run this test from Unity batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool("checkDuct",true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]static void Init(){EditorApplication.update+=Tick;}
    static void Tick(){
        if(!Application.isPlaying||!SessionState.GetBool("checkDuct",false)||Time.frameCount<10)return;
        try{
            if(test==null)test=Check();
            if(!test.MoveNext())End(0);
        }catch(Exception e){Debug.LogException(e);End(1);}
    }
    static void End(int code){SessionState.SetBool("checkDuct",false);EditorApplication.Exit(code);}
    static void Shot(string name,Camera cam,Vector3 p,Vector3 dir){
        var c=new GameObject("Capture").AddComponent<Camera>();c.CopyFrom(cam);
        c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(dir));
        c.targetTexture=new RenderTexture(1280,720,24);
        c.Render();RenderTexture.active=c.targetTexture;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
        System.IO.File.WriteAllBytes("Logs/"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=null;c.enabled=false;
    }
    static IEnumerator Check(){
        while(SceneFade.Waking)yield return null;
        var gate=UnityEngine.Object.FindAnyObjectByType<VentCover>();
        var tr=gate.transform.parent; var forward=tr.forward;
        var p=gate.player;var cam=p.GetComponentInChildren<Camera>();
        var body=p.GetComponent<CharacterController>();var crawl=p.GetComponent<VentCrawl>();
        void Place(Vector3 pos){
            body.enabled=false;p.transform.position=pos;body.enabled=true;Physics.SyncTransforms();
        }
        void Ray(Vector3 target){
            var dir=target-cam.transform.position;
            Debug.Log("VENT RAY "+string.Join(" ",Physics.RaycastAll(cam.transform.position,dir,dir.magnitude+.09f).OrderBy(z=>z.distance).Select(h=>h.collider.name)));
        }
        Place(new Vector3(-8.17f,-.08f,1.9f));
        var tool=gate.tool.GetComponent<Renderer>().bounds.center;
        Ray(tool);gate.cabinet.Interact();
        float time=Time.time+1.4f;while(Time.time<time)yield return null;
        Ray(tool);
        Shot("Cabinet",cam,cam.transform.position,tool-cam.transform.position);
        gate.tool.GetComponent<ItemPickup>().Interact();yield return null;
        p.transform.rotation=tr.rotation;
        Place(tr.TransformPoint(0,1,-.87f));yield return null;
        Ray(gate.transform.position);
        Shot("Entry",cam,cam.transform.position,gate.transform.position-cam.transform.position);
        gate.Interact();
        time=Time.time+.5f;while(Time.time<time)yield return null;
        Debug.Log("VENT INSPECT "+gate.Inspecting);
        Shot("Cover",cam,cam.transform.position,cam.transform.forward);
        var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
        for(int i=0;i<4;i++){
            var state=new UnityEngine.InputSystem.LowLevel.MouseState{position=cam.WorldToScreenPoint(gate.screws[i].position),buttons=1};
            time=Time.time+2.5f;
            while(gate.screws[i].gameObject.activeSelf && Time.time<time){
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,state);
                UnityEngine.InputSystem.InputSystem.Update();
                gate.SendMessage("LateUpdate");
                yield return null;
            }
            Debug.Log("VENT mouse "+i+" removed "+!gate.screws[i].gameObject.activeSelf);
            if(gate.screws[i].gameObject.activeSelf)throw new Exception("Screw did not release");
        }
        time=Time.time+2;
        while(gate.Inspecting && Time.time<time)yield return null;
        if(!gate.Removed || gate.Inspecting)throw new Exception("Stuck inspecting");
        Shot("Fallen",cam,cam.transform.position,gate.transform.position-cam.transform.position);
        var exit=UnityEngine.Object.FindAnyObjectByType<VentExit>();
        if(!exit || exit.CanKick)throw new Exception("Exit accessible from room");
        Debug.Log("VENT OPEN "+gate.Removed);
        crawl.SetLow(true); Physics.SyncTransforms();
        for(int pass=0;pass<2;pass++){
            for(int i=0;i<(pass==0?320:400);i++){
                var before=body.transform.position;
                var dir=forward*(pass==0?1:-1);
                body.Move(dir*.02f);
                body.Move(Vector3.down*.01f);
                if(i%30==0 && Vector3.Dot(body.transform.position-before,dir)<.005f)
                {
                    Debug.Log("VENT HIT "+tr.InverseTransformPoint(body.transform.position)+" "+string.Join(", ",Physics.OverlapSphere(body.transform.position,.395f).Select(c=>c.name)));
                    if(i>150)break;
                }
                if(pass==0 && i==161){
                    if(!exit.CanKick || tr.InverseTransformPoint(body.transform.position).z>2.85f)throw new Exception("Exit unreachable or missing");
                    Ray(exit.transform.position);
                    Shot("ExitClosed",cam,cam.transform.position,forward);
                    crawl.enabled=false;
                    exit.Interact();
                    time=Time.time+1;
                    while(Time.time<time)yield return null;
                    crawl.enabled=true;
                    if(!exit.Open || exit.GetComponent<Collider>().enabled)throw new Exception("Kick failed");
                }
                if(i==142){
                    crawl.SetLow(false);
                    Debug.Log("VENT inside "+tr.InverseTransformPoint(body.transform.position)+" low="+crawl.Low);
                    if(!crawl.Low)throw new Exception("Standing inside duct");
                    if(pass==0)Shot("Inside",cam,cam.transform.position,forward);
                }
            }
            var local=tr.InverseTransformPoint(body.transform.position);
            crawl.SetLow(false);
            Debug.Log("VENT exit "+pass+" "+local+" low="+crawl.Low);
            if((pass==0?local.z<4:local.z>0)||crawl.Low)throw new Exception("Blocked exit");
            if(pass==0){Shot("HallExit",cam,tr.TransformPoint(0,.72f,5.2f),tr.TransformPoint(0,.4f,2.9f)-tr.TransformPoint(0,.72f,5.2f));crawl.SetLow(true);}
        }
        yield return null;
    }
}


