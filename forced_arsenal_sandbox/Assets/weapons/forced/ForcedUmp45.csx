[Title("UMP-45")]
public sealed class ForcedUmp45 : ArsenalRifle
{
    public override float SightHeight => 2.68f;
    public override float KickScale => .61f;
    public override bool ManualRack => false;
    public override Vector3 SupportWrist => new Vector3(4.65f,2.42f,-2.61f);

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        // Keep the straight magazine aligned until it clears the well.
        float turn=Ease(t,.29f,.38f)*(1-Ease(t,.435f,.53f));
        var pos=new Vector3(1,0,-1-3.45f*loose)+new Vector3(-1.6f,4.2f,-11)*outMag;
        return new Transform(pos,Turn(13*turn,-32*turn,-9*turn));
    }
}
