using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class Photo : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject photoPanel;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private InventoryManager inventoryManager;

    private bool isOpen;
    Canvas hud;
    RectTransform print;
    GameObject front, back;
    bool reversed;
    float turn;

    void Awake()
    {
        AttachToLocker();
        hud = FindAnyObjectByType<HotbarUI>(FindObjectsInactive.Include)?.GetComponentInParent<Canvas>();
        var art = photoPanel.GetComponentInChildren<RawImage>(true).texture;
        var note = photoPanel.transform.Find("TextDescription").GetComponent<TMPro.TMP_Text>();
        foreach (Transform child in photoPanel.transform) child.gameObject.SetActive(false);
        var shade = DeckUI.ScreenPanel(photoPanel.transform,UITheme.Alpha(UITheme.Main.background,.85f));
        print = DeckUI.Panel(shade,"Print",0,46,536,664,new Color32(228,222,199,255));
        print.localRotation = Quaternion.Euler(0,0,-4);
        print.GetComponent<Image>().raycastTarget = true;
        print.gameObject.AddComponent<Button>().onClick.AddListener(Flip);
        front = DeckUI.Box(print,"Front",0,0,536,664).gameObject;
        var picture = DeckUI.Box(front.transform,"Mila",0,73,478,456).gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        picture.texture = art;
        picture.uvRect = new Rect(.145f,.325f,.70f,.51f);
        DeckUI.Label(front.transform,note.text.Trim(),0,-233,490,138,38,UITheme.Main.ink);
        back = DeckUI.Box(print,"Back",0,0,536,664).gameObject;
        const string message =
            "Семь лет. Уже семь.\n\n" +
            "А я до сих пор помню\nто ноябрьское утро,\nкогда впервые взял её\nна руки.";
        DeckUI.Label(back.transform,message,0,0,456,590,29,UITheme.Main.ink,
            TMPro.TextAlignmentOptions.Left);
        DeckUI.Label(back.transform,"07.11.2178",0,-258,456,50,29,UITheme.Main.ink,
            TMPro.TextAlignmentOptions.Right);
        AddControls(shade);
    }

    void AttachToLocker()
    {
        var ship = transform.parent;
        var locker = ship ? ship.Find("Locker") : null;
        if (!locker) return;
        // The original Sirnik prefab still places the photo in the cryo room.
        if (Vector3.Distance(transform.localPosition,new Vector3(-11.11902f,-.656405f,2.465503f)) < .05f)
            transform.SetLocalPositionAndRotation(new Vector3(-1.138378f,-.06f,-14.646f),
                new Quaternion(-.100946f,.589101f,.7647287f,-.2407489f));
        transform.SetParent(locker,true);
    }

    void AddControls(RectTransform shade)
    {
        DeckUI.Action(shade,"[ESC]  Назад",0,-405,365,ClosePanel);
        var hint = DeckUI.Box(shade,"Flip hint",0,0,342,48);
        hint.anchorMin = hint.anchorMax = hint.pivot = Vector2.right;
        hint.anchoredPosition = new Vector2(-32,32);
        DeckUI.Panel(hint,"Accent",-168,0,5,48,new Color32(158,220,201,255));
        var label = DeckUI.Label(hint,"ПКМ — перевернуть фото",11,0,320,48,24,
            new Color32(147,213,192,255),TMPro.TextAlignmentOptions.Left);
        label.fontStyle = TMPro.FontStyles.Bold;
    }

    void Flip() => reversed = !reversed;

    void Update()
    {
        if (!isOpen) return;
        if (Mouse.current?.rightButton.wasPressedThisFrame == true) Flip();
        float target = reversed ? 1 : 0;
        if (turn == target) return;
        turn = Mathf.MoveTowards(turn,target,Time.unscaledDeltaTime / .32f);
        print.localScale = new Vector3(Mathf.Abs(Mathf.Cos(turn * Mathf.PI)),1,1);
        front.SetActive(turn < .5f);
        back.SetActive(turn >= .5f);
    }

    public bool IsOpen => isOpen;
    
    public void Interact()
    {
        if (hud) hud.enabled = false;
        isOpen = true;
        reversed = false;
        turn = 0;
        print.localScale = Vector3.one;
        front.SetActive(true);
        back.SetActive(false);
        photoPanel.SetActive(true);
        Time.timeScale = 0f;
        playerController.enabled = false;
        inventoryManager.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ClosePanel()
    {
        if (hud) hud.enabled = true;
        isOpen = false;
        photoPanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        playerController.enabled = true;
        inventoryManager.enabled = true;
    }
}
