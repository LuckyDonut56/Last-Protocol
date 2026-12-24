using UnityEngine;
using UnityEngine.InputSystem;

// Only installed on the player in the ventilation prototype.
[DefaultExecutionOrder(-10)]
public sealed class VentCrawl : MonoBehaviour
{
    CharacterController body;
    PlayerController player;
    PlayerCameraBobbing bob;
    Transform eye;
    Vector3 normalEye;
    float height, radius, step,skin;
    public bool Low { get; private set; }

    void Start()
    {
        body=GetComponent<CharacterController>();
        player=GetComponent<PlayerController>();
        bob=GetComponent<PlayerCameraBobbing>();
        eye=GetComponentInChildren<Camera>().transform;
        normalEye=eye.localPosition;
        height=body.height;
        radius=body.radius;
        step=body.stepOffset;
        skin=body.skinWidth;
    }

    void Update()
    {
        if (!player.enabled || SceneFade.Waking || Time.timeScale==0 || Keyboard.current==null) return;
        SetLow(Keyboard.current.ctrlKey.isPressed);
    }

    public void SetLow(bool request)
    {
        if (Low==request) return;
        Vector3 feet=transform.position-Vector3.up*(body.height/2);
        if (!request)
        {
            var floor=feet+Vector3.up*(radius+.10f);
            var top=feet+Vector3.up*(height-radius);
            foreach(var c in Physics.OverlapCapsule(floor,top,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(transform)) return;
        }
        body.enabled=false;
        body.stepOffset=.18f;
        body.skinWidth=request ? .023f : skin;
        body.radius=request ? .245f : radius;
        body.height=request ? .63f : height;
        if(!request) body.stepOffset=step;
        transform.position=feet+Vector3.up*(body.height/2);
        body.enabled=true;
        bob.enabled=!request;
        eye.localPosition=request ? new Vector3(0,.095f,0) : normalEye;
        Low=request;
    }
}
