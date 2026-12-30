using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshCollider))]
public sealed class FlightTerminal : MonoBehaviour,IInteractable
{
    public static FlightTerminal Active { get; private set; }
    readonly FlightBelt belt = new FlightBelt();
    readonly List<string> history = new List<string>();
    static readonly string[] Commands = {"help","status","scan","shift","map","clear","back","exit"};
    readonly List<string> pages = new List<string>();
    string page = "help";
    FlightDisplay display;
    PlayerController player;
    DeviceScreen view;
    Keyboard keyboard;
    bool enterHeld;
    int index;
    string input="", draft="", note="";
    AudioSource sound;
    AudioClip click, accept, error, ping;
    bool requested;
    ReactorRoom reactor;
    static readonly string CertificateDigits = TabletInteraction.CertificateNumber.Replace("-","");
    public void Discover() => requested=true;

    public TabletUse CarriedTablet
    {
        get
        {
            var inventory = InventoryManager.Instance;
            if (inventory)
                foreach (var slot in inventory.slots)
                    if (slot.item && slot.item.tablet)
                        return slot.item.tablet;
            return null;
        }
    }

    public string Objective
    {
        get
        {
            if (reactor && reactor.MissionStarted) return reactor.Objective;
            if (connected && belt.Done && !belt.HasManeuver) return "Выполните манёвр на терминале";
            var tablet=CarriedTablet;
            if (!tablet) return requested ? "Найдите служебный планшет" : null;
            if (!tablet.HasCertificate) return "Разблокируйте планшет";
            return connected ? null : "Введите код сертификата на терминале";
        }
    }

    void Awake()
    {
        sound=gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.volume=.14f;
        click=Tone(1250,.023f);
        accept=Tone(740,.09f);
        error=Tone(164,.17f);
        ping=Tone(990,.32f);
    }

