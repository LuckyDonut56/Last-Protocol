using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EngineerLaptop : MonoBehaviour, IInteractable
{
    public static EngineerLaptop Active { get; private set; }
    DeviceScreen view;
    GraphicRaycaster input;
    PlayerController player;
    TabletUse device;
    TabletInteraction tablet;
    TMP_Text status, caption;
    Button download;
    float previousScale;

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        device = FindAnyObjectByType<TabletUse>();
        tablet = FindAnyObjectByType<TabletInteraction>();
        var surface = DeckUI.Box(transform,"Engineer display",0,0,1280,800);
        surface.localRotation = Quaternion.Euler(15,0,0);
        surface.localPosition = new Vector3(0,.025f,.11f) +
            surface.localRotation * new Vector3(0,.148f,-.009f);
        surface.localScale = Vector3.one * .00032f;
        var canvas = surface.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        input = surface.gameObject.AddComponent<GraphicRaycaster>();
        input.enabled = false;
        view = new DeviceScreen(surface);

        var t = UITheme.Main;
        DeckUI.ScreenPanel(surface,t.background);
        void Label(string text,float x,float y,float w,float size,Color color)
        {
            DeckUI.Label(surface,text,x,y,w,80,size,color,TextAlignmentOptions.Left);
        }
        Label("КОВЧЕГ   /   ИНЖЕНЕРНАЯ СЛУЖБА",-160,328,820,26,t.mint);
        var exit = DeckUI.Panel(surface,"Exit",476,328,190,66,t.surface);
        DeckUI.Label(exit,"Закрыть",0,0,185,60,26,t.paper);
        TabletInteraction.Bind(exit.GetComponent<Image>(),Close,t.surface);
        DeckUI.Panel(surface,"Rule",0,262,1140,2,t.disabled);
        var title = DeckUI.Label(surface,"Техническая документация",0,174,1140,108,60,t.paper,TextAlignmentOptions.Left);
        title.font = t.Heading;
        title.enableAutoSizing = true;
        title.fontSizeMin = 38;
        title.fontSizeMax = 60;
        Label("Справочник по оборудованию корабля",0,70,1140,37,t.paper);
        Label("Схемы узлов, диагностика и заметки инженера",0,6,1140,31,t.muted);
        status = DeckUI.Label(surface,"",0,-139,1140,100,31,t.mint,TextAlignmentOptions.Left);
        var transfer = DeckUI.Panel(surface,"Download",-250,-266,640,103,t.mint);
        caption = DeckUI.Label(transfer,"",0,0,620,90,35,t.ink);
        TabletInteraction.Bind(transfer.GetComponent<Image>(),Download,t.mint);
        download = transfer.GetComponent<Button>();
        Refresh();
    }

    void Refresh()
    {
        bool installed = tablet && tablet.HasManual;
        bool nearby = device && device.IsCarried;
        download.interactable = !installed && nearby && device.HasCertificate;
        caption.text = installed ? "Справочник установлен" : "Скачать на планшет";
        status.text = installed ? "Откройте «Справочник» на главном экране планшета." :
            Active != this ? "Для передачи подключите разблокированный планшет." :
            !nearby ? "Для передачи возьмите с собой планшет капитана." :
            !device.HasCertificate ? "Сначала разблокируйте планшет капитана." :
            "Подключён планшет капитана Орлова.";
    }

    public void Interact()
    {
        if (Active || !player || !player.enabled || Time.timeScale == 0) return;
        Active = this;
        Refresh();
        view.Focus(player);
        previousScale = Time.timeScale;
        Time.timeScale = 0;
        player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        input.enabled = true;
    }

    void Download()
    {
        if (Active != this) return;
        tablet.InstallManual();
        Refresh();
    }

    void LateUpdate()
    {
        if (Active == this) view.Tick();
    }

    public void Close()
    {
        if (Active != this) return;
        Active = null;
        Refresh();
        input.enabled = false;
        view.Restore();
        Time.timeScale = previousScale;
        if (player) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable() => Close();
}
