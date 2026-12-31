[Title("Magnum")]
public sealed class ForcedMagnum : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.05f, -3.92f, -2.68f);
    public override float HipPitch => -1.55f;
    public override float HipYaw => 1.2f;
    public override float SightHeight => 1.78f;
    public override float KickScale => 0f;

    public override bool UseElbowIk => true;
    public override ArmIkConfig LeftArmIk => ArsenalPistol.PistolSupportArm;
    public override ArmIkConfig RightArmIk => ArsenalPistol.PistolTriggerArm;

    public override Vector3 PistolWrist => new Vector3(-8.95f, -1.22f, -3.86f);
    public override Vector3 SupportWrist => new Vector3(-8.92f, 1.08f, -5.28f);
    public override Rotation SupportPalm => Turn(-9f, -6f, 50f);
    public override bool LowerBelowFrame => false;
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -.72f);
    public override Angles ReloadAngles => new Angles(4f, 12f, 22f);

    public override Vector3 AimPosition(float height) => new Vector3(16.3f, 0f, -height * .75f);
    public override Vector3 InspectPosition() => new Vector3(17.1f, -1.25f, -2.35f + .06f * MathF.Sin(Time.Now * 2f));
    public override Rotation InspectRotation() => Turn(-12f + 1.1f * MathF.Sin(Time.Now * 2f), 43f, 12f);

    private float triggerRelease;
    public override float TriggerRelease => triggerRelease;

    public override void GripFinger(string finger, float x, float z, float length)
    {
        // Follow the deeper front strap, easing out towards the flared heel.
        float inset = finger == "middle" ? .42f : finger == "ring" ? .39f : .26f;
        base.GripFinger(finger, x - inset, z, length);
    }

    private GameObject cylinder, cartridges;
    private Vector3 center;

    public override void BindAction(GameObject gun)
    {
        cylinder = gun.Children.First(c => c.Name == "Cylinder");
        cartridges = gun.Children.First(c => c.Name == "Cartridges");
        center = cylinder.LocalPosition;
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        float open = Settle((t - .074f) / .15f) - Settle((t - .748f) / .119f);
        float eject = Impulse((t - .263f) / .093f) - .93f * Ease(t, .521f, .635f) - .07f * Settle((t - .646f) / .045f);
        // Keep the cases clear of the chambers while the hand fetches fresh rounds.
        float load = Pulse(t, .36f, .425f, .454f, .516f);
        float ejectDrop = Ease(t, .27f, .37f) * (1f - Ease(t, .44f, .52f));
        var pivot = new Vector3(0f, 0f, -1.47f);
        var swing = Turn(0f, 0f, -89f * open);
        cylinder.LocalPosition = center + pivot - swing * pivot;

        float index = Impulse(TimeSinceShoot / .064f);
        float step = 6 - Clip1 - (1f - index);
        cylinder.LocalRotation = Turn(0f, 0f, 60f * step);
        cartridges.LocalRotation = cylinder.LocalRotation;
        cartridges.LocalPosition = cylinder.LocalPosition + new Vector3(-2.12f * eject, .24f * ejectDrop, -.68f * ejectDrop - 5f * load);
        cartridges.Enabled = load < .98f;

        // Visual recoil pivots at the right wrist, independent of gameplay recoil.
        float shot = Impulse((TimeSinceShoot - .021f) / .031f) * (1f - Settle((TimeSinceShoot - .052f) / .20f));
        float click = Pulse(TimeSinceShoot, .049f, .064f, .064f, .098f);
        float tap = Pulse(t, .638f, .655f, .655f, .697f);
        float latch = Pulse(t, .77f, .79f, .79f, .84f);
        float dumpTilt = Pulse(t, .22f, .30f, .36f, .45f);

        var wristPivot = PistolWrist * gun.LocalScale.x;
        var before = gun.LocalRotation;
        var after = before * Turn(
            -(7.5f - 4.0f * AimBlend) * shot + .5f * click - .69f * tap - 11f * dumpTilt,
            0f,
            1.1f * shot - 1.6f * latch - 5f * dumpTilt);
        gun.LocalPosition += before * wristPivot - after * wristPivot
            + before * new Vector3(-1.12f * shot, .09f * latch, .10f * tap + .25f * dumpTilt);
        gun.LocalRotation = after;

        // Two-hand overlapping-thumb grip at rest; support hand works the cylinder from below-left on reload.
        float supportOff = Pulse(t, .02f, .13f, .84f, .96f);
        triggerRelease = Ease(supportOff, 0f, .55f);

        var wrist = SupportWrist;
        var palm = SupportPalm;
        if (supportOff > 0f)
        {
            float toEject = Pulse(t, .22f, .30f, .35f, .42f);
            float dip = Pulse(t, .35f, .43f, .45f, .53f);
            float toInsert = Pulse(t, .48f, .56f, .68f, .75f);
            float toClose = Pulse(t, .72f, .78f, .83f, .90f);

            // Keep the left wrist low and laterally clear of the sightline so the cylinder and cartridges stay readable.
            var workWrist = new Vector3(-3.35f, 3.35f, -3.45f);
            workWrist = Mix(workWrist, new Vector3(-1.75f, 3.95f, -2.05f), toEject);
            workWrist = Mix(workWrist, new Vector3(-6.20f, 4.75f, -10.6f), dip);
            workWrist = Mix(workWrist, new Vector3(-5.15f - 1.35f * eject, 3.55f, -3.65f - 1.05f * eject), toInsert);
            workWrist = Mix(workWrist, new Vector3(-3.25f, 3.65f - 1.25f * (1f - open), -3.05f), toClose);

            var workPalm = Turn(-14f, -12f, 76f);
            workPalm = Rotation.Slerp(workPalm, Turn(-22f, 4f, 88f), toEject);
            workPalm = Rotation.Slerp(workPalm, Turn(-8f, -18f, 72f), dip);
            workPalm = Rotation.Slerp(workPalm, Turn(-14f, -16f, 82f), toInsert);
            workPalm = Rotation.Slerp(workPalm, Turn(-10f, -8f, 66f), toClose);

            wrist = Mix(SupportWrist, workWrist, supportOff) + new Vector3(.35f, 1.05f, -.45f) * (4f * supportOff * (1f - supportOff));
            palm = Rotation.Slerp(SupportPalm, workPalm, supportOff);
        }

        Forearm(true, wrist, palm, supportOff);
        PoseThumbsForwardSupport(wrist, palm, supportOff);
        FiringHand(true);
    }
}
