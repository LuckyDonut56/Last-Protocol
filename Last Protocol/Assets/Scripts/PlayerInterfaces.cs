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
    TextMeshProUGUI hint;
    WirePuzzle puzzle;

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
        hint = new GameObject("Action", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        hint.transform.SetParent(hud.transform, false);
        hint.rectTransform.sizeDelta = new Vector2(360,48);
        hint.rectTransform.anchoredPosition = Vector2.down * 62;
        hint.alignment = TextAlignmentOptions.Center;
        hint.raycastTarget = false;
        hint.fontSize = 25;
        hint.fontStyle = FontStyles.Bold;
        hint.outlineWidth = .22f;
        hint.enabled = false;
    }

    void Update()
    {
        var eye = playerCamera.transform;
        if (SceneFade.Waking || Time.timeScale == 0 || Cursor.lockState != CursorLockMode.Locked ||
            !Physics.Raycast(eye.position, eye.forward, out var hit, interactDistance))
        {
            Clear();
            return;
        }

        var action = hit.collider.GetComponentInParent<IInteractable>();
        var target = action as MonoBehaviour;
        if (!target || !target.isActiveAndEnabled ||
            (target is PanelCloseupController && puzzle && puzzle.IsSolved))
        {
            Clear();
            return;
        }

        if (focus != target)
        {
            focus = target;
            outline.SetTarget(target);
            string verb = target switch
            {
                ItemPickup => "Pick up",
                PanelDoorOpener door => door.IsOpen ? "Close" : "Open",
                TabletUse => "Use",
                _ => "Inspect"
            };
            hint.text = "<color=#E5B94F>[E]</color>  " + verb;
            hint.enabled = true;
        }

        if (Keyboard.current?.eKey.wasPressedThisFrame == true)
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
        if (hint) hint.enabled = false;
    }

    void OnDisable() => Clear();
    void OnDestroy() => outline?.Dispose();
}
