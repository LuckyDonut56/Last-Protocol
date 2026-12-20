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
        var t = UITheme.Main;
        var row = DeckUI.Panel(hud.transform,"Interaction",0,-72,226,50,UITheme.Alpha(t.background,.86f));
        DeckUI.Panel(row,"Key",-81,0,64,50,t.mint);
        DeckUI.Label(row,"[E]",-81,0,64,50,t.smallSize,t.ink).font = t.Numbers;
        DeckUI.Label(row,"INTERACT",32,0,162,50,t.smallSize,t.paper);
        hint = row.gameObject;
        hint.SetActive(false);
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
            hint.SetActive(true);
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
        if (hint) hint.SetActive(false);
    }

    void OnDisable() => Clear();
    void OnDestroy() => outline?.Dispose();
}
