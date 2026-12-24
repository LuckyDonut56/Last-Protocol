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
    TMP_Text hint;
    Vector3 home;
    Quaternion rotation;
    float field,zoom;
    readonly float[] turns=new float[4];
    int count;
    Vector3 toolPosition;
    Quaternion toolRotation;
    bool Equipped => InventoryManager.Instance.slots[InventoryManager.Instance.SelectedSlot].item==screwdriver;

    void Start()
    {
        eye=player.GetComponentInChildren<Camera>();
        bob=player.GetComponent<PlayerCameraBobbing>();
        pause=FindAnyObjectByType<PauseMenu>();
        plate=screws[0].parent;
        toolPosition=tool.position;
        toolRotation=tool.rotation;
        var canvas=new GameObject("Ventilation hints",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder=14;
        var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);
        var strip=DeckUI.Panel(canvas.transform,"Hint",0,-52,980,56,UITheme.Alpha(UITheme.Main.background,.91f));
        strip.anchorMin=strip.anchorMax=new Vector2(.5f,1);
        strip.anchoredPosition=Vector2.down*52;
        hint=DeckUI.Label(strip,"",0,0,960,54,24,UITheme.Main.mint);
        hint.font=UITheme.Main.Numbers;
    }

    public void Interact()
    {
        if(Removed || Inspecting || !Equipped) return;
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
        var pos=transform.InverseTransformPoint(player.transform.position);
        bool visible=Time.timeScale>0 && !SceneFade.Waking && !FlightTerminal.Active && pos.z<3.6f;
        hint.transform.parent.gameObject.SetActive(visible);
        if(!visible) return;
        if(!Inspecting)
        {
            // The inventory's Q action deletes the item. Keep the escape route possible.
            if(!Removed && !tool && !System.Array.Exists(InventoryManager.Instance.slots,s=>s.item==screwdriver))
                tool=Instantiate(screwdriver.worldPrefab,toolPosition,toolRotation).transform;
            hint.text=Removed ? "Удерживайте Ctrl и двигайтесь вперёд, чтобы проползти в холл" :
                tool ? (cabinet.IsOpen ? "E   Подберите отвёртку в щитке" : "E   Откройте щиток у двери и возьмите отвёртку") :
                Equipped ? "E   Осмотрите нижнюю решётку у капсул" : "Выберите отвёртку в инвентаре";
            return;
        }
        hint.text="Удерживайте ЛКМ на винте     /     Esc — отойти";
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
        turns[i]=Mathf.Min(1,turns[i]+dt/.65f);
        screws[i].localRotation=Quaternion.Euler(0,0,turns[i]*540);
        if(turns[i]<1) return;
        screws[i].gameObject.SetActive(false);
        if(++count!=4) return;
        plate.gameObject.SetActive(false);
        GetComponent<BoxCollider>().enabled=false;
        Removed=true;
        Leave();
    }
}
