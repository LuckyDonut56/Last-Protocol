using UnityEngine;

public class TabletUse : MonoBehaviour, IInteractable
{
    [SerializeField] private TabletInteraction tabletWindow;
    ItemData item;
    MeshRenderer model;
    Collider hitbox;
    Canvas screen;
    Camera eye;
    bool carried;
    public bool HasCertificate => carried && tabletWindow.IsUnlocked;
    public bool IsCarried => carried;
    Quaternion flat;

    void Start()
    {
        model = GetComponent<MeshRenderer>();
        hitbox = GetComponent<Collider>();
        screen = tabletWindow.GetComponent<Canvas>();
        eye = FindAnyObjectByType<PlayerController>().GetComponentInChildren<Camera>();
        flat = transform.rotation;
        tabletWindow.Mount(transform);
        item = ScriptableObject.CreateInstance<ItemData>();
        item.itemName = "Планшет";
        item.tablet = this;
        item.icon = CreateIcon();
    }

    public void Interact()
    {
        var bag = InventoryManager.Instance;
        if (carried || tabletWindow.IsOpen || !bag || !bag.AddItem(item)) return;
        carried = true;
        hitbox.enabled = false;
        bag.SelectSlot(System.Array.FindIndex(bag.slots,slot=>slot.item==item));
        tabletWindow.OpenTablet();
    }

    public void Stow()
    {
        if (!carried) return;
        model.enabled = screen.enabled = false;
    }

    public void OpenCarried()
    {
        if (!carried || tabletWindow.IsOpen) return;
        // Start below the camera, even when the player is on a different deck.
        transform.SetPositionAndRotation(eye.transform.TransformPoint(.08f,-.38f,.25f),
            eye.transform.rotation * Quaternion.Inverse(screen.transform.localRotation));
        model.enabled = screen.enabled = true;
        tabletWindow.OpenTablet();
    }

    public bool TryDrop()
    {
        if (!carried || tabletWindow.IsOpen) return false;
        var origin = eye.transform.position;
        var forward = eye.transform.parent.forward;
        var flags = QueryTriggerInteraction.Ignore;
        // Keep the slot occupied unless a reachable, clear surface was found.
        for (float reach=1.15f; reach>.5f; reach-=.15f)
        {
            var start = origin + forward*reach;
            if (Physics.Linecast(origin,start,Physics.DefaultRaycastLayers,flags)) continue;
            if (!Physics.Raycast(start,Vector3.down,out var hit,2.35f,Physics.DefaultRaycastLayers,flags)
                || hit.normal.y < .98f || hit.collider.attachedRigidbody) continue;
            var point = hit.point + Vector3.up*.012f;
            if (Physics.CheckBox(point+Vector3.up*.02f,new Vector3(.16f,.023f,.16f),
                Quaternion.identity,Physics.DefaultRaycastLayers,flags)) continue;
            transform.SetPositionAndRotation(point,flat);
            carried = false;
            model.enabled = screen.enabled = hitbox.enabled = true;
            return true;
        }
        return false;
    }

    static Sprite CreateIcon()
    {
        var texture = new Texture2D(64,64,TextureFormat.RGBA32,false);
        var pixels = new Color32[64*64];
        for (int y=3;y<61;y++)
        for (int x=9;x<55;x++)
        {
            if ((x<11 || x>52) && (y<5 || y>58)) continue;
            Color32 color = new Color32(202,199,230,255);
            if (x>=12 && x<=51 && y>=7 && y<=57) color = new Color32(16,34,31,255);
            if (x>=16 && x<=47 && y>=35 && y<=52) color = new Color32(141,232,193,255);
            if (x>=16 && x<=42 && (y==28 || y==27 || y==21 || y==20)) color = Color.white;
            pixels[y*64+x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    void OnDestroy()
    {
        if (!item) return;
        if (item.icon)
        {
            Destroy(item.icon.texture);
            Destroy(item.icon);
        }
        Destroy(item);
    }
}
