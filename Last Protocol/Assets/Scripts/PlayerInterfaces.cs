using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerInterfaces : MonoBehaviour
{
    [SerializeField] float interactDistance = 2.8f;
    Camera playerCamera;
    InteractionOutline outline;
    MonoBehaviour focus;
    GameObject hint;
    TMP_Text toolHint, actionLabel;
    WirePuzzle puzzle;
    FlightTerminal flight;
    ReactorRoom reactor;
    TabletInteraction tablet;
    RectTransform objective;
    TMP_Text objectiveLabel;

    void Start()
    {
        playerCamera = GetComponentInChildren<Camera>();
        puzzle = FindAnyObjectByType<WirePuzzle>(FindObjectsInactive.Include);
        outline = new InteractionOutline();
        var hud = new GameObject("Interaction", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = 1;
        var t = UITheme.Main;
        var row = DeckUI.Panel(hud.transform,"Interaction",0,-72,226,50,UITheme.Alpha(t.background,.86f));
        DeckUI.Panel(row,"Key",-81,0,64,50,t.mint);
        DeckUI.Label(row,"[E]",-81,0,64,50,t.smallSize,t.ink).font = t.Numbers;
        actionLabel = DeckUI.Label(row,"",32,0,162,50,t.smallSize,t.paper);
        actionLabel.enableAutoSizing = true;
        actionLabel.fontSizeMin = 16;
        actionLabel.fontSizeMax = t.smallSize;
        hint = row.gameObject;
        hint.SetActive(false);
        toolHint = DeckUI.Label(hud.transform,"",0,-72,440,50,t.smallSize,t.mint);
        toolHint.gameObject.SetActive(false);
        flight = FindAnyObjectByType<FlightTerminal>();
        reactor = FindAnyObjectByType<ReactorRoom>();
        tablet = FindAnyObjectByType<TabletInteraction>();
        objective = DeckUI.Box(hud.transform,"Access objective",0,0,660,48);
        objective.anchorMin = objective.anchorMax = objective.pivot = Vector2.up;
        objective.anchoredPosition = new Vector2(32,-32);
        DeckUI.Panel(objective,"Accent",-327,0,5,48,new Color32(158,220,201,255));
        objectiveLabel = DeckUI.Label(objective,"",11,0,638,48,24,new Color32(147,213,192,255),TextAlignmentOptions.Left);
        objectiveLabel.fontStyle = FontStyles.Bold;
        objectiveLabel.enableAutoSizing=true;
        objectiveLabel.fontSizeMin=18;
        objectiveLabel.fontSizeMax=24;
        objectiveLabel.textWrappingMode=TextWrappingModes.NoWrap;
        objective.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        bool showGoal = Time.timeScale>0 || (tablet && tablet.IsOpen && !tablet.IsUnlocked);
        string goal = flight && !FlightTerminal.Active && (!reactor || !reactor.Inspecting) && showGoal
            ? flight.Objective : null;
        if(goal==null && showGoal && !FlightTerminal.Active && ServerRoom.Current)
            goal=ServerRoom.Current.Objective;
        objective.gameObject.SetActive(goal!=null);
        if(goal!=null) objectiveLabel.text=goal;
    }

    void Update()
    {
        var eye = playerCamera.transform;
        if (Time.timeScale == 0 || Cursor.lockState != CursorLockMode.Locked ||
            !Physics.Raycast(eye.position, eye.forward, out var hit, interactDistance))
        {
            Clear();
            return;
        }

        var action = hit.collider.GetComponentInParent<IInteractable>();
        var target = action as MonoBehaviour;
        if (!target || !target.isActiveAndEnabled ||
            (target is LiftButton button && !button.Available) ||
            (target is ReactorPoint point && !point.Available) ||
            (target is ServerPoint server && !server.Available) ||
            (target is VentExit exit && !exit.CanKick) ||
            (target is PanelCloseupController && puzzle && puzzle.IsSolved))
        {
            Clear();
            return;
        }

        if (focus != target)
        {
            focus = target;
            outline.SetTarget(target);
        }
        actionLabel.text = target switch
        {
            LiftButton lift => lift.Label,
            ReactorPoint station => station.ActionLabel,
            ServerPoint service => service.Label,
            VentExit => "Выбить",
            TabletUse or ItemPickup or Multimeter or ThermalImager => "Взять",
            EngineerLaptop => "Ноутбук",
            PanelDoorOpener door => door.IsOpen ? "Закрыть" : "Открыть",
            Photo or VentCover => "Осмотреть",
            _ => "Открыть"
        };

        string message = target is VentCover vent ? vent.ToolHint : null;
        if (target is LiftButton key) message = key.Hint;
        if (target is ReactorPoint control) message = control.Hint;
        if (target is ServerPoint device) message = device.Hint;
        if (target is FlightTerminal terminal) terminal.Discover();
        if (target is TabletUse or Multimeter or ThermalImager && !System.Array.Exists(InventoryManager.Instance.slots,s=>s.IsEmpty()))
            message = "Инвентарь заполнен";
        hint.SetActive(message == null);
        toolHint.gameObject.SetActive(message != null);
        if (message != null) toolHint.text = message;
        else if (Keyboard.current?.eKey.wasPressedThisFrame == true)
        {
            Clear();
            action.Interact();
            return;
        }
        outline.Draw(playerCamera);
    }

    void Clear()
    {
        focus = null;
        if (hint) hint.SetActive(false);
        if (toolHint) toolHint.gameObject.SetActive(false);
    }

    void OnDisable() => Clear();
    void OnDestroy() => outline?.Dispose();
}