    static AudioClip Tone(float hz,float duration)
    {
        const int rate=24000;
        var samples=new float[(int)(rate*duration)];
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate;
            samples[i]=Mathf.Sin(2*Mathf.PI*hz*t)*Mathf.Min(1,t*800)*Mathf.Exp(-6*t/duration);
        }
        var clip=AudioClip.Create("Console "+hz,samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    void Start()
    {
        reactor=FindAnyObjectByType<ReactorRoom>();
        display=new FlightDisplay(belt);
        view=new DeviceScreen(display.screen.GetComponent<Canvas>(),transform,false);
        display.Show("","Нажмите E для подключения.");
        display.Refresh("","",default);
        display.SetLock(true);
    }

    bool connected;
    public void Interact()
    {
        Discover();
        if(Active || Keyboard.current==null) return;
        player=FindAnyObjectByType<PlayerController>();
        if(!player) return;
        view.Focus(player);
        if(!connected) display.SetLock(true);
        Active=this;
        player.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=false;
        keyboard=Keyboard.current;
        enterHeld=false;
        keyboard.onTextInput+=Type;
        index=history.Count;
        input=draft=note="";
        sound.PlayOneShot(accept);
    }

    public void Close()
    {
        if(Active!=this) return;
        Active=null;
        keyboard.onTextInput-=Type;
        view.Restore();
        display.SetLock(!connected);
        display.Refresh("","",default);
        if(player) player.enabled=true;
    }

    void OnDisable() => Close();
    void OnDestroy()
    {
        if(display!=null && display.screen) Destroy(display.screen);
        foreach(var clip in new[]{click,accept,error,ping}) if(clip) Destroy(clip);
    }

    void Type(char c)
    {
        if(!connected)
        {
            if(c<'0' || c>'9' || input.Length>=8) return;
            input+=c;
            sound.PlayOneShot(click,.48f);
            display.SetLock(true,input);
            return;
        }
        if(input.Length>=40 || c<32) return;
        if(c>126) { note="Переключитесь на английскую раскладку."; return; }
        input+=char.ToLowerInvariant(c);
        note="";
        sound.PlayOneShot(click,.48f);
    }

    void SubmitCertificate()
    {
        var tablet=CarriedTablet;
        bool valid=input==CertificateDigits && tablet && tablet.HasCertificate;
        input="";
        if(!valid)
        {
            display.SetLock(true,"",!tablet ? "Найдите служебный планшет" :
                !tablet.HasCertificate ? "Разблокируйте планшет" : "Неверный код. Попробуйте ещё раз.");
            sound.PlayOneShot(error);
            return;
        }
        connected=true;
        display.SetLock(false);
        display.Show("","Соединение установлено.\n\nСертификат капитана подтверждён.\n\nВведите help или нажмите F1.");
        sound.PlayOneShot(accept);
    }

    void Update()
    {
        if(connected && CarriedTablet?.HasCertificate!=true)
        {
            connected=false;
            Close();
            display.SetLock(true);
        }
        bool finished=belt.Done;
        int hull=belt.Hull;
        belt.Tick(Time.deltaTime);
        if (reactor)
        {
            if (!reactor.MissionStarted && belt.Done && belt.ManeuverCompleted)
                reactor.BeginMission();
            if (belt.Energy != reactor.Power)
            {
                belt.Energy = reactor.Power;
                if (page=="status") RenderPage();
                display.Refresh(input,note,default);
            }
        }
        if(belt.Hull<hull) sound.PlayOneShot(error);
        if(!finished && belt.Done)
        {
            note="";
            Navigate("scan");
            sound.PlayOneShot(accept);
        }
        if(Active!=this)
        {
            if(belt.Started && !belt.Done) display.Refresh("","",default);
            return;
        }
        view.Tick();
        if(!connected)
        {
            if(keyboard.backspaceKey.wasPressedThisFrame && input.Length>0)
            {
                input=input.Substring(0,input.Length-1);
                display.SetLock(true,input);
            }
            if(keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                enterHeld=true;
                SubmitCertificate();
            }
            return;
        }
        if(keyboard.f1Key.wasPressedThisFrame || (keyboard.backspaceKey.wasPressedThisFrame && input.Length==0))
        {
            note="";
            Execute(keyboard.f1Key.wasPressedThisFrame ? "help" : "back");
        }
        else if(keyboard.backspaceKey.wasPressedThisFrame)
        {
            input=input.Substring(0,input.Length-1);
            note="";
        }
        if(keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
        {
            if(index==history.Count) draft=input;
            index=Mathf.Clamp(index+(keyboard.upArrowKey.wasPressedThisFrame?-1:1),0,history.Count);
            input=index==history.Count ? draft:history[index];
            note="";
        }
        if(keyboard.tabKey.wasPressedThisFrame)
        {
            var options=System.Array.FindAll(Commands,s=>s.StartsWith(input,System.StringComparison.Ordinal));
            note=options.Length>1 ? string.Join("  ",options):"";
            if(options.Length==1) input=options[0]+(options[0]=="shift"?" ":"");
        }
        bool enter=keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed;
        bool submit=!enterHeld && (enter || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
        enterHeld=enter;
        if(submit)
        {
            string line=input.Trim();
            if(line.Length>0)
            {
                if(history.Count>=64) history.RemoveAt(0);
                history.Add(line);
                index=history.Count;
                input=note=draft="";
                Execute(line);
                if(!Active) return;
            }
        }
        Vector2 preview=default;
        string feedback=note;
        if(input.StartsWith("shift ") && ParseShift(input,out var delta))
        {
            feedback=belt.Check(delta) ?? "";
            if(feedback.Length==0) preview=delta;
        }
        display.Refresh(input,feedback,preview);
    }

    static bool ParseShift(string line,out Vector2 delta)
    {
        delta=default;
        var parts=line.Split(' ',System.StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length!=3 || parts[0]!="shift" || !int.TryParse(parts[1],out int x) ||
            !int.TryParse(parts[2],out int y)) return false;
        delta=new Vector2(x,y);
        return true;
    }

    void Execute(string line)
    {
        switch(line)
        {
            case "exit": Close(); return;
            case "back":
                if(pages.Count==0) page="help";
                else
                {
                    page=pages[pages.Count-1];
                    pages.RemoveAt(pages.Count-1);
                }
                RenderPage();
                break;
            case "help":
            case "status":
            case "map":
            case "clear":
                Navigate(line);
                break;
            case "scan":
                belt.Scan();
                Navigate(line);
                sound.PlayOneShot(ping);
                return;
            default:
                if(!ParseShift(line,out var delta))
                {
                    Fail(line.StartsWith("shift")
                        ? "Введите целые координаты, например «shift -8 0»."
                        : "Неизвестная команда. Нажмите F1 для справки.");
                    return;
                }
                var reason=belt.Shift(delta);
                if(reason!=null) { Fail(reason); return; }
                // Refresh updates the live radar every frame, including during the maneuver.
                if (page != "scan")
                    Navigate($"shift {delta.x:0} {delta.y:0}");
                break;
        }
        sound.PlayOneShot(accept);
    }

    void Navigate(string next)
    {
        if(next!=page)
        {
            if(pages.Count>=64) pages.RemoveAt(0);
            pages.Add(page);
            page=next;
        }
        RenderPage();
    }

    // Returning to a page must never execute another maneuver or restart the wave.
    void RenderPage()
    {
        switch(page)
        {
            case "clear": display.Show("",""); break;
            case "help":
                display.Show(page,
                    "help       Список команд\n"+
                    "status     Состояние корабля\n"+
                    "scan       Радар и запуск первой волны\n"+
                    $"shift X Y  Дальность манёвра до {FlightBelt.MaxDistance} единиц\n"+
                    "map        Схема палуб\n"+
                    "clear      Очистить экран\n"+
                    "back       Предыдущий экран\n"+
                    "exit       Закрыть терминал");
                break;
            case "status":
                display.Show(page,$"Корпус             {belt.Hull}%\nТопливо            {belt.Fuel} / 200\nЭнергия            {belt.Energy}%\nУправление         Ручное\nРеактор            {(belt.Energy==100?"В норме":"Ограничение")}\nЖизнеобеспечение   В норме");
                break;
            case "map":
                display.Show(page,"03   Терминал управления  < Вы здесь\n             |\n            Лифт\n             |\n02   Криокамера  ---  Холл\n             |\n01   Нижняя палуба  ---  Реактор");
                break;
            case "scan":
                display.Show(page,belt.Done ? $"Все астероиды позади.\n\nПрочность корпуса    {belt.Hull}%\nРасход топлива       {200-belt.Fuel}" : "",!belt.Done);
                break;
            default:
                display.Show(page,"Манёвр принят.\nВведите scan для обновления координат.");
                break;
        }
    }
    void Fail(string reason)
    {
        note=reason;
        sound.PlayOneShot(error);
    }
}



