[Title("USP")]
public sealed class ForcedUsp : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.55f, -3.93f, -2.81f);
    public override float SightHeight => 1.77f;
    public override Vector3 AimPosition(float height) => new Vector3(16.4f, 0f, -height * .77f);
    public override bool UseElbowIk => true;
    public override ArmIkConfig LeftArmIk => ArsenalPistol.PistolSupportArm;
    public override ArmIkConfig RightArmIk => ArsenalPistol.PistolTriggerArm;
    public override Vector3 SupportWrist => new Vector3(-7.38f, 1.24f, -5.36f);
    public override Rotation SupportPalm => Turn(-10f, -4f, 48f);
    public override Vector3 PistolWrist => new Vector3(-8.36f, -1.20f, -3.18f);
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
        PoseThumbsForwardSupport(wrist, palm, hand);
    }
}
