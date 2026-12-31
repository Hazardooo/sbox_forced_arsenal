[Title("Glock-17")]
public sealed class ForcedGlock17 : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.2f, -3.85f, -2.62f);
    public override float SightHeight => 1.57f;
    public override Vector3 AimPosition(float height) => new Vector3(15.6f, 0f, -height * .75f);
    public override bool UseElbowIk => true;
    public override ArmIkConfig LeftArmIk => ArsenalPistol.PistolSupportArm;
    public override ArmIkConfig RightArmIk => ArsenalPistol.PistolTriggerArm;

    public override Vector3 SupportWrist => new Vector3(-7.50f, 1.18f, -5.22f);
    public override Rotation SupportPalm => Turn(-10f, -4f, 48f);
    public override Vector3 PistolWrist => new Vector3(-8.55f, -1.16f, -3.05f);
    public override Vector3 MagazineWrist => new Vector3(-8.45f, 1.68f, -6.68f);
    public override bool LowerBelowFrame => false;
    public override Vector3 ReloadOffset => new Vector3(.65f, -.92f, .22f);
    public override Angles ReloadAngles => new Angles(4f, 14f, 19f);

    public override bool UseWristRecoil => true;
    public override Vector3 MagPullShift => new Vector3(-2.16f, 0f, -5.24f);
    public override Vector3 MagPivot => new Vector3(-5.84f, 0f, -5.25f);

    public override Vector3 InspectPosition() => new Vector3(16f, -1.25f, -2.45f + .065f * MathF.Sin(Time.Now * 2f));
    public override Rotation InspectRotation() => Turn(-13f + 1.2f * MathF.Sin(Time.Now * 2f), 44f, 10f);

    private float triggerRelease;
    public override float TriggerRelease => triggerRelease;

    public override void PoseSupportFingers(Vector3 wrist, Rotation palm, float hand)
    {
        triggerRelease = Ease(hand, 0f, .7f);
        PoseThumbsForwardSupport(wrist, palm, hand);
    }

    public override void GripFinger(string finger, float x, float z, float length)
    {
        base.GripFinger(finger, x + .13f * Math.Min(0f, z + 1.05f), z, length);
    }
}
