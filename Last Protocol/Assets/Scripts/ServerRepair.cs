// Retain the positions of parts and fasteners when the player leaves a station.
public sealed class ServerRepair
{
    public int screws, tested, mounts;
    public bool open, replaced, stopped, closed, drained, aligned;
    public int left=3,right=-2;
    public string feedback="";
    public bool Centered => left==0 && right==0;

    public void Screw(int index)
    {
        int bit=1<<index;
        if(!open)
        {
            screws|=bit;
            if(screws==15) {open=true;screws=0;}
        }
        else if(replaced) screws|=bit;
    }

    public void Adjust(int side,int delta)
    {
        if(mounts!=3 || aligned || !drained)return;
        // The two supports set the height at each end of the shaft.
        if(side==0) left=UnityEngine.Mathf.Clamp(left+delta,-4,4);
        else right=UnityEngine.Mathf.Clamp(right+delta,-4,4);
        feedback="";
    }
}
