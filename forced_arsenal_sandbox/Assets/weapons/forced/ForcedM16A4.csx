[Title("M16A4")]
public sealed class ForcedM16A4 : ArsenalRifle
{
    public override float SightHeight => 3.228f;
    public override float KickScale => .72f;
    public override bool ManualRack => false;
    public override Vector3 ShoulderPivot => new Vector3(-16.22f, 0f, -1.2f);
    public override Vector3 HipPosition => new Vector3(13.1f, -4.65f, -4.2f);
    public override Vector3 SupportWrist => new Vector3(4.75f, 2.08f, -2.02f);
    public override Rotation SupportPalm => Turn(-4.7f, -47f, 6.5f);
    public override bool UseElbowIk => true;
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -0.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 14f);
    public override Vector3 AimPosition(float height) => new Vector3(13.2f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -3.3f, -3.2f);
    public override Rotation InspectRotation() => Turn(-11f + MathF.Sin(Time.Now * 2f) * .8f, 42f, 10f);

    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.55f, -.39f, .75f) : i == 1 ? new Vector3(1.30f, -.16f, .58f) : new Vector3(1.05f, -.04f, .32f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.84f, -1.67f, .55f) :
                  i == 1 ? new Vector3(.59f, -1.18f, 1.63f) :
                  i == 2 ? new Vector3(.57f, -.73f, 1.45f) : new Vector3(.45f, -.59f, 1.33f))
               : j == 1 ? new Vector3(.23f, i == 0 ? -.38f : -.02f, 1.02f) : new Vector3(.23f, i == 0 ? .14f : .56f, .81f);

    // The firing hand stays on the A2 grip throughout the magazine change.
    public override void PoseFiringHand(float rack, float reach)
    {
        var wrist = new Vector3(-7.65f, -1.32f, -3.18f);
        Forearm(false, wrist, Turn(-10f, -2f, 81f), 0f);
        Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", wrist + new Vector3(.64f, .96f, .99f),
            Turn(-24f, 39f, -31f), Turn(-8f, 13f, -28f), Turn(13f, -2f, -32f), 1.87f, 1.43f);
        Finger("index_0_R", "index_1_R", "index_2_R", wrist + new Vector3(3.49f, -.05f, 1.82f),
            Turn(-6f, 9f, 74f), Turn(0f, 29f, 73f), Turn(8f, 74f, 79f), 1.71f, 1.15f);

        // Follow the sloping front strap below the trigger guard and finger shelf.
        GripContact("middle", -2.04f, -2.32f, 2.12f, 1.18f);
        GripContact("ring", -2.38f, -3.12f, 1.84f, 1.18f);
        GripContact("pinky", -2.69f, -3.92f, 1.5f, .88f);
    }

    public void GripContact(string finger, float x, float z, float first, float second)
    {
        var bend = new Vector3(x, -.55f, z);
        var proximal = Turn(-8f, 29f, 86f);
        Finger(finger + "_0_R", finger + "_1_R", finger + "_2_R", bend - proximal.Forward * first,
            proximal, Turn(3f, 102f, 93f), Turn(-4f, 158f, 98f), first, second);
    }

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
        float seat = Pulse(t, .57f, .62f, .634f, .655f);
        var pos = new Vector3(1f, 0f, -1f - 3.1f * loose - .13f * seat) + new Vector3(-1f, 4f, -12f) * outMag;
        return new Transform(pos,Turn(8*turn,-38*turn,-11*turn));
    }
}
