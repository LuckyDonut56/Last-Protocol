using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ThermalImager : MonoBehaviour, IInteractable
{
    const string Live="ЛКМ — стоп-кадр\nПКМ — приблизить\nR — палитра    Q — положить";
    const string Still="ЛКМ — продолжить\nПКМ — приблизить\nQ — положить";
    [SerializeField] Transform body;
    Camera eye;
    PlayerController player;
    Collider hitbox;
    Transform dock;
    Vector3 dockPosition;
    Quaternion dockRotation;
    ItemData item;
    ThermalSensor sensor;
    RawImage feed;
    TMP_Text reading, status;
    Canvas screen;
    bool carried, frozen, whiteHot;
    int lastTemperature;
    float nextFrame, warningUntil, zoom;

    public bool InHand => carried && body.gameObject.activeSelf;
    public bool Docked => dock && transform.parent==dock;
    bool AimingAtDock => dock && Physics.Raycast(eye.transform.position,eye.transform.forward,out var hit,
        2.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.transform==dock;
    public string Hint => AimingAtDock ? "Q — вернуть на подставку" :
        Time.unscaledTime<warningUntil ? "Нет места для прибора" : frozen?Still:Live;

    void Start()
    {
        player=FindAnyObjectByType<PlayerController>();
        eye=player.GetComponentInChildren<Camera>();
        hitbox=GetComponent<Collider>();
        dock=transform.parent;
        dockPosition=transform.localPosition;
        dockRotation=transform.localRotation;
        item=ScriptableObject.CreateInstance<ItemData>();
        item.itemName="Тепловизор";
        item.imager=this;
        item.icon=Icon();
        BuildScreen();
    }

    void BuildScreen()
    {
        var face=DeckUI.Box(body,"IR-02",0,0,640,440);
        screen=face.gameObject.AddComponent<Canvas>();
        screen.renderMode=RenderMode.WorldSpace;
        face.localPosition=new Vector3(-.009f,0,-.029f);
        face.localScale=Vector3.one*.00025f;
        feed=DeckUI.Box(face,"Thermal image",0,0,640,440).gameObject.AddComponent<RawImage>();
        feed.raycastTarget=false;
        Color ink=new Color32(6,19,26,240);
        DeckUI.Panel(face,"Readout",-194,170,222,72,ink);
        reading=DeckUI.Label(face,"",-194,170,218,70,47,Color.white);
        reading.fontStyle=FontStyles.Bold;
        DeckUI.Panel(face,"Mode",-207,-180,196,52,ink);
        status=DeckUI.Label(face,"",-207,-180,196,50,28,UITheme.Main.mint);
        foreach(int sign in new[]{-1,1})
        {
            DeckUI.Panel(face,"Scale tick",248,sign*192,80,46,ink);
            DeckUI.Label(face,sign>0?"90":"0",248,sign*192,78,44,31,Color.white);
            for(int i=0;i<2;i++)
            {
                var color=i==0?ink:Color.white;
                DeckUI.Panel(face,"Sight",sign*23,0,27,7-i*4,color);
                DeckUI.Panel(face,"Sight",0,sign*23,7-i*4,27,color);
            }
        }
        DeckUI.Panel(face,"Centre",0,0,6,6,Color.white);
        screen.enabled=false;
    }

    public void Interact()
    {
        var bag=InventoryManager.Instance;
        if(carried || !bag || !bag.AddItem(item)) return;
        carried=true;
        hitbox.enabled=false;
        bag.SelectSlot(System.Array.FindIndex(bag.slots,s=>s.item==item));
        transform.SetParent(eye.transform,false);
        screen.enabled=false;
    }

    public void HandleInput()
    {
        if(!InHand || !player.enabled) return;
        if(Mouse.current?.leftButton.wasPressedThisFrame==true)
        {
            frozen=!frozen;
            nextFrame=0;
        }
        if(!frozen && Keyboard.current?.rKey.wasPressedThisFrame==true)
        {
            whiteHot=!whiteHot;
            nextFrame=0;
        }
    }

    void Place(Transform parent,Vector3 position,Quaternion rotation)
    {
        carried=false;
        screen.enabled=false;
        body.gameObject.SetActive(true);
        transform.SetParent(parent,false);
        transform.localScale=Vector3.one;
        transform.SetLocalPositionAndRotation(position,rotation);
        hitbox.enabled=true;
    }

    public bool TryDrop()
    {
        if(!carried) return false;
        if(AimingAtDock)
        {
            Place(dock,dockPosition,dockRotation);
            return true;
        }
        Vector3 forward=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
        var rotation=Quaternion.LookRotation(Vector3.down,forward);
        var origin=eye.transform.position;
        for(float reach=1.2f;reach>.45f;reach-=.12f)
        {
            var start=origin+forward*reach;
            if(Physics.Linecast(origin,start,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(start,Vector3.down,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || hit.normal.y<.99f || hit.rigidbody) continue;
            var point=hit.point+Vector3.up*.091f;
            if(Physics.CheckBox(point-rotation*Vector3.up*.05f,new Vector3(.118f,.145f,.083f),rotation,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
            Place(null,point,rotation);
            return true;
        }
        warningUntil=Time.unscaledTime+1.8f;
        return false;
    }

    void LateUpdate()
    {
        if(!carried) return;
        var bag=InventoryManager.Instance;
        bool visible=bag && bag.enabled && bag.slots[bag.SelectedSlot].item==item &&
            player && player.enabled && Time.timeScale>0;
        if(!visible)
        {
            if(body.gameObject.activeSelf) body.gameObject.SetActive(false);
            screen.enabled=false;
            return;
        }
        if(!screen.enabled)
        {
            body.gameObject.SetActive(true);
            sensor??=new ThermalSensor();
            sensor.Prepare(player.transform);
            feed.texture=sensor.Image;
            feed.material=sensor.Display;
            nextFrame=0;
            frozen=false;
            zoom=0;
            lastTemperature=-2;
            screen.enabled=true;
        }
        bool raised=Mouse.current?.rightButton.isPressed==true;
        zoom=Mathf.MoveTowards(zoom,raised?1:0,Time.unscaledDeltaTime*6);
        float height=.29f*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
        float size=Mathf.Min(1,eye.aspect/1.48f)*height/.20f;
        var low=new Vector3(-height*eye.aspect*.54f,-height*.4f,.32f);
        transform.localPosition=Vector3.Lerp(low,new Vector3(.018f*size,0,.32f),zoom);
        transform.localScale=Vector3.one*size*Mathf.Lerp(1.06f,2.18f,zoom);
        transform.localRotation=Quaternion.Slerp(Quaternion.Euler(5,-9,3),Quaternion.identity,zoom);
        if(!frozen && Time.unscaledTime>=nextFrame)
        {
            sensor.Capture(eye,whiteHot);
            nextFrame=Time.unscaledTime+.05f;
        }
        status.text=frozen?"СТОП":whiteHot?"МОНО":"СПЕКТР";
        if(lastTemperature==sensor.Temperature) return;
        lastTemperature=sensor.Temperature;
        reading.text=lastTemperature<=0?"-- °C":lastTemperature+" °C";
    }

    static Sprite Icon()
    {
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
        var pixels=new Color32[4096];
        for(int y=4;y<58;y++)
        for(int x=4;x<60;x++)
        {
            if(y<21 && (x<24 || x>39)) continue;
            Color32 c=new Color32(166,199,201,255);
            if(y>=24 && y<55 && x>6 && x<57) c=new Color32(23,39,52,255);
            if(y>=27 && y<52 && x>9 && x<52)
            {
                float t=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(33,41))/17f);
                c=Color.Lerp(new Color32(30,83,210,255),new Color32(255,108,20,255),t);
            }
            pixels[y*64+x]=c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    void OnDestroy()
    {
        sensor?.Dispose();
        if(!item) return;
        Destroy(item.icon.texture);
        Destroy(item.icon);
        Destroy(item);
    }
}
