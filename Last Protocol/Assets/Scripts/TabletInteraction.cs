using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class TabletInteraction : MonoBehaviour
{
    [SerializeField] GameObject tabletPanel;
    [SerializeField] TMP_InputField passwordInput;
    [SerializeField] TMP_Text statusText;
    [SerializeField] PlayerController playerController;
    const string TabletPin = "0711";
    public const string CertificateNumber = "0748-3921";
    public bool IsOpen { get; private set; }
    bool unlocked;
    public bool IsUnlocked => unlocked;
    bool restoreInventory;

    readonly Graphic[] dots = new Graphic[4];
    RectTransform keypad;
    TMP_FontAsset tabletFont;
    static readonly Color TextColor = new Color32(16,34,31,255);
    RectTransform card;
    TMP_Text header;
    DeviceScreen view;
    GraphicRaycaster raycaster;
    bool lowering;
    TabletUse owner;
    readonly GameObject[] pages = new GameObject[4];
    GameObject home, navigation, manualIcon;
    EngineeringManual manual;
    public bool HasManual => manual != null;
    readonly Color accent = new Color32(22,125,104,255);
    RectTransform marker, lowerDeck, bridge, technicalDeck;
    TMP_Text deckName, clock;
    TMP_FontAsset displayFont;
    int lastMinute = -1;
    static readonly Color Paper = new Color32(244,245,242,255);
    static readonly Color Muted = new Color32(113,129,124,255);
    static readonly Color Rule = new Color32(214,222,219,255);
    static readonly Color Mint = new Color32(184,232,216,255);
    const float LowerScale = 24.8f / 1.3f, UpperScale = 53f / 1.3f;

    public void Mount(Transform device)
    {
        owner = device.GetComponent<TabletUse>();
        view = new DeviceScreen(GetComponent<Canvas>(),device,true);
        raycaster = GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;
        tabletPanel.SetActive(true);
    }

    void LateUpdate()
    {
        if (!IsOpen || !view.MoveTablet(lowering)) return;
        if (lowering) FinishClose();
        else raycaster.enabled = true;
    }

    void Awake()
    {
        var background = tabletPanel.GetComponent<Image>();
        if (background) background.color = Color.clear;
        foreach (Transform child in tabletPanel.transform)
            if (child != passwordInput.transform) child.gameObject.SetActive(false);
        var hidden = passwordInput.gameObject.AddComponent<CanvasGroup>();
        hidden.alpha = 0;
        hidden.blocksRaycasts = false;
        tabletFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        card = DeckUI.ScreenPanel(tabletPanel.transform,Color.white);
        card.name = "TabletScreen";
        StatusBar();
        header = Text(card,"Введите PIN",0,345,800,56);
        keypad = DeckUI.Box(card,"Keypad",0,0,640,1080);
        for (int i=0;i<4;i++)
        {
            var ring = Circle(keypad,(i-1.5f)*70,259,31,TextColor);
            dots[i] = Circle(ring.transform,0,0,23,Color.white);
        }
        for (int i=0;i<10;i++)
        {
            string digit = i.ToString();
            int index = i==0 ? 10 : i-1;
            var key = Circle(keypad,(index%3-1)*188,125-(index/3)*146,124,Color.white);
            key.name = "Digit "+digit;
            Text(key.transform,digit,0,0,124,60);
            Bind(key,()=>EditPin(digit),new Color32(235,235,235,255));
        }
        var cancel = Text(keypad,"Отмена",-188,-313,170,37);
        Bind(cancel,Close,TextColor);
        var erase = DeckUI.Panel(keypad,"Backspace",188,-313,124,124,Color.clear);
        var icon = DeckUI.Box(erase,"Delete",0,0,84,54);
        Line(icon,-35,11,31,45);
        Line(icon,-35,-11,31,-45);
        Line(icon,6,22,62,0);
        Line(icon,6,-22,62,0);
        Line(icon,36,0,46,90);
        Line(icon,7,0,28,45);
        Line(icon,7,0,28,-45);
        Bind(erase.GetComponent<Image>(),()=>EditPin(null),Color.clear);
        statusText = Text(card,"",0,-449,760,30);
        passwordInput.onFocusSelectAll = false;
        passwordInput.characterValidation = TMP_InputField.CharacterValidation.Digit;
        passwordInput.characterLimit = 4;
        passwordInput.onValueChanged.AddListener(CheckDigits);
        statusText.enableAutoSizing = true;
        statusText.fontSizeMin = 16;
        statusText.fontSizeMax = 30;
        statusText.alignment = TextAlignmentOptions.Center;
    }

    TMP_Text Text(Transform parent,string value,float x,float y,float width,float size)
    {
        var label = DeckUI.Label(parent,value,x,y,width,size*1.7f,size,TextColor);
        label.font = tabletFont;
        label.fontStyle = FontStyles.Bold;
        return label;
    }

    static Graphic Circle(Transform parent,float x,float y,float diameter,Color color)
    {
        var circle = DeckUI.Box(parent,"Circle",x,y,diameter,diameter).gameObject.AddComponent<SliderThumb>();
        circle.color = color;
        circle.raycastTarget = false;
        return circle;
    }

    static void Line(Transform parent,float x,float y,float length,float angle)
    {
        DeckUI.Panel(parent,"Stroke",x,y,length,4,TextColor).localRotation = Quaternion.Euler(0,0,angle);
    }

    void StatusBar()
    {
        clock = DeckUI.Label(card,"",92,-51,136,50,26,TextColor); clock.font = UITheme.Main.Body; UpdateClock();
        clock.rectTransform.anchorMin = clock.rectTransform.anchorMax = Vector2.up;
        var battery = DeckUI.Panel(card,"Battery",-166,-51,46,24,TextColor);
        battery.anchorMin = battery.anchorMax = Vector2.one;
        DeckUI.Panel(battery,"Inset",0,0,40,18,Paper);
        DeckUI.Panel(battery,"Charge",-2,0,32,12,TextColor);
        DeckUI.Panel(battery,"Terminal",27,0,3,10,TextColor);
        var padlock = DeckUI.Box(card,"Lock",0,-45,40,40);
        padlock.anchorMin = padlock.anchorMax = new Vector2(.5f,1);
        Circle(padlock,0,9,22,TextColor);
        Circle(padlock,0,9,15,Color.white);
        DeckUI.Panel(padlock,"Body",0,-7,32,25,TextColor);
        DeckUI.Panel(padlock,"Inset",0,-7,25,18,Color.white);
    }

    internal static void Bind(Graphic graphic,UnityEngine.Events.UnityAction action,Color normal)
    {
        graphic.raycastTarget = true;
        graphic.color = Color.white;
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.navigation = new Navigation {mode=Navigation.Mode.None};
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = normal;
        colors.highlightedColor = normal == Color.clear ? new Color(0,0,0,.04f) : normal*.9f;
        colors.pressedColor = normal == Color.clear ? new Color(0,0,0,.1f) : normal*.72f;
        colors.fadeDuration = .07f;
        button.colors = colors;
        button.onClick.AddListener(action);
    }

    void EditPin(string digit)
    {
        if (!IsOpen || unlocked) return;
        string pin = passwordInput.text;
        if (digit != null) passwordInput.text = pin + digit;
        else if (pin.Length>0) passwordInput.text = pin.Substring(0,pin.Length-1);
        passwordInput.caretPosition = passwordInput.text.Length;
    }

    public void OpenTablet()
    {
        if (IsOpen || view == null) return;
        view.Focus(playerController);
        lowering = false;
        IsOpen = true;
        var inventory = InventoryManager.Instance;
        restoreInventory = inventory && inventory.enabled;
        if (restoreInventory) inventory.enabled = false;
        Time.timeScale = 0f;
        playerController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (unlocked) return;
        passwordInput.SetTextWithoutNotify("");
        CheckDigits("");
        statusText.color = UITheme.Main.ink;
        statusText.text = "";
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    void CheckDigits(string digits)
    {
        if (unlocked) return;
        for (int i=0; i<4; i++)
            dots[i].color = i<digits.Length ? TextColor : Color.white;
        if (digits.Length>0) statusText.text = "";
        if (digits.Length == 4) SubmitPassword();
    }

    public void SubmitPassword()
    {
        if (!IsOpen || unlocked || passwordInput.text.Length != 4) return;
        if (passwordInput.text == TabletPin)
        {
            unlocked = true;
            passwordInput.readOnly = true;
            keypad.gameObject.SetActive(false);
            passwordInput.DeactivateInputField();
            passwordInput.gameObject.SetActive(false);
            statusText.gameObject.SetActive(false);
            header.gameObject.SetActive(false);
            card.Find("Lock").gameObject.SetActive(false);
            BuildApps();
            return;
        }

        statusText.color = UITheme.Main.warning;
        CheckDigits("");
        statusText.text = "Неверный PIN";
        passwordInput.SetTextWithoutNotify("");
        passwordInput.ActivateInputField();
    }

    void UpdateClock()
    {
        var now = System.DateTime.Now;
        int minute = now.Hour*60+now.Minute;
        if (minute==lastMinute) return;
        lastMinute = minute;
        clock.text = now.ToString("HH:mm",System.Globalization.CultureInfo.InvariantCulture);
    }

    TMP_Text Heading(Transform parent,string value,float x,float y,float width,float size,bool centered=false)
    {
        var t = DeckUI.Label(parent,value,x,y,width,size*1.6f,size,TextColor,
            centered ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
        t.font = displayFont;
        t.fontStyle = FontStyles.Bold;
        t.enableAutoSizing = true;
        t.fontSizeMin = size*.78f;
        t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    void Body(Transform parent,string value,float y)
    {
        var t = DeckUI.Label(parent,value,0,y,736,114,31,TextColor,TextAlignmentOptions.TopLeft);
        t.font = tabletFont;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMin = 26;
        t.fontSizeMax = 31;
        t.lineSpacing = 10;
    }

    static void Draw(Transform parent,TabletInk.Shape shape,float x,float y,float w,float h)
    {
        var ink = DeckUI.Box(parent,shape.ToString(),x,y,w,h).gameObject.AddComponent<TabletInk>();
        ink.shape = shape;
        ink.raycastTarget = false;
    }

    void BuildApps()
    {
        displayFont = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Protocol/Unbounded"));
        card.GetComponent<Image>().color = Paper;
        DeckUI.Panel(card,"Separator",313,489,2,38,Rule);
        var close = DeckUI.Panel(card,"Close",353,489,74,76,Color.clear);
        Bind(close.GetComponent<Image>(),Close,Color.clear);
        Line(close,0,0,32,45);
        Line(close,0,0,32,-45);
        home=DeckUI.Box(card,"Home",0,0,840,1080).gameObject;
        Heading(home.transform,"Капитан Орлов",0,331,736,59);
        Heading(home.transform,"КОВЧЕГ   /   ЛИЧНЫЙ ПЛАНШЕТ",0,411,736,21).color=accent;
        DeckUI.Panel(home.transform,"Divider",0,245,736,2,Rule);
        navigation=DeckUI.Box(card,"Navigation",0,414,736,80).gameObject;
        var back=DeckUI.Panel(navigation.transform,"Home button",-240,0,256,74,Mint);
        Heading(back,"На главный",0,0,236,24,true);
        Bind(back.GetComponent<Image>(),()=>OpenApp(-1),Mint);
        string[] names = {"Авторизация","Карта","Сообщения","Справочник"};
        var icons=new[]{TabletInk.Shape.Badge,TabletInk.Shape.Compass,TabletInk.Shape.Mail,TabletInk.Shape.Book};
        Color[] colors={Mint,new Color32(207,225,244,255),new Color32(250,223,193,255),new Color32(221,215,244,255)};
        for(int i=0;i<names.Length;i++)
        {
            int index=i;
            var app=DeckUI.Panel(home.transform,names[i],i%2==0?-190:190,71-309*(i/2),350,277,Color.white);
            Bind(app.GetComponent<Image>(),()=>OpenApp(index),Color.white);
            Circle(app,0,31,145,colors[i]);
            Draw(app,icons[i],0,31,110,110);
            Heading(app,names[i],0,-78,326,31,true);
            if(i==3) manualIcon=app.gameObject;
            pages[i]=DeckUI.Box(card,names[i]+" / content",0,0,840,1080).gameObject;
        }
        manualIcon.SetActive(false);

        var auth = pages[0].transform;
        Heading(auth,"Капитан Орлов",0,286,736,60);
        var seal=DeckUI.Panel(auth,"Certificate",0,56,736,298,Mint);
        Circle(seal,-317,32,40,accent);
        Draw(seal,TabletInk.Shape.Seal,0,0,736,298);
        DeckUI.Label(seal,"ПЕРСОНАЛЬНЫЙ СЕРТИФИКАТ",-85,102,500,45,21,accent,TextAlignmentOptions.Left);
        Heading(seal,"Сертификат действителен",-36,32,496,27);
        DeckUI.Label(seal,CertificateNumber,-184,-112,300,44,24,TextColor,TextAlignmentOptions.Left);
        Heading(auth,"Права доступа",0,-173,736,33);
        Body(auth,"Сертификат открывает рабочие функции терминала.",-261);
        DeckUI.Panel(auth,"Rule",0,-305,736,2,Rule);

        BuildMap(pages[1].transform);
        var mail = pages[2].transform;
        Heading(mail,"Входящие",0,286,736,60);
        Message(mail,155,"Инженер","09:32","Капитан, левый терминал снова барахлит. Пользуйтесь правым.");
        Message(mail,-82,"Штурман","09:17","Впереди несколько скоплений обломков. Советую чаще проверять радар.");
        Message(mail,-319,"Мила","08:56","Пап, когда увидишь Венеру, пришли мне фотографию! Я хочу её нарисовать.",true);
        OpenApp(-1);
    }

    void Message(Transform parent,float y,string sender,string time,string body,bool personal=false)
    {
        var title=Heading(parent,sender,personal ? -65 : -120,y,496,35);
        DeckUI.Label(parent,time,276,y,184,54,25,Muted,TextAlignmentOptions.Right);
        Body(parent,body,y-112);
        if (personal)
        {
            title.color=accent;
            Draw(parent,TabletInk.Shape.Heart,-347,y,46,46);
        }
        else DeckUI.Panel(parent,"Rule",0,y-185,736,2,Rule);
    }

    public bool InstallManual()
    {
        if (!owner || !owner.HasCertificate || HasManual) return false;
        manual = new EngineeringManual(pages[3].transform);
        manualIcon.SetActive(true);
        OpenApp(-1);
        return true;
    }

    void OpenApp(int index)
    {
        home.SetActive(index<0);
        navigation.SetActive(index>=0);
        for (int i=0;i<pages.Length;i++) pages[i].SetActive(i==index);
        if (index==1) UpdateMap();
        if (index==3) manual.Open();
    }

    void BuildMap(Transform parent)
    {
        deckName=Heading(parent,"",0,286,736,60);
        var plan=DeckUI.Box(parent,"Plan",0,-140,740,740);
        technicalDeck=DeckUI.Box(plan,"01",0,0,740,740);
        foreach(float diameter in new[]{668f,508f,42f})
        {
            Circle(technicalDeck,0,0,diameter,TextColor);
            Circle(technicalDeck,0,0,diameter-8,Paper);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            DeckUI.Panel(technicalDeck,"Passage",side*252,0,16,38,Paper);
            DeckUI.Panel(technicalDeck,"Passage",0,side*252,38,16,Paper);
        }
        Heading(technicalDeck,"Оранжерея",0,286,240,23,true);
        Heading(technicalDeck,"Реактор",-122,122,168,24,true);
        Heading(technicalDeck,"Лифт",0,-58,146,25,true);
        lowerDeck=DeckUI.Box(plan,"02",0,0,740,740);
        bridge=DeckUI.Box(plan,"03",0,0,740,740);
        Draw(lowerDeck,TabletInk.Shape.Plan,0,0,740,740);
        string[] rooms={"Свободно","Экипаж","Столовая","Каюты","Медблок","Криоотсек"};
        for(int i=0;i<rooms.Length;i++)
        {
            float a=(90-i*60)*Mathf.Deg2Rad;
            float x=266*Mathf.Cos(a), y=266*Mathf.Sin(a);
            if(rooms[i].Length>2) Heading(lowerDeck,rooms[i],x,y,184,25,true);
            else DeckUI.Label(lowerDeck,rooms[i],x,y,120,54,30,Muted);
        }
        Heading(lowerDeck,"Лифт",0,-28,136,26,true);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*24;
            Line(lowerDeck,x,16,32,90);
            Line(lowerDeck,x-5,16-side*11,15,-side*45);
            Line(lowerDeck,x+5,16-side*11,15,side*45);
        }
        foreach(float diameter in new[]{668f,122f})
        {
            Circle(bridge,0,0,diameter,TextColor);
            Circle(bridge,0,0,diameter-8,Paper);
        }
        Heading(bridge,"Лифт",0,0,146,25,true);
        DeckUI.Panel(bridge,"Console",0,-188,235,86,TextColor);
        Heading(bridge,"Терминалы",0,-188,226,25,true).color=Paper;
        marker=DeckUI.Box(plan,"Player",0,0,60,60);
        Circle(marker,0,0,60,Paper);
        Circle(marker,0,0,54,Mint);
        Draw(marker,TabletInk.Shape.Pointer,0,0,46,46);
    }

    void OnDestroy()
    {
        if (displayFont) Destroy(displayFont);
    }
    void UpdateMap()
    {
        var player = playerController.transform;
        var position = player.position;
        bool upper = position.y >= 3;
        bool bottom = position.y < -3.8f;
        if (bottom != technicalDeck.gameObject.activeSelf || upper != bridge.gameObject.activeSelf || deckName.text.Length==0)
        {
            bridge.gameObject.SetActive(upper);
            technicalDeck.gameObject.SetActive(bottom);
            lowerDeck.gameObject.SetActive(!upper && !bottom);
            deckName.text = upper ? "Палуба 03" : bottom ? "Палуба 01" : "Палуба 02";
        }
        marker.anchoredPosition = new Vector2(position.x,position.z)*(upper ? UpperScale : bottom ? 334f / 25f : LowerScale);
        marker.localRotation = Quaternion.Euler(0,0,-player.eulerAngles.y);
    }

    void Update()
    {
        UpdateClock();
        if (IsOpen && unlocked && pages[1] && pages[1].activeSelf) UpdateMap();
        if (IsOpen && !lowering && !unlocked && !passwordInput.isFocused &&
            UnityEngine.InputSystem.Mouse.current?.leftButton.wasReleasedThisFrame == true)
            passwordInput.ActivateInputField();
    }

    public void Close()
    {
        if (!IsOpen || lowering) return;
        view.BeginStow();
        lowering = true;
        raycaster.enabled = false;
        passwordInput.DeactivateInputField();
        if (!unlocked) CheckDigits("");
    }

    void FinishClose()
    {
        view.Restore();
        owner.Stow();
        IsOpen = false;
        if (restoreInventory && InventoryManager.Instance)
            InventoryManager.Instance.enabled = true;
        Time.timeScale = 1f;
        playerController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}

