[Title("USP")]
public sealed class ForcedUsp : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.55f, -3.93f, -2.81f);
    public override float SightHeight => 1.77f;
    public override Vector3 AimPosition(float height) => new Vector3(16.4f, 0f, -height * .77f);
    public override Vector3 SupportWrist => new Vector3(-8.61f, -.21f, -5.66f);
    public override Vector3 PistolWrist => new Vector3(-8.59f, -1.39f, -3.45f);
    public override Vector3 MagazineWrist => new Vector3(-6.82f, 1.94f, -6.78f);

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
}
