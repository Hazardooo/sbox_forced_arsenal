[Title("AWP")]
public sealed class ForcedAwp : ArsenalRifle
{
    [Property] public SoundEvent CycleSound { get; set; }
    public override int ModeCount => 1;
    public override bool ManualRack => false;
    public override float SightHeight => 3.55f;
    public override float KickScale => 1.65f;
    public override Vector3 HipPosition => new Vector3(13.1f, -4.65f, -4.2f);
    public override Vector3 SupportWrist => new Vector3(4.65f, 2.38f, -2.47f);
    public override Rotation SupportPalm => Turn(-4.7f, -44f, 6.5f);
    public override bool UseElbowIk => true;
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -0.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 14f);
    public override Vector3 AimPosition(float height) => new Vector3(13.2f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -3.3f, -3.2f);
    public override Rotation InspectRotation() => Turn(-11f + MathF.Sin(Time.Now * 2f) * .8f, 42f, 10f);

    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.55f, -.65f, .65f) : i == 1 ? new Vector3(1.30f, -.19f, .52f) : new Vector3(1.05f, -.04f, .29f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.64f, -2.35f, .28f) :
                  i == 1 ? new Vector3(.78f, -1.18f, 1.52f) :
                  i == 2 ? new Vector3(.54f, -.55f, 1.32f) : new Vector3(.41f, -.24f, 1.24f))
               : j == 1 ? new Vector3(.24f, i == 0 ? -.24f : .03f, 1.02f) : new Vector3(.32f, .55f, .62f);

    public override Vector3 ShoulderPivot => new Vector3(-17.13f, 0f, -1.6f);

    public override Vector3 MagazineWrist => new Vector3(-1.85f, 1.68f, -3.25f);

    private GameObject scopedModel;
    private Vector3 knob;
    private float grip, lift;
    private Transform pendingBolt;
    private bool boltQueued;
    private CameraComponent scopedCamera;
    private SniperScopeEffect scope;
    private bool cycling, playBolt;
    private const float CycleTime = 1.04f;

    protected override bool WantsPrimaryAttack() => Input.Pressed("attack1");
    public override bool CanReload() => (!cycling || TimeSinceShoot>=CycleTime) && base.CanReload();

    public override void PrimaryAttack()
    {
        base.PrimaryAttack();
        cycling=playBolt=true;
    }

    protected override void OnControl()
    {
        base.OnControl();
        if(cycling && TimeSinceShoot>=CycleTime) cycling=false;
        if(cycling) IsAiming=false;
        bool through=IsAiming && AimBlend>.88f && HasOwner && Owner.Controller.IsValid()
            && !Owner.Controller.ThirdPerson && CameraViewSystem.Get(Scene)?.ActiveCamera.IsValid()!=true
            && Scene.Camera.IsValid() && ViewModel.IsValid();
        if(!through || scopedModel!=ViewModel || scopedCamera!=Scene.Camera)
            ClearScope();
        if(through && !scope.IsValid())
        {
            scopedCamera=Scene.Camera;
            scopedModel=ViewModel;
            scopedModel.Tags.Add("awp_scoped");
            scopedCamera.RenderExcludeTags.Add("awp_scoped");
            scope=scopedCamera.Components.Create<SniperScopeEffect>();
            scope.Flags|=ComponentFlags.NotNetworked;
        }
    }

    private void ClearScope()
    {
        if(scope.IsValid()) scope.Destroy();
        if(scopedCamera.IsValid()) scopedCamera.RenderExcludeTags.Remove("awp_scoped");
        if(scopedModel.IsValid()) scopedModel.Tags.Remove("awp_scoped");
        scopedCamera=null;
        scopedModel=null;
        scope=null;
    }

    protected override void OnHolstered()
    {
        cycling = playBolt = false;
        ClearScope();
        base.OnHolstered();
    }

    protected override void OnDisabled()
    {
        ClearScope();
        base.OnDisabled();
    }

    public override void BindAction(GameObject gun)
    {
        base.BindAction(gun);
        boltQueued = false;
    }

    public override Transform MagazinePose(float t, float loose, float outMag)
    {
        float turn = Pulse(t, .29f, .37f, .46f, .53f);
        float seat = Pulse(t, .57f, .62f, .634f, .655f);
        var pos = new Vector3(1f, 0f, -1f - 3.45f * loose - .13f * seat);
        return new Transform(pos + new Vector3(-2f, 4f, -11f) * outMag, Turn(7f * turn, -32f * turn, -12f * turn));
    }

    public override void PoseBolt(GameObject carrier, float cycle, float rack)
    {
        float shot = cycling ? (float)TimeSinceShoot : CycleTime;
        if (playBolt && shot >= .24f)
        {
            if (shot < .65f && CycleSound != null) GameObject.PlaySound(CycleSound);
            playBolt = false;
        }

        // Close on the knob before unlocking. Finish the forward stroke before rotating down.
        grip = Pulse(shot, .09f, .265f, .88f, CycleTime);
        lift = Pulse(shot, .27f, .40f, .745f, .87f);
        float pull = Pulse(shot, .40f, .55f, .61f, .74f);
        var pose = new Transform(new Vector3(-3f - 3.15f * pull, 0f, .66f), Turn(0f, 0f, -48f * lift));
        knob = pose.Position + pose.Rotation * new Vector3(-1.173f, -1.575f, -1.75f);
        // Match the one-tick delay of the skinned hand, as for the magazine.
        var shown = cycling && boltQueued ? pendingBolt : pose;
        carrier.LocalPosition = shown.Position;
        carrier.LocalRotation = shown.Rotation;
        pendingBolt = pose;
        boltQueued = cycling;
    }

    public override void PoseFiringHand(float rack, float reach)
    {
        float open = 4f * grip * (1f - grip);
        var wrist = Mix(new Vector3(-8.55f, -1.44f, -3.03f), knob + new Vector3(-3.42f, -1.18f, -.44f), grip);
        wrist += new Vector3(0f, -1.85f, .22f) * open;
        var palm = Rotation.Slerp(Turn(-5f, -2f, 87f), Turn(-6f, 8f, 78f - 17f * lift), grip);
        Arm(false, wrist, palm, open, grip);

        // Bring the thumb through the stock cutout, then uncurl before lifting the hand.
        float free = Ease(grip, 0f, .36f);
        if (free >= 1f) return;
        var start = wrist + palm * new Vector3(.78f, 1.04f, -.77f);
        var joint = palm * Turn(20f, 3f, -70f);
        Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", start,
            Rotation.Slerp(Turn(-9f, 49f, -27f), palm * Turn(20f, 28f, -70f), free),
            Rotation.Slerp(Turn(-3f, 12f, -26f), joint, free),
            Rotation.Slerp(Turn(12f, -4f, -31f), joint, free), 1.87f, 1.43f);
    }
}
