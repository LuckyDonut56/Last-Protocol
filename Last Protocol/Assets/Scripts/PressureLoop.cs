using UnityEngine;

public sealed class PressureLoop
{
    readonly float[] readings = {80,30,65,45};
    public float this[int i] => readings[i];
    public bool Normal(int i) => readings[i] >= 50 && readings[i] <= 60;
    public bool Balanced => Normal(0) && Normal(1) && Normal(2) && Normal(3);

    // Limit the shared flow before applying it so reversing the wheel undoes the move.
    public float Turn(int i,float delta)
    {
        int next=(i+1)%4;
        delta=Mathf.Clamp(delta,Mathf.Max(-readings[i],2*(readings[next]-110)),
            Mathf.Min(110-readings[i],2*readings[next]));
        readings[i]+=delta;
        readings[next]-=delta*.5f;
        return delta;
    }
}
