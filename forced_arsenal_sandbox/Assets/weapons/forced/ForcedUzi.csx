[Title("UZI")]
public sealed class ForcedUzi : ArsenalRifle
{
    public override float SightHeight => 2.69f;
    public override float KickScale => .52f;
    public override bool ManualRack => false;
    public override Vector3 SupportWrist => new Vector3(.21f,2.4f,-2.53f);

    private SkinnedModelRenderer gripBody;

    protected override void UpdateBodyAnimations(SkinnedModelRenderer body)
    {
        base.UpdateBodyAnimations(body);
        var model=WorldModel.IsValid()?WorldModel.GetComponent<BaseWeaponModel>():null;
        var gun=model.IsValid() && model.MuzzleGameObject.IsValid()?model.MuzzleGameObject.Parent:null;
        if(gripBody!=body || !gun.IsValid() || IsReloading)
            ReleaseGrip();
        if(!gun.IsValid() || IsReloading) return;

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

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        base.PoseAction(gun,t,loose,outMag,hand,rack,reach,kick);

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
        var bend=new Vector3(-2.78f,-.79f,height);
        var across=new Vector3(-2.78f,.51f,height);
        var start=bend-new Vector3(MathF.Sqrt(length*length-1),1,0);
        Bone("finger_"+finger+"_0_R",start,Contact(palm*Turn(45,0,0),bend-start,1));
        Bone("finger_"+finger+"_1_R",bend,Contact(palm*Turn(105,0,0),across-bend,1));
        Bone("finger_"+finger+"_2_R",across,Contact(palm*Turn(161,0,0),new Vector3(-.69f,.78f,-.06f),1));
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        // Keep the magazine vertical until the feed lips clear the pistol grip.
        float free=Ease(t,.29f,.39f)*(1-Ease(t,.425f,.53f));
        var pos=new Vector3(-4.44f,0,-2.99f-5.22f*loose)
            +new Vector3(1.7f,3.8f,-8.6f)*free;
        return new Transform(pos,Turn(14*free,-25*free,-12*free));
    }
}
