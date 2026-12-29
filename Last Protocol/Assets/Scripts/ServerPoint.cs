using UnityEngine;

public sealed class ServerPoint : MonoBehaviour,IInteractable
{
    public enum Kind { Terminal, Breaker, Module, Bench, Wrench, Spare, Pump, Core }
    public ServerRoom room;
    public Kind kind;
    public int index;
    public bool Available => room && room.Available(this);
    public string Label => room.Label(this);
    public string Hint => room.Hint(this);
    public void Interact()
    {
        if(Available && Hint==null) room.Use(this);
    }
}
