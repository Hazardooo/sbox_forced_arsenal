// Base class for all Forced Arsenal weapons: fire modes, viewmodel locomotion, inspect, local shadows, and rig hooks.
public class ArsenalWeapon : IronSightsWeapon
{
    [Sync] public int FireMode { get; set; }
    public virtual int ModeCount => 2;
    public virtual bool ChangingModeAllowed => true;
    public virtual bool DirectInspectKey => true;
    public virtual bool ShowInspectAmmo => false;

    public virtual string FormatInspectReserve(ArsenalMount mount, int loose)
    {
        int optics = AttachmentSlot.Has(loose, AttachmentSlot.Optic) ? 1 : 0;
        int suppressors = AttachmentSlot.Has(loose, AttachmentSlot.Suppressor) ? 1 : 0;
        return "ЗАПАС     /     ПРИЦЕЛ   " + optics + " / 1       ГЛУШИТЕЛЬ   " + suppressors + " / 1";
    }

    private readonly LocalWeaponShadow shadow = new LocalWeaponShadow();
    private ArsenalMount mount;
    private GameObject cachedViewModel;
    private BaseWeaponModel weaponModel;
    private GameObject gunRoot;
    private SkinnedModelRenderer arms;
    private TimeSince drawClock, reloadClock;
    private bool emptyReload;
    private float inspection, phase, sprint, walk;
    private float sprintAnchor;

    public virtual bool InspectActive => mount.IsValid() && mount.Inspecting;
    public override bool WantsHideHud => InspectActive;

    // Viewmodel pose configuration (override per weapon or weapon family).
    public virtual Vector3 HipPosition => new Vector3(13.9f, -4.65f, -4.2f);
    public virtual float HipPitch => -5f;
    public virtual float HipYaw => 1.8f;
    public virtual float SightHeight => 2.02f;
    public virtual float KickScale => 1f;
    public virtual bool ManualRack => false;
    public virtual Vector3 SupportWrist => new Vector3(4.87f, 2.25f, -2.16f);

    public virtual Vector3 AimPosition(float height) => new Vector3(11.9f, 0f, -height * gunRoot.LocalScale.z);
    public virtual Vector3 InspectPosition() => new Vector3(14.4f, -2.5f, -2.65f);
    public virtual Rotation InspectRotation() => Turn(-14f, 49f, 6f);
    public virtual Vector3 ReloadOffset => new Vector3(3.7f, .32f, 3.1f);
    public virtual Angles ReloadAngles => new Angles(-3f, 10f, 19f);
    public virtual Vector3 SprintOffset => new Vector3(1f, 1f, -1.7f);
    public virtual Angles SprintAngles => new Angles(24f, 28f, 19f);

    // Arm IK configuration. Modern weapons use 2-bone elbow IK matching stock s&box arms.
    public virtual bool UseElbowIk => false;
    public virtual bool AnchorSprintShoulders => false;
    public virtual ArmIkConfig LeftArmIk => ArmIkConfig.StockLeft;
    public virtual ArmIkConfig RightArmIk => ArmIkConfig.StockRight;
    public virtual Vector3 LegacyLeftShoulder => new Vector3(-2f, 13f, -16f);
    public virtual Vector3 LegacyRightShoulder => new Vector3(-2f, -9f, -13f);

