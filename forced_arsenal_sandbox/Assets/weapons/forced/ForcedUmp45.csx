[Title("UMP-45")]
public sealed class ForcedUmp45 : ArsenalRifle
{
    public override float SightHeight => 2.68f;
    public override float KickScale => .61f;
    public override bool ManualRack => false;
    public override bool UseElbowIk => true;
    public override bool AnchorSprintShoulders => true;
    public override Vector3 ShoulderPivot => new Vector3(-16.6f, 0f, -1.35f);
    public override Vector3 HipPosition => new Vector3(14.36f, -4.65f, -4.2f);
    public override Vector3 AimPosition(float height) => new Vector3(13.3f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -2.75f, -3.1f);
    public override Rotation InspectRotation() => Turn(-11f + .8f * MathF.Sin(Time.Now * 2f), 42f, 10f);
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 14f);
    public override Vector3 SupportWrist => new Vector3(3.38f, 2.26f, -2.64f);
    public override Rotation SupportPalm => Turn(-4.7f, -45f, 6.5f);
    public override Vector3 MagazineWrist => new Vector3(-1.65f, 1.86f, -5.22f);

    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.54f, -.63f, .62f) : i == 1 ? new Vector3(1.28f, -.32f, .52f) : new Vector3(1.06f, -.12f, .31f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.92f, -2.12f, .78f) :
                  i == 1 ? new Vector3(.66f, -.91f, 1.15f) :
                  i == 2 ? new Vector3(.55f, -.49f, 1.21f) : new Vector3(.41f, -.34f, 1.12f))
               : j == 1 ? new Vector3(.19f, i == 0 ? -.38f : .06f, 1.01f)
                        : new Vector3(.12f, i == 0 ? .13f : .52f, .77f);

    public override void PoseFiringHand(float rack, float reach)
    {
        Arm(false, new Vector3(-8.34f, -1.62f, -3.32f), Turn(-3f, -3f, 92f), 0f, 0f);
    }

    public override Transform MagazinePose(float t, float loose, float outMag)
    {
        // Keep both lateral travel and tilt inside the fully withdrawn phase.
        float free = Pulse(t, .29f, .38f, .435f, .53f);
        var pos = new Vector3(1f, 0f, -1f - 3.45f * loose)
            + new Vector3(-1.6f * free, 4.2f * free, -11f * outMag);
        return new Transform(pos, Turn(13f * free, -32f * free, -9f * free));
    }
}
