[Title("M16A4")]
public sealed class ForcedM16A4 : ArsenalRifle
{
    public override float SightHeight
    {
        get
        {
            var mount=GetComponent<ArsenalMount>();
            return mount.IsValid() && (mount.Installed & 1)!=0 ? 3.45f : 3.14f;
        }
    }
    public override float KickScale => .72f;
    public override bool ManualRack => false;
    public override Vector3 SupportWrist => new Vector3(6.25f,2.31f,-2.06f);

    // Keep each round on the normal Sandbox attack path, including ammo and cooldown.
    private int remaining;
    public override int ModeCount => 3;
    public override bool ChangingModeAllowed => remaining==0;
    protected override bool WantsPrimaryAttack()
    {
        if (FireMode!=2) return base.WantsPrimaryAttack();
        return remaining>0 || Input.Pressed("attack1");
    }

    public override void PrimaryAttack()
    {
        base.PrimaryAttack();
        remaining = FireMode!=2 || Clip1<=0 ? 0 : remaining>0 ? remaining-1 : 2;
    }

    protected override void OnReloadStarted()
    {
        remaining=0;
        base.OnReloadStarted();
    }

    protected override void OnHolstered()
    {
        remaining=0;
        base.OnHolstered();
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        // Straight withdrawal. Rotate the wrist only once the magazine clears the well.
        float turn=Ease(t,.281f,.355f)*(1-Ease(t,.47f,.54f));
        var pos=new Vector3(1,0,-1-3.1f*loose)+new Vector3(-1,4,-12)*outMag;
        return new Transform(pos,Turn(8*turn,-38*turn,-11*turn));
    }
}
