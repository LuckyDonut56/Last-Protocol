using UnityEngine;

public sealed class LiftButton : MonoBehaviour, IInteractable
{
    public int direction;
    public Material lit, dim;
    public Renderer[] arrow;
    CircularElevator lift;
    void Awake() => lift = GetComponentInParent<CircularElevator>();
    public bool Available => lift.CanMove(direction);
    public string Label => direction > 0 ? "Вверх" : "Вниз";
    public string Hint => lift.OnBoard() ? null : "Встаньте в центр лифта";
    public void Interact() => lift.Travel(direction);
    public void Refresh()
    {
        foreach (var part in arrow) part.sharedMaterial = Available ? lit : dim;
    }
}
