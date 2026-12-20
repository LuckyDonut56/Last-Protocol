using UnityEngine.UI;
using UnityEngine;

public class Photo : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject photoPanel;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private InventoryManager inventoryManager;

    private bool isOpen;
    Canvas hud;

    void Awake()
    {
        hud = FindAnyObjectByType<HotbarUI>(FindObjectsInactive.Include)?.GetComponentInParent<Canvas>();
        var art = photoPanel.GetComponentInChildren<RawImage>(true).texture;
        var note = photoPanel.transform.Find("TextDescription").GetComponent<TMPro.TMP_Text>();
        foreach (Transform child in photoPanel.transform) child.gameObject.SetActive(false);
        var shade = DeckUI.ScreenPanel(photoPanel.transform,new Color(.01f,.018f,.025f,.85f));
        var print = DeckUI.Panel(shade,"Print",0,46,536,664,new Color32(228,222,199,255));
        print.localRotation = Quaternion.Euler(0,0,-4);
        var picture = DeckUI.Box(print,"Mila",0,73,478,456).gameObject.AddComponent<RawImage>();
        picture.texture = art;
        picture.uvRect = new Rect(.145f,.325f,.70f,.51f);
        var writing = DeckUI.Label(print,note.text.Trim(),0,-233,490,138,38,new Color32(38,49,65,255));
        writing.font = note.font;
        writing.fontStyle = TMPro.FontStyles.Italic;
        DeckUI.Action(shade,"[ESC]  BACK",0,-405,365,ClosePanel);
    }

    public bool IsOpen => isOpen;
    
    public void Interact()
    {
        if (hud) hud.enabled = false;
        isOpen = true;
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
