[Title("АК-47")]
public sealed class ForcedAk47 : ArsenalRifle
{
    public override float SightHeight => 1.795f;
    public override Vector3 HipPosition => new Vector3(13.1f, -4.65f, -4.2f);
    public override Vector3 SupportWrist => new Vector3(4.65f, 1.98f, -2.28f);
    public override Rotation SupportPalm => Turn(-4.7f, -31.6f, 6.5f);
    public override bool UseElbowIk => true;
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -0.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 14f);
    public override Vector3 AimPosition(float height) => new Vector3(13.2f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -3.3f, -3.2f);
    public override Rotation InspectRotation() => Turn(-11f + MathF.Sin(Time.Now * 2f) * .8f, 42f, 10f);

    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.55f, -.78f, .58f) : i == 1 ? new Vector3(1.30f, -.45f, .46f) : new Vector3(1.05f, -.32f, .32f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.62f, -2.35f, .50f) :
                  i == 1 ? new Vector3(.72f, -1.18f, .98f) :
                  i == 2 ? new Vector3(.56f, -.62f, 1.02f) : new Vector3(.45f, -.34f, .96f))
               : j == 1 ? new Vector3(.18f, .02f, 1.02f) : new Vector3(.16f, .48f, .74f);

    public override float BoltPulse(float kick)
    {
        float t = TimeSinceShoot;
        return Impulse(t / .019f) * (1f - Ease(t, .024f, .083f));
    }

    public override float RecoilPulse()
    {
        float t = TimeSinceShoot;
        float decay = Math.Max(0f, t - .036f);
        return Ease(t, .012f, .036f) * MathF.Exp(-29f * decay) * MathF.Cos(31f * decay);
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        // Compensate for the pitch already applied by Animate about the receiver.
        var shoulder = new Vector3(-16.5f, 0f, -1.6f);
        var pitch = Turn(kick * (3f - 2f * AimBlend), 0f, 0f);
        float seat = Pulse(t, .637f, .655f, .655f, .69f);
        float settle = Pulse(t, .66f, .69f, .69f, .74f);
        var tap = new Vector3(-.08f * BoltPulse(kick), 0f, .14f * seat - .08f * settle);
        gun.LocalPosition += gun.LocalRotation * (pitch * shoulder - shoulder + tap);
        base.PoseAction(gun, t, loose, outMag, hand, rack, reach, kick);
    }

    public override Transform MagazinePose(float t, float loose, float outMag)
    {
        // Rock around the front lip, then carry the curved magazine below frame.
        var hook = new Vector3(1.22f, 0f, 0f);
        float incoming = Ease(t, .386f, .42f) * (1f - Ease(t, .47f, .6f));
        // Roll the free magazine across the palm only after it clears the well.
        float turn = Ease(t, .21f, .295f) * (1f - Ease(t, .505f, .596f));
        var magRot = Turn(-23f * loose + 18f * turn, -61f * turn + 9f * incoming, -8f * loose + 13f * incoming);
        var mag = new Vector3(1f, 0f, -1f) + hook - magRot * hook;
        mag += new Vector3(.45f, 1.2f, -1.66f) * loose + new Vector3(1.1f, 1.1f, 0f) * turn + new Vector3(-2f, 3.8f, -13f) * outMag + new Vector3(1.7f, -1.2f, 0f) * incoming;
        mag += new Vector3(0f, 0f, -.17f) * Pulse(t, .56f, .621f, .633f, .655f);
        return new Transform(mag, magRot);
    }
}
