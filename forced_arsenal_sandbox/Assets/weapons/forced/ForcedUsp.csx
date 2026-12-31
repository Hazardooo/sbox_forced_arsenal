[Title("USP")]
public sealed class ForcedUsp : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.55f, -3.93f, -2.81f);
    public override float SightHeight => 1.77f;
    public override Vector3 AimPosition(float height) => new Vector3(16.4f, 0f, -height * .77f);
    public override bool UseElbowIk => true;
    // At 0.77 viewmodel scale the rifle shoulder would put the right elbow at full extension.
    private static readonly ArmIkConfig SupportArm = new ArmIkConfig(
        new Vector3(-2f, 4.5f, -8.6f), new Vector3(.05f, .46f, -.91f));
    private static readonly ArmIkConfig TriggerArm = new ArmIkConfig(
        new Vector3(-3.7f, -6f, -8f), new Vector3(0f, -.55f, -1f));
    public override ArmIkConfig LeftArmIk => SupportArm;
    public override ArmIkConfig RightArmIk => TriggerArm;
    public override Vector3 SupportWrist => new Vector3(-7.49f, 2.12f, -4.91f);
    public override Rotation SupportPalm => Turn(-12f, -12f, 78f);
    public override Vector3 PistolWrist => new Vector3(-8.59f, -1.39f, -3.45f);
    public override Vector3 MagazineWrist => new Vector3(-8.03f, 1.73f, -7.08f);
    public override bool LowerBelowFrame => false;
    public override Vector3 ReloadOffset => new Vector3(.65f, -.92f, .22f);
    public override Angles ReloadAngles => new Angles(4f, 14f, 19f);

    public override bool UseWristRecoil => true;
    public override float SlideBackTime => .029f;
    public override float SlideCloseStart => .042f;
    public override float SlideCloseDuration => .083f;
    public override float SlideImpactStart => .068f;
    public override float SlideImpactPeak => .09f;
    public override float SlideImpactEnd => .125f;
    public override float RecoilPitchHip => 3.95f;
    public override float RecoilPitchAim => 1.70f;
    public override float RecoilKickback => .83f;
    public override Vector3 MagPullShift => new Vector3(-1.48f, 0f, -5.64f);
    public override Vector3 MagPivot => new Vector3(-5.15f, 0f, -5.7f);

    public override Vector3 InspectPosition() => new Vector3(16.8f, -1.34f, -2.68f + .065f * MathF.Sin(Time.Now * 2f));
    public override Rotation InspectRotation() => Turn(-13f + 1.2f * MathF.Sin(Time.Now * 2f), 42f, 9f);

    private float triggerRelease;
    public override float TriggerRelease => triggerRelease;

    public override void PoseSupportFingers(Vector3 wrist, Rotation palm, float hand)
    {
        triggerRelease = Ease(hand, 0f, .7f);
        // Keep both thumbs forward. The support fingers wrap outside the firing fingers.
        var basis = Rotation.Slerp(SupportPalm, Turn(-21f, -6f, 91f), hand);
        var delta = palm * basis.Inverse;
        float spread = 4f * hand * (1f - hand);
        WrapFinger("thumb", wrist, delta, hand, spread, new Vector3(.81f, .05f, 1.41f),
            Turn(-39f, -6f, 95f), Turn(-26f, -10f, 105f), Turn(-11f, -6f, 114f), 1.87f, 1.43f);
        WrapFinger("index", wrist, delta, hand, spread, new Vector3(3.43f, -.35f, 1.78f),
            Turn(-3f, -25f, 84f), Turn(3f, -83f, 93f), Turn(5f, -139f, 104f), 1.71f, 1.15f);
        WrapFinger("middle", wrist, delta, hand, spread, new Vector3(3.51f, -.56f, .92f),
            Turn(-4f, -31f, 83f), Turn(-2f, -97f, 98f), Turn(0f, -154f, 108f), 2.13f, 1.3f);
        WrapFinger("ring", wrist, delta, hand, spread, new Vector3(3.36f, -.76f, .13f),
            Turn(-4f, -34f, 78f), Turn(-7f, -101f, 99f), Turn(-8f, -155f, 112f), 1.85f, 1.19f);
        WrapFinger("pinky", wrist, delta, hand, spread, new Vector3(3.02f, -.91f, -.62f),
            Turn(-6f, -38f, 74f), Turn(-12f, -101f, 100f), Turn(-10f, -156f, 118f), 1.49f, .88f);
    }

    // Rotate the thumb along the flat of the magazine and curl the fingers around its front edge.
    public void WrapFinger(string finger, Vector3 wrist, Rotation delta, float hand, float spread,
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
}
