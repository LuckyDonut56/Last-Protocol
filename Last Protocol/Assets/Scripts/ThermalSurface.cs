using UnityEngine;

// Temperatures in °C. The optional hot zone is defined in the renderer's local metres.
public sealed class ThermalSurface : MonoBehaviour
{
    public float standby = 21f;
    public float operating = 24f;
    public float hotSpot;
    public Vector3 center;
    public Vector3 radii = Vector3.one;
}
