// Retain the positions of parts and fasteners when the player leaves a station.
public sealed class ServerRepair
{
    public int mounts;
    public bool stopped, closed, drained, aligned;
    public int Loose { get; private set; }
    public int Tested { get; private set; }
    public bool Open { get; private set; }
    public bool Empty { get; private set; }
    public bool Replaced { get; private set; }
    public bool Assembled => Replaced && !Open && Loose==0;
    public bool CanInstall => Open && Empty && !Replaced;
    public int left=3,right=-2;
    public string feedback="";
    public bool Centered => left==0 && right==0;

    public void Turn(int index)
    {
        if(Open || index<0 || index>3) return;
        if(Replaced) Loose &= ~(1<<index);
        else Loose |= 1<<index;
    }
    public void LiftCover()
    {
        if(!Replaced && Loose==15) Open=true;
    }
    public void TestNode(int index)
    {
        if(Open && !Empty && !Replaced && index>=0 && index<3) Tested|=1<<index;
    }
    public void Extract()
    {
        if(Open && !Replaced && Tested==7) Empty=true;
    }
    public void Install()
    {
        if(!CanInstall) return;
        Empty=false;
        Replaced=true;
    }
    public void CloseCover()
    {
        if(Replaced) Open=false;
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
