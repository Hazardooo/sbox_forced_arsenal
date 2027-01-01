[Title("UZI")]
public sealed class ForcedUzi : ArsenalRifle
{
    public override float SightHeight => 2.501f;
    public override float KickScale => .52f;
    public override bool ManualRack => false;
    public override bool UseElbowIk => true;
    public override bool AnchorSprintShoulders => true;
    public override Vector3 ShoulderPivot => new Vector3(-17.75f, 0f, -1.6f);
    // The short forearm sits directly above the trigger guard.
    public override Vector3 HipPosition => new Vector3(17.96f, -4.65f, -4.2f);
    public override Vector3 AimPosition(float height) => new Vector3(16.8f, 0f, -height);
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 14f);
    public override Vector3 InspectPosition() => new Vector3(17f, -2.1f, -2.7f);
    public override Rotation InspectRotation() => Turn(-11f + .8f * MathF.Sin(Time.Now * 2f), 42f, 10f);
    public override Vector3 SupportWrist => new Vector3(-.48f, 2.39f, -2.62f);
    public override Rotation SupportPalm => Turn(-4.7f, -54f, 6.5f);
    public override Vector3 MagazineWrist => new Vector3(-1.63f, 1.75f, -5.42f);
    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.54f, -.72f, .67f) : i == 1 ? new Vector3(1.26f, -.29f, .46f) : new Vector3(1f, -.15f, .28f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.49f, -1.82f, .52f) :
                  i == 1 ? new Vector3(.59f, -.61f, 1.32f) :
                  i == 2 ? new Vector3(.55f, -.17f, 1.31f) : new Vector3(.41f, -.11f, 1.32f))
               : j == 1 ? new Vector3(.21f, .12f, 1f) : new Vector3(.08f, .57f, .77f);

    private SkinnedModelRenderer gripBody;
    private GameObject cachedWorld;
    private BaseWeaponModel heldModel;

    protected override void UpdateBodyAnimations(SkinnedModelRenderer body)
    {
        base.UpdateBodyAnimations(body);
        if (cachedWorld != WorldModel)
        {
            cachedWorld = WorldModel;
            heldModel = cachedWorld.IsValid() ? cachedWorld.GetComponent<BaseWeaponModel>() : null;
        }
        var gun = heldModel.IsValid() && heldModel.MuzzleGameObject.IsValid() ? heldModel.MuzzleGameObject.Parent : null;
        if (gripBody != body || !gun.IsValid() || IsReloading)
            ReleaseGrip();
        if (!gun.IsValid() || IsReloading) return;

        // The rifle pose reaches beyond the short forearm. Keep the firing hand animated.
        var wrist=new Transform(new Vector3(1.16f,3.09f,-2.62f),Turn(-5.77f,-70.69f,12.15f));
        var target=body.WorldTransform.ToLocal(gun.WorldTransform.ToWorld(wrist));
        body.Animation.Parameters.TrySet("ik.hand_left",target);
        body.Animation.Parameters.TrySet("ik.hand_left.enabled",true);
        gripBody=body;
    }

    private void ReleaseGrip()
    {
        if(gripBody.IsValid())
            gripBody.Animation.Parameters.TrySet("ik.hand_left.enabled",false);
        gripBody=null;
    }

    protected override void OnHolstered()
    {
        ReleaseGrip();
        base.OnHolstered();
    }

    protected override void OnDisabled()
    {
        ReleaseGrip();
        base.OnDisabled();
    }

    public override void PoseFiringHand(float rack, float reach)
    {
        Arm(false, new Vector3(-8.14f, -1.59f, -3.32f), Turn(-3f, -3f, 92f), 0f, 0f);

        // The magazine well makes this grip straight and wide down to the heel.
        GripFinger("middle",-3.25f,2.12f);
        GripFinger("ring",-4.1f,1.75f);
        GripFinger("pinky",-4.91f,1.5f);

        var thumb=new Vector3(-6.48f,.78f,-2.27f);
        var pad=new Vector3(-5.18f,1.36f,-2.43f);
        var palm=Turn(-3,-3,92);
        Bone("finger_thumb_1_R",thumb,Contact(palm*Turn(20,3,-70),pad-thumb,1));
        Bone("finger_thumb_2_R",pad,Contact(palm*Turn(20,3,-70),new Vector3(1,-.025f,-.09f),1));
    }

    private void GripFinger(string finger,float height,float length)
    {
        var palm=Turn(-3,-3,92);
        var bend=new Vector3(-3.04f,-.84f,height);
        var across=new Vector3(-3.04f,.46f,height);
        var start=bend-new Vector3(MathF.Sqrt(length*length-1),1,0);
        Bone("finger_"+finger+"_0_R",start,Contact(palm*Turn(45,0,0),bend-start,1));
        Bone("finger_"+finger+"_1_R",bend,Contact(palm*Turn(105,0,0),across-bend,1));
        Bone("finger_"+finger+"_2_R",across,Contact(palm*Turn(161,0,0),new Vector3(-.69f,.78f,-.06f),1));
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        // Keep the magazine vertical until the feed lips clear the pistol grip.
        float free = Pulse(t, .29f, .39f, .425f, .53f);
        var pos=new Vector3(-4.44f,0,-2.99f-5.53f*loose)
            +new Vector3(1.7f,3.8f,-8.6f)*free;
        return new Transform(pos,Turn(14*free,-25*free,-12*free));
    }
}
