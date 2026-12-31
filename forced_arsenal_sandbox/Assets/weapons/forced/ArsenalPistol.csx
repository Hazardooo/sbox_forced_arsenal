// Base class for semi-automatic pistols and revolvers.
public class ArsenalPistol : ArsenalWeapon
{
    public override int ModeCount => 1;
    public override bool ShowInspectAmmo => true;
    public override Vector3 HipPosition => new Vector3(14.55f, -4.06f, -2.94f);
    public override float HipPitch => -1.65f;
    public override float HipYaw => 1.4f;
    public override float SightHeight => 1.683f;
    public override float KickScale => UseWristRecoil ? 0f : .91f;
    public override Vector3 SupportWrist => new Vector3(-8.57f, -.21f, -5.52f);
    // Low-ready sprint dip: keeps the slide readable at bottom-right while tucking wrists below the screen edge.
    public override Vector3 SprintOffset => new Vector3(.2f, -.25f, -2.65f);
    public override Angles SprintAngles => new Angles(18f, 12f, 8f);

    public override string FormatInspectReserve(ArsenalMount mount, int loose)
    {
        if (!mount.Supports(AttachmentSlot.Suppressor)) return "УСТАНОВКА МОДУЛЕЙ НЕДОСТУПНА";
        return "ГЛУШИТЕЛЬ В ЗАПАСЕ   " + (AttachmentSlot.Has(loose, AttachmentSlot.Suppressor) ? 1 : 0) + " / 1";
    }

    // Semi-auto visual recoil, slide timing, and magazine trajectory configuration.
    public virtual bool UseWristRecoil => false;
    public virtual float SlideBackTime => .026f;
    public virtual float SlideCloseStart => .038f;
    public virtual float SlideCloseDuration => .077f;
    public virtual float SlideImpactStart => .061f;
    public virtual float SlideImpactPeak => .081f;
    public virtual float SlideImpactEnd => .115f;
    public virtual float RecoilPitchHip => 3.35f;
    public virtual float RecoilPitchAim => 1.35f;
    public virtual float RecoilKickback => .72f;
    public virtual Vector3 MagPullShift => new Vector3(-1.43f, 0f, -5.15f);
    public virtual Vector3 MagPivot => new Vector3(-5.16f, 0f, -5.4f);
    public virtual Vector3 MagazineWrist => new Vector3(-6.77f, 1.94f, -6.52f);
    public virtual Vector3 PistolWrist => new Vector3(-8.58f, -1.39f, -3.37f);
    public virtual Rotation SupportPalm => Turn(-7f, 18f, 40f);
    public virtual bool LowerBelowFrame => true;
    public virtual float TriggerRelease => 0f;

    // Shared 2-bone IK defaults calibrated for compact 0.75-0.77 viewmodel-scale pistols.
    public static readonly ArmIkConfig PistolSupportArm = new ArmIkConfig(
        new Vector3(-2f, 4.5f, -8.6f), new Vector3(.05f, .46f, -.91f));
    public static readonly ArmIkConfig PistolTriggerArm = new ArmIkConfig(
        new Vector3(-3.7f, -6f, -8f), new Vector3(0f, -.55f, -1f));

    private GameObject slide, sights, magazine;
    private Transform previous;
    private bool pending;
    private bool locked;

    public override void BindAction(GameObject gun)
    {
        slide = gun.Children.First(c => c.Name == "Slide");
        sights = gun.Children.First(c => c.Name == "Sights");
        magazine = gun.Children.First(c => c.Name == "Magazine");
        pending = false;
    }

    protected override void OnReloadStarted()
    {
        locked = Clip1 <= 0;
        pending = false;
        base.OnReloadStarted();
    }

    public virtual Transform MagazinePose(float t, float loose, float outMag)
    {
        if (UseWristRecoil)
        {
            float pull = Impulse((t - .184f) / .115f);
            float feed = .94f * Ease(t, .521f, .623f) + .06f * Settle((t - .64f) / .038f);
            float freeSpring = Pulse(t, .297f, .385f, .435f, .518f);
            var springShift = MagPullShift * (pull - feed) + new Vector3(1.7f, 3.8f, -8f) * freeSpring;
            var springRot = Turn(14f * freeSpring, -25f * freeSpring, -12f * freeSpring);
            return new Transform(springShift + MagPivot - springRot * MagPivot, springRot);
        }

        float free = Pulse(t, .29f, .39f, .42f, .53f);
        var shift = MagPullShift * loose + new Vector3(1.7f, 3.8f, -8f) * free;
        var rotation = Turn(14f * free, -25f * free, -12f * free);
        return new Transform(shift + MagPivot - rotation * MagPivot, rotation);
    }

