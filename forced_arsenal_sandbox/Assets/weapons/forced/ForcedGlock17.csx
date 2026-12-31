[Title("Glock-17")]
public sealed class ForcedGlock17 : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.2f, -3.85f, -2.62f);
    public override float SightHeight => 1.57f;
    public override Vector3 AimPosition(float height) => new Vector3(15.6f, 0f, -height * .75f);
    public override Vector3 SupportWrist => new Vector3(-8.88f, -.21f, -5.52f);
    public override Vector3 PistolWrist => new Vector3(-8.78f, -1.34f, -3.31f);
    public override Vector3 MagazineWrist => new Vector3(-7.39f, 1.87f, -6.42f);

    public override bool UseWristRecoil => true;
    public override Vector3 MagPullShift => new Vector3(-2.16f, 0f, -5.24f);
    public override Vector3 MagPivot => new Vector3(-5.84f, 0f, -5.25f);

    public override Vector3 InspectPosition() => new Vector3(16f, -1.25f, -2.45f + .065f * MathF.Sin(Time.Now * 2f));
    public override Rotation InspectRotation() => Turn(-13f + 1.2f * MathF.Sin(Time.Now * 2f), 44f, 10f);

    public override void GripFinger(string finger, float x, float z, float length)
    {
        base.GripFinger(finger, x + .13f * Math.Min(0f, z + 1.05f), z, length);
    }
}
