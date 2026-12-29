[Title("АК-47")]
public sealed class ForcedAk47 : ArsenalRifle
{
    public override float SightHeight => 2.02f;

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        // Rock around the front lip, then carry the curved magazine below frame.
        var hook=new Vector3(1.25f,0,0);
        float incoming=Ease(t,.386f,.42f)*(1-Ease(t,.47f,.6f));
        // Roll the free magazine across the palm only after it clears the well.
        float turn=Ease(t,.21f,.295f)*(1-Ease(t,.505f,.596f));
        var magRot=Turn(-23*loose+18*turn,-61*turn+9*incoming,-8*loose+13*incoming);
        var mag=new Vector3(1,0,-1)+hook-magRot*hook;
        mag+=new Vector3(.45f,1.2f,-1.66f)*loose+new Vector3(1.1f,1.1f,0)*turn+new Vector3(-2,3.8f,-13)*outMag+new Vector3(1.7f,-1.2f,0)*incoming;
        return new Transform(mag,magRot);
    }
}