    public virtual float SlideTravel(float t, bool empty)
    {
        if (UseWristRecoil)
        {
            if (empty && IsReloading) return 1f - Settle((t - .725f) / .085f);
            float back = Impulse(TimeSinceShoot / SlideBackTime);
            return Clip1 <= 0 ? back : back * (1f - Settle((TimeSinceShoot - SlideCloseStart) / SlideCloseDuration));
        }

        float travel = Ease(TimeSinceShoot, 0f, .033f);
        if (empty && t > 0f) travel = 1f - Ease(t, .71f, .79f);
        else if (Clip1 > 0) travel *= 1f - Ease(TimeSinceShoot, .037f, .107f);
        return travel;
    }

    public void LowerForReload(GameObject gun, float t)
    {
        if (t <= 0f || t >= 1f) return;

        // Hide the exchange below the frame, overriding the shared rifle reload pose.
        float lower = Pulse(t, 0f, .165f, .765f, .966f);
        float settle = Pulse(t, .92f, .965f, .965f, 1f);
        gun.LocalPosition = Mix(gun.LocalPosition, new Vector3(11f, -5f, -12f), lower)
            + new Vector3(0f, 0f, .17f * settle);
        gun.LocalRotation = Rotation.Slerp(gun.LocalRotation, Turn(24f, 7f, 18f), lower) * Turn(-.8f * settle, 0f, 0f);
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        if (UseWristRecoil)
        {
            float shot = Impulse((TimeSinceShoot - .018f) / .023f) * (1f - Settle((TimeSinceShoot - .041f) / .116f));
            float close = Clip1 > 0 ? Pulse(TimeSinceShoot, SlideImpactStart, SlideImpactPeak, SlideImpactPeak, SlideImpactEnd) : 0f;
            float tap = Pulse(t, .638f, .652f, .652f, .695f);
            float release = Pulse(t, .18f, .19f, .19f, .235f);
            var pivot = PistolWrist * gun.LocalScale.x;
            var before = gun.LocalRotation;
            float pitchKick = RecoilPitchHip + (RecoilPitchAim - RecoilPitchHip) * AimBlend;
            var after = before * Turn(-pitchKick * shot + .47f * close - .7f * tap + .32f * release, 0f, .32f * shot);
            gun.LocalPosition += before * pivot - after * pivot + before * new Vector3(-RecoilKickback * shot + .06f * close, 0f, .1f * tap - .045f * release);
            gun.LocalRotation = after;
            if (LowerBelowFrame)
                hand = Math.Clamp(Settle((t - .025f) / .154f) - Settle((t - .665f) / .145f), 0f, 1f);
        }

        if (LowerBelowFrame)
        {
            LowerForReload(gun, t);
            hand *= Pulse(t, .115f, .18f, .70f, .77f);
        }
        else
        {
            // Hold the floorplate until the final spring-assisted seating motion finishes.
            hand = Pulse(t, .035f, .177f, .68f, .83f);
        }

        float travel = SlideTravel(t, locked);
        slide.LocalPosition = new Vector3(-1.52f * travel, 0f, 0f);
        sights.LocalPosition = slide.LocalPosition;

        var pose = MagazinePose(t, loose, outMag);
        var shown = IsReloading && pending ? previous : pose;
        magazine.LocalPosition = shown.Position;
        magazine.LocalRotation = shown.Rotation;
        previous = pose;
        pending = IsReloading;

        var grasp = pose.Position + pose.Rotation * MagazineWrist;
        var wrist = Mix(SupportWrist, grasp, hand) + new Vector3(.7f, 1.45f, -.5f) * (4f * hand * (1f - hand));
        var palm = Rotation.Slerp(SupportPalm, pose.Rotation * Turn(-21f, -6f, 91f), hand);
        PoseGrip(wrist, palm, hand);
    }

