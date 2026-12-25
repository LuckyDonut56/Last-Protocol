using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public sealed class VentCover : MonoBehaviour, IInteractable
{
    public Transform[] screws;
    public ItemData screwdriver;
    public PanelDoorOpener cabinet;
    public Transform tool;
    public PlayerController player;
    public bool Removed { get; private set; }
    public bool Inspecting { get; private set; }

    Camera eye;
    PlayerCameraBobbing bob;
    PauseMenu pause;
    Transform plate;
    TMP_Text hint; bool escaped;
    Vector3 home;
    Quaternion rotation;
    float field,zoom;
    readonly float[] turns=new float[4];
    int count;
    Vector3 toolPosition;
    Quaternion toolRotation;
    bool HasTool => System.Array.Exists(InventoryManager.Instance.slots,s=>s.item==screwdriver);
    public string ToolHint => HasTool ? null : "Нужна отвёртка";

    void Start()
    {
        eye=player.GetComponentInChildren<Camera>();
        bob=player.GetComponent<PlayerCameraBobbing>();
        pause=FindAnyObjectByType<PauseMenu>();
        plate=screws[0].parent;
        VentExit.Install(this,plate);
        foreach(var screw in screws)
        {
            var stem=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(stem.GetComponent<Collider>());
            stem.name="Thread";
            stem.transform.SetParent(screw,false);
            stem.transform.localPosition=Vector3.forward*.04f;
            stem.transform.localRotation=Quaternion.Euler(90,0,0);
            stem.transform.localScale=new Vector3(.023f,.04f,.023f);
            stem.GetComponent<Renderer>().sharedMaterial=screw.GetComponentInChildren<Renderer>().sharedMaterial;
        }
        toolPosition=tool.position;
        toolRotation=tool.rotation;
        var canvas=new GameObject("Ventilation hints",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder=14;
        var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);
        var strip=DeckUI.Box(canvas.transform,"Hint",0,0,420,48);
        strip.anchorMin=strip.anchorMax=strip.pivot=new Vector2(0,1);
        strip.anchoredPosition=new Vector2(32,-32);
        var accent=DeckUI.Panel(strip,"Accent",0,0,5,48,new Color32(158,220,201,255));
        accent.anchorMin=Vector2.zero;
        accent.anchorMax=Vector2.up;
        accent.pivot=new Vector2(0,.5f);
        accent.sizeDelta=new Vector2(5,0);
        hint=DeckUI.Label(strip,"",22,0,398,48,24,new Color32(147,213,192,255),TextAlignmentOptions.Left);
        var rect=hint.rectTransform;
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,.5f);
        hint.fontStyle=FontStyles.Bold;
    }

    void ShowHint(string message)
    {
        if(hint.text==message) return;
        hint.text=message;
        float width=Mathf.Ceil(hint.preferredWidth)+2;
        float height=Inspecting ? 84 : 48;
        hint.rectTransform.sizeDelta=new Vector2(width,height);
        var strip=(RectTransform)hint.transform.parent;
        strip.anchorMin=strip.anchorMax=strip.pivot=Inspecting ? Vector2.right : Vector2.up;
        strip.anchoredPosition=Inspecting ? new Vector2(-32,32) : new Vector2(32,-32);
        strip.sizeDelta=new Vector2(width+22,height);
    }

    public void Interact()
    {
        if(Removed || Inspecting || !HasTool) return;
        Inspecting=true;
        home=eye.transform.localPosition;
        rotation=eye.transform.localRotation;
        field=eye.fieldOfView;
        player.enabled=bob.enabled=pause.enabled=InventoryManager.Instance.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        zoom=0;
    }

    void Leave()
    {
        eye.transform.SetLocalPositionAndRotation(home,rotation);
        eye.fieldOfView=field;
        player.enabled=pause.enabled=InventoryManager.Instance.enabled=true;
        bob.enabled=!player.GetComponent<VentCrawl>().Low;
        Inspecting=false;
    }

    void LateUpdate()
    {
        if(Removed && transform.parent.InverseTransformPoint(player.transform.position).z>3.64f) escaped=true;
        bool visible=Time.timeScale>0 && !SceneFade.Waking && !FlightTerminal.Active && !escaped;
        hint.transform.parent.gameObject.SetActive(visible && !(Removed && Inspecting));
        if(!visible) return;
        if(!Inspecting)
        {
            // The inventory's Q action deletes the item. Keep the escape route possible.
            if(!Removed && !tool && !HasTool)
                tool=Instantiate(screwdriver.worldPrefab,toolPosition,toolRotation).transform;
            ShowHint("Выберитесь из комнаты");
            return;
        }
        if(Removed) return;
        ShowHint("ЛКМ — винт\nEsc — отойти");
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){ Leave(); return; }
        zoom=Mathf.Min(1,zoom+Time.deltaTime*2.5f);
        float k=Mathf.SmoothStep(0,1,zoom);
        eye.transform.SetPositionAndRotation(
            Vector3.Lerp(eye.transform.parent.TransformPoint(home),transform.position-transform.forward*1.24f,k),
            Quaternion.Slerp(eye.transform.parent.rotation*rotation,transform.rotation,k));
        eye.fieldOfView=Mathf.Lerp(field,55,k);
        var mouse=Mouse.current;
        if(zoom<1 || mouse==null || !mouse.leftButton.isPressed) return;
        var point=mouse.position.ReadValue();
        for(int i=0;i<screws.Length;i++)
        {
            if(turns[i]>=1) continue;
            var screen=(Vector2)eye.WorldToScreenPoint(screws[i].position);
            if(Vector2.Distance(point,screen)>Screen.height*.059f) continue;
            Turn(i,Time.deltaTime);
            break;
        }
    }

    void Turn(int i,float dt)
    {
        if(!Inspecting || turns[i]>=1) return;
        turns[i]=Mathf.Min(1,turns[i]+dt/.82f);
        var screw=screws[i];
        float u=turns[i];
        screw.localRotation=Quaternion.Euler(0,0,-720*u);
        var pos=screw.localPosition;
        pos.z=-.056f-.072f*u;
        screw.localPosition=pos;
        if(u<1) return;
        StartCoroutine(DropScrew(screw));
        if(++count!=4) return;
        Removed=true;
        GetComponent<BoxCollider>().enabled=false;
        StartCoroutine(Release());
    }

    System.Collections.IEnumerator DropScrew(Transform screw)
    {
        screw.SetParent(transform,true);
        var origin=screw.position;
        float distance=origin.y-transform.position.y+.49f;
        for(float t=0;4.905f*t*t<distance;t+=Time.deltaTime)
        {
            screw.position=origin-transform.forward*(.48f*t)-Vector3.up*(4.905f*t*t);
            screw.Rotate(400*Time.deltaTime,0,-540*Time.deltaTime);
            yield return null;
        }
        screw.gameObject.SetActive(false);
    }

    System.Collections.IEnumerator Release()
    {
        yield return new WaitForSeconds(.16f);
        yield return VentExit.Fall(plate,false);
        Leave();
    }
}
