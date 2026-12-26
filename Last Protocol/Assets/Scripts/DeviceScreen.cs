using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Display planes in Sirnik mesh space, measured in metres before FBX scale conversion.
public sealed class DeviceScreen
{
    readonly RectTransform rect;
    readonly Transform handheld;
    Vector3 restPosition;
    Quaternion restRotation;
    Collider tabletCollider;
    bool colliderEnabled;
    Camera eye;
    ChromaticAberration aberration;
    float previousIntensity;
    PlayerCameraBobbing bob;
    Canvas hud;
    bool bobEnabled, hudEnabled;
    Vector3 home;
    Quaternion rotation;
    float fov, near, progress;

    public DeviceScreen(Canvas canvas, Transform device, bool tablet)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler) scaler.enabled = false;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 0;
        rect = (RectTransform)canvas.transform;
        rect.SetParent(device, false);
        rect.pivot = Vector2.one * .5f;
        if (tablet) handheld = device;
        rect.sizeDelta = new Vector2(tablet ? 840 : 1920, 1080);
        Vector3 center = tablet ? new Vector3(0,0,.005f) : new Vector3(.321325f,-.015365f,-.045135f);
        Vector3 right = tablet ? new Vector3(-.703f,-.711f,0) : new Vector3(-1.00822f,-.47014f,0);
        Vector3 up = tablet ? new Vector3(-.711f,.703f,0) : new Vector3(.06971f,-.14949f,.61557f);
        rect.localRotation = Quaternion.LookRotation(Vector3.Cross(right,up),up);
        rect.localPosition = (center - rect.localRotation * Vector3.forward * (tablet ? .00075f : .002f)) / 100;
        float height = tablet ? .216f : .635f;
        float width = tablet ? .168f : 1.111f;
        rect.localScale = new Vector3(width / rect.sizeDelta.x,height / rect.sizeDelta.y,height / rect.sizeDelta.y) / 100;
    }

    // A world-space display already fitted to the device.
    public DeviceScreen(RectTransform surface) => rect = surface;

    public void Focus(PlayerController player)
    {
        eye = player.GetComponentInChildren<Camera>();
        foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            if (!volume.isActiveAndEnabled || !volume.isGlobal || !volume.sharedProfile ||
                !volume.sharedProfile.Has<ChromaticAberration>()) continue;
            // Use the runtime instance so the saved scene profile stays intact.
            if (!volume.profile.TryGet(out ChromaticAberration effect) || !effect.active) continue;
            aberration = effect;
            previousIntensity = effect.intensity.value;
            effect.intensity.value = 0f;
            break;
        }
        rect.GetComponent<Canvas>().worldCamera = eye;
        home = eye.transform.localPosition;
        rotation = eye.transform.localRotation;
        fov = eye.fieldOfView;
        near = eye.nearClipPlane;
        eye.nearClipPlane = Mathf.Min(near,.015f);
        progress = 0;
        if (handheld)
        {
            restPosition = handheld.position;
            restRotation = handheld.rotation;
            tabletCollider = handheld.GetComponent<Collider>();
            colliderEnabled = tabletCollider && tabletCollider.enabled;
            if (tabletCollider) tabletCollider.enabled = false;
        }
        bob = player.GetComponent<PlayerCameraBobbing>();
        bobEnabled = bob && bob.enabled;
        if (bob) bob.enabled = false;
        hud = Object.FindAnyObjectByType<HotbarUI>(FindObjectsInactive.Include)?.GetComponentInParent<Canvas>();
        hudEnabled = hud && hud.enabled;
        if (hud) hud.enabled = false;
    }

    public void BeginStow()
    {
        restPosition = handheld.position;
        restRotation = handheld.rotation;
        progress = 0;
    }

    public bool MoveTablet(bool lowering)
    {
        progress = Mathf.MoveTowards(progress,1,
            Time.unscaledDeltaTime / (lowering ? .34f : .52f));
        float t = Mathf.SmoothStep(0,1,progress);
        var camera = eye.transform;
        if (lowering)
        {
            var pocket = camera.TransformPoint(.13f,-.48f,.14f);
            var tilt = camera.rotation * Quaternion.Euler(26,-12,-18) * Quaternion.Inverse(rect.localRotation);
            handheld.SetPositionAndRotation(Vector3.Lerp(restPosition,pocket,t),
                Quaternion.Slerp(restRotation,tilt,t));
            return progress == 1;
        }
        float distance = Mathf.Max(.25f,.206f / eye.aspect) /
            (1.72f * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad));
        var held = camera.TransformPoint(0,-.005f,distance + .006f);
        var facing = camera.rotation * Quaternion.Euler(3,0,-1) * Quaternion.Inverse(rect.localRotation);
        // Lift clear of the tabletop before turning the display toward the player.
        var arc = Vector3.up * (.13f * Mathf.Sin(t * Mathf.PI));
        handheld.SetPositionAndRotation(Vector3.Lerp(restPosition,held,t) + arc,
            Quaternion.Slerp(restRotation,facing,Mathf.SmoothStep(0,1,t)));
        return progress == 1;
    }

    public void Tick()
    {
        if (!eye) return;
        progress = Mathf.Min(1,progress + Time.unscaledDeltaTime / .48f);
        float t = Mathf.SmoothStep(0,1,progress);
        const float targetFov = 45;
        var size = Vector3.Scale(rect.sizeDelta,rect.lossyScale);
        float distance = Mathf.Max(size.y,size.x/eye.aspect) / (1.82f * Mathf.Tan(targetFov * .5f * Mathf.Deg2Rad));
        var parent = eye.transform.parent;
        eye.fieldOfView = Mathf.Lerp(fov,targetFov,t);
        eye.transform.SetPositionAndRotation(
            Vector3.Lerp(parent.TransformPoint(home),rect.position-rect.forward*distance,t),
            Quaternion.Slerp(parent.rotation*rotation,rect.rotation,t));
    }

    public void Restore()
    {
        if (aberration) aberration.intensity.value = previousIntensity;
        aberration = null;
        if (!eye) return;
        if (handheld)
        {
            if (tabletCollider) tabletCollider.enabled = colliderEnabled;
        }
        eye.transform.SetLocalPositionAndRotation(home,rotation);
        eye.fieldOfView = fov;
        eye.nearClipPlane = near;
        if (bob) bob.enabled = bobEnabled;
        if (hud) hud.enabled = hudEnabled;
        eye = null;
    }
}