    public void PoseGrip(Vector3 wrist, Rotation palm, float hand)
    {
        Forearm(true, wrist, palm, hand);
        PoseSupportFingers(wrist, palm, hand);
        FiringHand(false);
    }

    public virtual void PoseSupportFingers(Vector3 wrist, Rotation palm, float hand)
    {
        float release = Ease(hand, 0f, .68f);
        float spread = 4f * hand * (1f - hand);
        var delta = palm * SupportPalm.Inverse;
        SupportFinger("thumb", wrist, delta, release, spread, new Vector3(.49f, .59f, 1.31f),
            Turn(-38f, 30f, 102f), Turn(-23f, 10f, 112f), Turn(-7f, -17f, 120f), 1.87f, 1.43f);
        SupportFinger("index", wrist, delta, release, spread, new Vector3(3.21f, 1.83f, 1.29f),
            Turn(-25f, -20f, 69f), Turn(-33f, -68f, 94f), Turn(-29f, -95f, 108f), 1.71f, 1.15f);
        SupportFinger("middle", wrist, delta, release, spread, new Vector3(3.51f, 1.34f, .43f),
            Turn(-34f, -30f, 61f), Turn(-42f, -93f, 102f), Turn(-24f, -138f, 128f), 2.13f, 1.3f);
        SupportFinger("ring", wrist, delta, release, spread, new Vector3(3.56f, .39f, .03f),
            Turn(-35f, -32f, 48f), Turn(-48f, -118f, 112f), Turn(-23f, -160f, 138f), 1.85f, 1.19f);
        SupportFinger("pinky", wrist, delta, release, spread, new Vector3(3.34f, -.68f, -.07f),
            Turn(-53f, -53f, 58f), Turn(-53f, -130f, 122f), Turn(-22f, -168f, 147f), 1.49f, .88f);
    }

    public void SupportFinger(string finger, Vector3 wrist, Rotation delta, float release, float spread,
        Vector3 offset, Rotation a, Rotation b, Rotation c, float first, float second)
    {
        if (finger == "thumb")
        {
            a = Rotation.Slerp(a, Turn(-28f, -26f, 107f), release);
            b = Rotation.Slerp(b, Turn(-13f, -49f, 112f), release);
            c = Rotation.Slerp(c, Turn(0f, -67f, 116f), release);
        }
        else
        {
            a = Rotation.Slerp(a, Turn(-9f, -12f + 20f * spread, 60f), release);
            b = Rotation.Slerp(b, Turn(-4f, -76f + 53f * spread, 83f), release);
            c = Rotation.Slerp(c, Turn(3f, -135f + 87f * spread, 100f), release);
        }
        Finger(finger + "_0_L", finger + "_1_L", finger + "_2_L", wrist + delta * offset,
            delta * a, delta * b, delta * c, first, second);
    }

    public virtual void PoseSupportThumb(Vector3 wrist, Rotation delta, float hand, float spread)
    {
        // Support thumb sits snugly tucked underneath the firing thumb along the left frame.
        WrapSupportFinger("thumb", wrist, delta, hand, spread, new Vector3(.62f, .38f, 1.32f),
            Turn(-46f, -4f, 102f), Turn(-34f, -6f, 108f), Turn(-18f, -4f, 114f), 1.87f, 1.43f);
    }

    // Compact overlapping-thumb two-hand support grip ("пальчик на пальчик") matching stock s&box 1911 framing.
    public void PoseThumbsForwardSupport(Vector3 wrist, Rotation palm, float hand)
    {
        var basis = Rotation.Slerp(SupportPalm, Turn(-21f, -6f, 91f), hand);
        var delta = palm * basis.Inverse;
        float spread = 4f * hand * (1f - hand);
        PoseSupportThumb(wrist, delta, hand, spread);
        WrapSupportFinger("index", wrist, delta, hand, spread, new Vector3(3.38f, .42f, 1.86f),
            Turn(-10f, -26f, 68f), Turn(-8f, -86f, 84f), Turn(-4f, -142f, 96f), 1.71f, 1.15f);
        WrapSupportFinger("middle", wrist, delta, hand, spread, new Vector3(3.52f, -.05f, 1.02f),
            Turn(-12f, -33f, 64f), Turn(-12f, -98f, 88f), Turn(-6f, -154f, 102f), 2.13f, 1.3f);
        WrapSupportFinger("ring", wrist, delta, hand, spread, new Vector3(3.36f, -.52f, .24f),
            Turn(-13f, -36f, 60f), Turn(-16f, -104f, 90f), Turn(-10f, -156f, 108f), 1.85f, 1.19f);
        WrapSupportFinger("pinky", wrist, delta, hand, spread, new Vector3(3.00f, -.92f, -.48f),
            Turn(-16f, -40f, 58f), Turn(-20f, -106f, 92f), Turn(-12f, -158f, 112f), 1.49f, .88f);
    }