    public virtual Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.51f, -.71f, .72f) : i == 1 ? new Vector3(1.16f, -.36f, .68f) : new Vector3(.87f, -.13f, .46f);

    public virtual Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(1.02f, -1.52f, .99f) :
                  i == 1 ? new Vector3(.96f, -1.02f, 1.52f) :
                  i == 2 ? new Vector3(.68f, -.52f, 1.41f) : new Vector3(.55f, -.34f, 1.26f))
               : j == 1 ? new Vector3(.45f, .08f, 1f) : new Vector3(.36f, .19f, .85f);

    public virtual float RecoilPulse() => KickScale * (1f - Ease(TimeSinceShoot, .014f, .132f)) * Ease(TimeSinceShoot, 0f, .012f);

    public void ClearShadow() => shadow.Clear();

    protected override void OnControl()
    {
        if (InspectActive) { IsAiming = false; return; }
        if (ModeCount > 1 && ChangingModeAllowed && !IsReloading && !IsAiming && Input.Keyboard.Pressed("h"))
            FireMode = (FireMode + 1) % ModeCount;
        PrimaryAutomatic = ModeCount > 1 && FireMode == 0;
        AimOffset = Vector3.Zero;
        base.OnControl();
    }

    protected override void OnHolstered()
    {
        inspection = 0f;
        sprint = walk = 0f;
        shadow.Clear();
        base.OnHolstered();
    }

    protected override void OnDisabled()
    {
        shadow.Clear();
        base.OnDisabled();
    }

    protected override void OnReloadStarted()
    {
        emptyReload = ManualRack && Clip1 <= 0;
        reloadClock = 0f;
        base.OnReloadStarted();
    }

    protected override void OnPreRender()
    {
        base.OnPreRender();
        shadow.Sync(ViewModel, WorldModel, DisplayName);
        if (!ViewModel.IsValid() || !ViewModel.Active) return;

        if (cachedViewModel != ViewModel)
        {
            cachedViewModel = ViewModel;
            weaponModel = ViewModel.GetComponent<BaseWeaponModel>();
        }
        if (!weaponModel.IsValid() || !weaponModel.MuzzleGameObject.IsValid()) return;

        var gun = weaponModel.MuzzleGameObject.Parent;
        if (!gun.IsValid()) return;

        if (gun != gunRoot)
        {
            gunRoot = gun;
            mount = GetComponent<ArsenalMount>();
            inspection = 0f;
            arms = weaponModel.Renderer;
            drawClock = 0f;
            BindAction(gun);
        }

        // Skinning consumes bone overrides on the following animation tick.
        // Carry the entire skeleton with the receiver, including during recoil.
        if (arms.GameObject.Parent != gun)
        {
            arms.GameObject.Parent = gun;
            arms.GameObject.LocalPosition = Vector3.Zero;
            arms.GameObject.LocalRotation = Rotation.Identity;
            arms.GameObject.LocalScale = Vector3.One;
        }

        ArsenalRig.EnsureOverlayLayer(ViewModel, arms);
        Animate();
    }

    public virtual void BindAction(GameObject gun) { }
    public virtual void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick) { }

    public void Animate()
    {
        float dt = Time.Delta;
        float aim = AimBlend;
        float speed = Math.Clamp(Input.AnalogMove.Length, 0f, 1f);
        float run = Input.Down("Run") && !IsAiming && !IsReloading ? speed : 0f;
        sprint += (run - sprint) * (1f - MathF.Exp(-dt * 10f));
        phase += dt * (8f + 5f * sprint) * speed;
        float drop = 1f - Ease(drawClock, 0f, .37f);
        // Keep the muzzle forward through recoil and manual pump cycles.
        float down = sprint * Ease(TimeSinceShoot, .55f, .80f);

        float t = IsReloading && !IncrementalReloading ? Math.Clamp(reloadClock / ReloadTime, 0f, 1f) : 0f;
        float pose = Ease(t, 0f, .18f) * (1f - Ease(t, emptyReload ? .84f : .76f, 1f));
        float loose = Pulse(t, .181f, .29f, .53f, .655f);
        float outMag = Pulse(t, .24f, .395f, .412f, .565f);
        float hand = Pulse(t, .028f, .18f, .637f, .743f);
        float rack = emptyReload ? Pulse(t, .797f, .854f, .858f, .897f) : 0f;
        float reach = emptyReload ? Pulse(t, .72f, .794f, .875f, .973f) : 0f;
        float cant = emptyReload ? Pulse(t, .63f, .78f, .87f, .996f) : 0f;

        float kick = RecoilPulse();
        walk += (speed - walk) * (1f - MathF.Exp(-dt * 12f));
        float sway = (1f - aim) * (1f - pose) * walk;
        float snap = Pulse(t, .598f, .651f, .651f, .73f);

        // The holographic reticle sits 1.88 units above the mount rail.
        float height = mount.IsValid() && mount.HasOptic ? mount.Rail.z + 1.88f : SightHeight;
        var pos = Mix(HipPosition, AimPosition(height), aim);
        pos += new Vector3(-1.3f * kick, MathF.Sin(phase) * .31f * sway, .25f * MathF.Cos(phase * 2f) * sway + .036f * MathF.Sin(Time.Now * 2f) * (1f - aim));
        pos += ReloadOffset * pose + new Vector3(.35f, -.2f, .19f) * snap;
        pos += SprintOffset * down + new Vector3(1f, -2f, -10f) * drop;
        pos += new Vector3(-.72f, .35f, -.6f) * outMag + new Vector3(-.62f, 0f, -.12f) * rack;

        var reloadRot = ReloadAngles;
        var sprintRot = SprintAngles;
        var rot = Turn(
            HipPitch * (1f - aim) - kick * (3f - 2f * aim) + sprintRot.pitch * down + drop * 32f + reloadRot.pitch * pose + 2f * snap + 3f * outMag - 1.6f * rack,
            HipYaw * (1f - aim) + sprintRot.yaw * down + drop * 17f + reloadRot.yaw * pose - 11f * cant,
            sprintRot.roll * down + reloadRot.roll * pose + drop * 28f - 43f * cant);

        // Keep both wrists in receiver space for the whole inspection transition.
        bool inspecting = InspectActive;
        inspection = Math.Clamp(inspection + dt * (inspecting ? 4.8f : -6f), 0f, 1f);
        sprintAnchor = AnchorSprintShoulders ? down : 0f;
        if (inspection > 0f)
        {
            float blend = Ease(inspection, 0f, 1f);
            sprintAnchor *= 1f - blend;
            pos = Mix(pos, InspectPosition(), blend);
            rot = Rotation.Slerp(rot, InspectRotation(), blend);
        }

        gunRoot.LocalPosition = pos;
        gunRoot.LocalRotation = rot;
        PoseAction(gunRoot, t, loose, outMag, hand, rack, reach, kick);
    }

    // Public math & rig helpers shared across all weapon subclasses (public instance methods for reliable Breen .csx dispatch).
    public float Ease(float t, float a, float b) => ArsenalCurves.Ease(t, a, b);
    public float Pulse(float t, float riseA, float riseB, float fallA, float fallB) => ArsenalCurves.Pulse(t, riseA, riseB, fallA, fallB);
    public float Impulse(float u) => ArsenalCurves.Impulse(u);
    public float Settle(float u) => ArsenalCurves.Settle(u);
    public Vector3 Mix(Vector3 a, Vector3 b, float t) => ArsenalCurves.Mix(a, b, t);
    public Rotation Turn(float pitch, float yaw, float roll) => ArsenalCurves.Turn(pitch, yaw, roll);

    public void Bone(string name, Vector3 p, Rotation q) => ArsenalRig.Bone(arms, name, p, q);
    public Rotation Contact(Rotation free, Vector3 direction, float weight) => ArsenalRig.Contact(free, direction, weight);
    public void Finger(string root, string middle, string tip, Vector3 p, Rotation a, Rotation b, Rotation c, float first, float second) =>
        ArsenalRig.PoseFingerChain(arms, root, middle, tip, p, a, b, c, first, second);

    public void Forearm(bool left, Vector3 wrist, Rotation palm, float release)
    {
        if (UseElbowIk)
        {
            ArsenalRig.PoseForearmIk(arms, gunRoot, left, wrist, palm,
                left ? LeftArmIk : RightArmIk, HipPosition, Turn(HipPitch, HipYaw, 0f), AimBlend, sprintAnchor);
            return;
        }
        ArsenalRig.PoseForearmStraight(arms, gunRoot, left, wrist, palm, release,
            left ? LegacyLeftShoulder : LegacyRightShoulder);
    }

    public void Arm(bool left, Vector3 wrist, Rotation palm, float open, float release)
    {
        Forearm(left, wrist, palm, release);
        float contact = 1f - Ease(release, 0f, .36f);
        ArsenalRig.PoseThumb(arms, left, wrist, palm, contact, release, LeftThumbDirection);
        ArsenalRig.PoseFingers(arms, left, wrist, palm, open, release, LeftFingerDirection);
    }
}
