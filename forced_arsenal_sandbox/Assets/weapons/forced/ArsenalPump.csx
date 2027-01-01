[Title("P-12")]
public sealed class ArsenalPump : ArsenalShotgun
{
    public override float SightHeight => 2.055f;
    public override float KickScale => 1.48f;
    public override bool ShowInspectAmmo => true;
    public override string FormatInspectReserve(ArsenalMount mount, int loose) => ArsenalLoc.Phrase("forced_arsenal.hud.no_attachments");
    public override Vector3 HipPosition => new Vector3(13.1f, -4.65f, -4.2f);
    public override Vector3 AimPosition(float height) => new Vector3(13.2f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -3.3f, -3.2f);
    public override Rotation InspectRotation() => Turn(-11f + .8f * MathF.Sin(Time.Now * 2f), 42f, 10f);
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 18f);
    public override Vector3 SupportWrist => new Vector3(4.86f, 2.12f, -2.52f);
    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.57f, -.76f, .52f) : i == 1 ? new Vector3(1.34f, -.45f, .38f) : new Vector3(1.08f, -.29f, .24f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.65f, -2.42f, .46f) :
                  i == 1 ? new Vector3(.75f, -1.24f, .89f) :
                  i == 2 ? new Vector3(.59f, -.68f, .98f) : new Vector3(.49f, -.38f, .94f))
               : j == 1 ? new Vector3(.21f, .01f, 1f) : new Vector3(.15f, .52f, .72f);

    private GameObject pump, slide, shell;
    private float loading, previousTravel;
    private TimeSince insertClock;
    private bool firstRound, pumpSound;
    [Property] public SoundEvent CycleSound {get;set;}

    public override bool CanReload() => TimeSinceShoot>.62f && base.CanReload();

    protected override void OnReloadStarted()
    {
        base.OnReloadStarted();
        firstRound=true;
        insertClock=0;
    }

    protected override void OnReloadInserted()
    {
        base.OnReloadInserted();
        firstRound=false;
        insertClock=0;
    }

    public override void BindAction(GameObject gun)
    {
        pump=gun.Children.First(x=>x.Name.Contains("Pump"));
        slide=gun.Children.First(x=>x.Name.Contains("Slide"));
        shell=gun.Children.First(x=>x.Name.Contains("Shell"));
        shell.Enabled=false;
        previousTravel=loading=0;
        pumpSound=false;
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float shot=TimeSinceShoot;
        float back=Pulse(shot,.162f,.32f,.361f,.55f);
        var shoulder = new Vector3(-18.5f, 0f, -1.7f);
        var pitch = Turn(kick * (3f - 2f * AimBlend), 0f, 0f);
        gun.LocalPosition += gun.LocalRotation * (pitch * shoulder - shoulder);
        if(shot<.15f) pumpSound=true;
        if(pumpSound && shot>=.18f)
        {
            if(shot<.55f && CycleSound!=null) GameObject.PlaySound(CycleSound);
            pumpSound=false;
        }
        // Render the slide on the same skinning tick as the supporting hand.
        pump.LocalPosition=new Vector3(-2.51f*previousTravel,0,0);
        slide.LocalPosition=pump.LocalPosition;
        previousTravel=back;
        loading=Math.Clamp(loading+(IsReloading?4.7f:-5.2f)*Time.Delta,0,1);
        float tilt=Ease(loading,0,1);
        float progress=IsReloading?Math.Clamp(insertClock/(firstRound?ReloadStartTime:ReloadTime),0,1):0;
        // The last quarter is the empty hand returning for the next round.
        float cycle=firstRound?Math.Clamp((progress-.231f)/.769f,0f,1f):progress;
        float seat=Ease(cycle,.446f,.744f);
        float lift=Ease(cycle,.13f,.568f);
        var reload = ReloadAngles;
        gun.LocalPosition+=new Vector3(-.69f*back,0,-.58f*back)+ReloadOffset*tilt;
        gun.LocalRotation*=Turn(3.1f*back+reload.pitch*tilt,reload.yaw*tilt,reload.roll*tilt+3*back);
        var rest=SupportWrist-new Vector3(2.51f*back,0,0);
        var feed=new Vector3(.29f+2.42f*seat,2.54f*(1-lift),-1.18f-6.695f*(1-lift)+.61f*seat);
        shell.Enabled=IsReloading && cycle>.03f && cycle<.75f;
        shell.LocalPosition=feed;
        shell.LocalRotation=Turn(-8*(1-lift),-12*(1-lift),0);
        var palmAnchor=Mix(feed,new Vector3(.29f,2.54f,-7.875f),Ease(cycle,.75f,1));
        var wrist=Mix(rest,palmAnchor+new Vector3(-3.71f,1.56f,-1.23f),tilt);
        wrist+=new Vector3(0,1.78f,-1.4f)*(4*tilt*(1-tilt));
        Arm(true,wrist,Rotation.Slerp(Turn(-4.7f,-32f,6.5f),Turn(-4,-24,8),tilt),.34f*tilt,0);
        PoseStockHand(false);
    }

    private SkinnedModelRenderer stockBody;
    private GameObject heldRoot, heldGun, upperBone, elbowBone, handBone, socketBone;
    private readonly List<GameObject> posedBones = new List<GameObject>();
    private Transform stockWrist;

    private GameObject BindBone(string name)
    {
        var bone = stockBody.GetBoneObject(name);
        if (!bone.IsValid()) return null;
        bone.Flags |= GameObjectFlags.ProceduralBone;
        posedBones.Add(bone);
        return bone;
    }

    private void PoseBone(string name, Transform local)
    {
        var bone = BindBone(name);
        if (bone.IsValid()) bone.LocalTransform = local;
    }

    protected override void UpdateBodyAnimations(SkinnedModelRenderer body)
    {
        base.UpdateBodyAnimations(body);
        if (heldRoot != WorldModel || stockBody != body)
        {
            ReleaseStockHand();
            heldRoot = WorldModel;
            var model = heldRoot.IsValid() ? heldRoot.GetComponent<BaseWeaponModel>() : null;
            heldGun = model.IsValid() && model.MuzzleGameObject.IsValid() ? model.MuzzleGameObject.Parent : null;
            if (!heldGun.IsValid()) return;
            stockBody = body;
            PoseStockHand(true);
        }
        if (!heldGun.IsValid() || !handBone.IsValid() || !socketBone.IsValid() ||
            !elbowBone.IsValid() || !upperBone.IsValid()) return;
        if (!body.TryGetBoneTransformAnimation(HoldBone, out var socket) ||
            !body.TryGetBoneTransformAnimation("arm_lower_R", out var elbow) ||
            !body.TryGetBoneTransformAnimation("arm_upper_R", out var upper) ||
            !body.TryGetBoneTransformAnimation("clavicle_R", out var shoulder)) return;

        // Follow the original animated socket without feeding the corrected wrist back into it.
        var gunFrame = socket.ToWorld(heldRoot.LocalTransform).ToWorld(heldGun.LocalTransform);
        var hand = gunFrame.ToWorld(stockWrist);
        // Swing the elbow out along the shoulder-wrist axis to ease the wrist bend.
        var swing = Rotation.FromAxis((hand.Position - upper.Position).Normal, -25f);
        var arm = new Transform(upper.Position, swing * upper.Rotation, upper.Scale);
        var joint = arm.ToWorld(upper.ToLocal(elbow));
        var bend = Rotation.FromToRotation(elbow.Rotation.Forward, (hand.Position - joint.Position).Normal);
        var forearm = new Transform(joint.Position, bend * elbow.Rotation, elbow.Scale);
        upperBone.LocalTransform = shoulder.ToLocal(arm);
        elbowBone.LocalTransform = arm.ToLocal(forearm);
        handBone.LocalTransform = forearm.ToLocal(hand);
        socketBone.LocalTransform = hand.ToLocal(socket);
    }

    private void ReleaseStockHand()
    {
        foreach (var bone in posedBones)
            if (bone.IsValid()) bone.Flags &= ~GameObjectFlags.ProceduralBone;
        posedBones.Clear();
        stockBody = null;
        heldRoot = null;
        heldGun = null;
    }

    protected override void OnHolstered()
    {
        ReleaseStockHand();
        base.OnHolstered();
    }

    protected override void OnDisabled()
    {
        ReleaseStockHand();
        base.OnDisabled();
    }

    private void StockFinger(bool world, string root, string middle, string tip,
        Vector3 start, Rotation a, Rotation b, Rotation c, float first, float second)
    {
        if (!world)
        {
            Finger(root, middle, tip, start, a, b, c, first, second);
            return;
        }
        var joint = stockBody.GetBoneObject("finger_" + root);
        if (!joint.IsValid()) return;
        var parent = stockWrist;
        if (joint.Parent != handBone) parent = parent.ToWorld(joint.Parent.LocalTransform);
        PoseBone("finger_" + root, parent.ToLocal(new Transform(start, a)));
        PoseBone("finger_" + middle, new Transform(Vector3.Forward * first, a.Inverse * b));
        PoseBone("finger_" + tip, new Transform(Vector3.Forward * second, b.Inverse * c));
    }

    public void PoseStockHand(bool world)
    {
        var wrist = new Vector3(-8.83f, -1.23f, .52f);
        var palm = Turn(41f, 0f, 90f);
        if (world)
        {
            stockWrist = new Transform(wrist, palm);
            upperBone = BindBone("arm_upper_R");
            elbowBone = BindBone("arm_lower_R");
            handBone = BindBone("hand_R");
            socketBone = BindBone(HoldBone);
        }
        else Forearm(false, wrist, palm);

        StockFinger(world, "thumb_0_R", "thumb_1_R", "thumb_2_R", wrist + palm * new Vector3(.78f, 1.04f, -.77f),
            Turn(-4f, 54f, -24f), Turn(22f, 6f, -18f), Turn(31f, -17f, -14f), 1.87f, 1.43f);
        StockFinger(world, "index_0_R", "index_1_R", "index_2_R", wrist + palm * new Vector3(3.72f, 1.13f, 0f),
            Turn(16f, 8f, 86f), Turn(5f, 39f, 88f), Turn(-2f, 100f, 92f), 1.75f, 1.18f);

        // Wrap the three lower fingers under the tapered neck of the stock.
        StockFinger(world, "middle_0_R", "middle_1_R", "middle_2_R", wrist + palm * new Vector3(3.72f, .14f, .18f),
            Turn(2f, 74f, 90f), Turn(-54f, 112f, 96f), Turn(-76f, 179f, 98f), 2.12f, 1.18f);
        StockFinger(world, "ring_0_R", "ring_1_R", "ring_2_R", wrist + palm * new Vector3(3.44f, -.84f, -.04f),
            Turn(-10f, 77f, 90f), Turn(-46f, 107f, 96f), Turn(-78f, 174f, 98f), 1.84f, 1.18f);
        StockFinger(world, "pinky_0_R", "pinky_1_R", "pinky_2_R", wrist + palm * new Vector3(2.95f, -1.6f, -.4f),
            Turn(-18f, 75f, 90f), Turn(-48f, 107f, 96f), Turn(-75f, 174f, 98f), 1.50f, .88f);
    }
}