    // Rotate the thumb along the flat of the magazine and curl the fingers around its front edge.
    public void WrapSupportFinger(string finger, Vector3 wrist, Rotation delta, float hand, float spread,
        Vector3 offset, Rotation a, Rotation b, Rotation c, float first, float second)
    {
        bool thumb = finger == "thumb";
        float wrap = Ease(hand, .04f, .94f);
        var root = thumb ? Turn(-19f, -19f, 100f) : Turn(-9f, -62f, 78f);
        var middle = thumb ? Turn(-7f, -5f, 108f) : Turn(-4f, -144f, 96f);
        var tip = thumb ? Turn(5f, 1f, 114f) : Turn(5f, -178f, 106f);
        var open = Turn(0f, thumb ? 15f : 47f, 0f);
        var fan = Rotation.Slerp(Rotation.Identity, open, spread);
        Finger(finger + "_0_L", finger + "_1_L", finger + "_2_L", wrist + delta * offset,
            delta * Rotation.Slerp(a, root, wrap),
            delta * fan * Rotation.Slerp(b, middle, wrap),
            delta * fan * fan * Rotation.Slerp(c, tip, wrap), first, second);
    }

    public virtual void PoseFiringThumb(Vector3 wrist, bool revolver)
    {
        if (revolver)
        {
            // Arch the firing thumb cleanly over the support thumb behind the cylinder latch.
            Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", wrist + new Vector3(.62f, .96f, 1.24f),
                Turn(-26f, 34f, -26f), Turn(-8f, 22f, -20f), Turn(8f, 10f, -18f), 1.87f, 1.43f);
            return;
        }
        // Arch the firing thumb cleanly over and onto the support thumb ("thumb-over-thumb").
        Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", wrist + new Vector3(.58f, .92f, 1.16f),
            Turn(-26f, 34f, -28f), Turn(-8f, 22f, -22f), Turn(10f, 12f, -20f), 1.87f, 1.43f);
    }

    public void FiringHand(bool revolver)
    {
        var wrist = PistolWrist;
        Forearm(false, wrist, revolver ? Turn(-15f, -5f, 81f) : Turn(-14f, -4f, 84f), 0f);
        PoseFiringThumb(wrist, revolver);
        float straight = TriggerRelease;
        // Clear the guard laterally before the index finger rises along the frame.
        float lift = Ease(straight, .5f, 1f);
        Finger("index_0_R", "index_1_R", "index_2_R", wrist + new Vector3(3.49f, -.05f, revolver ? 2.02f : 1.72f),
            Turn(-2f - 18f * lift, 6f - 9f * straight, 74f),
            Turn(3f - 11f * lift, 27f - 25f * straight, 73f),
            Turn(12f - 14f * lift, 66f - 56f * straight, 79f), 1.71f, 1.15f);
        GripFinger("middle", revolver ? -3.96f : -2.96f, revolver ? -3.16f : -2.94f, 2.12f);
        GripFinger("ring", revolver ? -4.27f : -3.24f, revolver ? -4.01f : -3.81f, 1.84f);
        GripFinger("pinky", revolver ? -4.45f : -3.52f, revolver ? -4.84f : -4.65f, 1.5f);
    }

    public virtual void GripFinger(string finger, float x, float z, float length)
    {
        var bend = new Vector3(x, -.61f, z);
        var start = bend - new Vector3(MathF.Sqrt(length * length - 1.11f), 1f, .33f);
        Finger(finger + "_0_R", finger + "_1_R", finger + "_2_R", start,
            Contact(Turn(9f, 43f, 86f), bend - start, 1f), Turn(4f, 98f, 93f), Turn(-5f, 157f, 98f), length, 1.18f);
    }
}
