using UnityEngine;

public sealed class ReactorPoint : MonoBehaviour, IInteractable
{
    public enum Kind { Panel, Locker, Spare, Valve, Hatch, Lever }
    public Kind kind;
    public int circuit;
    ReactorRoom room;
    void Awake() => room = GetComponentInParent<ReactorRoom>();
    public bool Available => room && room.Available(this);
    public string ActionLabel => room.ActionLabel(this);
    public string Hint => room.Hint(this);
    public void Interact()
    {
        if (Available && Hint == null) room.Use(this);
    }
}
