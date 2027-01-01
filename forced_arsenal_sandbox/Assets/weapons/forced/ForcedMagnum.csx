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
    // Keep reload tucked low toward the lower-right edge so mechanical cues read cleanly without exposing bare forearms.
    public override Vector3 ReloadOffset => new Vector3(-.35f, -1.65f, -2.95f);
    public override Angles ReloadAngles => new Angles(12f, 10f, 24f);

    public override Vector3 AimPosition(float height) => new Vector3(16.3f, 0f, -height * .75f);
    public override Vector3 InspectPosition() => new Vector3(17.1f, -1.25f, -2.35f + .06f * MathF.Sin(Time.Now * 2f));
    public override Rotation InspectRotation() => Turn(-12f + 1.1f * MathF.Sin(Time.Now * 2f), 43f, 12f);

    private float triggerRelease;
    public override float TriggerRelease => triggerRelease;

    public override void PoseFiringThumb(Vector3 wrist, bool revolver)
    {
        // Rest the firing thumb cleanly on top of the support thumb with zero interpenetration.
        Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", wrist + new Vector3(.62f, .96f, 1.28f),
            Turn(-29f, 34f, -26f), Turn(-7f, 20f, -20f), Turn(3f, 10f, -18f), 1.87f, 1.43f);
    }

    public override void PoseSupportThumb(Vector3 wrist, Rotation delta, float hand, float spread)
    {
        // Tuck the support thumb flatter along the walnut grip directly underneath the firing thumb.
        WrapSupportFinger("thumb", wrist, delta, hand, spread, new Vector3(.62f, .34f, 1.22f),
            Turn(-40f, -5f, 102f), Turn(-15f, -8f, 108f), Turn(-4f, -6f, 114f), 1.87f, 1.43f);
    }

    public override void GripFinger(string finger, float x, float z, float length)
    {
        // Follow the deeper front strap, easing out towards the flared heel.
        float inset = finger == "middle" ? .42f : finger == "ring" ? .39f : .26f;
        base.GripFinger(finger, x - inset, z, length);
    }

    private GameObject cylinder, cartridges, hammer, trigger;
    private Vector3 center;

    public override void BindAction(GameObject gun)
    {
        cylinder = gun.Children.First(c => c.Name == "Cylinder");
        cartridges = gun.Children.First(c => c.Name == "Cartridges");
        hammer = gun.Children.First(c => c.Name == "Latch and hammer");
        trigger = gun.Children.First(c => c.Name == "Trigger");
        center = cylinder.LocalPosition;
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        float open = Settle((t - .065f) / .14f) - Settle((t - .765f) / .105f);
        float eject = Impulse((t - .265f) / .09f) - .93f * Ease(t, .52f, .63f) - .07f * Settle((t - .635f) / .045f);
        // Hide spent cases once cleared below the screen edge while fetching fresh rounds.
        float load = Pulse(t, .35f, .41f, .47f, .53f);
        float ejectDrop = Ease(t, .27f, .37f) * (1f - Ease(t, .44f, .51f));
        var pivot = new Vector3(0f, 0f, -1.47f);
        var swing = Turn(0f, 0f, -89f * open);
        cylinder.LocalPosition = center + pivot - swing * pivot;

        float index = Impulse(TimeSinceShoot / .064f);
        float step = 6 - Clip1 - (1f - index);
        cylinder.LocalRotation = Turn(0f, 0f, 60f * step);
        cartridges.LocalRotation = cylinder.LocalRotation;
        cartridges.LocalPosition = cylinder.LocalPosition + new Vector3(-2.10f * eject, .28f * ejectDrop, -.95f * ejectDrop - 6f * load);
        cartridges.Enabled = load < .98f;

        // Hammer slams forward inside the recessed frame channel on fire, then visibly cocks back when loaded.
        float cocked = 0f;
        if (IsReloading)
        {
            cocked = Ease(t, .84f, .96f);
        }
        else if (Clip1 > 0)
        {
            float drop = Impulse(TimeSinceShoot / .028f);
            float recock = Settle((TimeSinceShoot - .19f) / .19f);
            float bounce = Pulse(TimeSinceShoot, .028f, .045f, .045f, .078f);
            cocked = Math.Clamp(1f - drop + recock + .08f * bounce, 0f, 1.05f);
        }
        else
        {
            cocked = (1f - Impulse(TimeSinceShoot / .028f)) + .08f * Pulse(TimeSinceShoot, .028f, .045f, .045f, .078f);
        }
        var hammerPivot = new Vector3(-4.751f, 0f, -.210f);
        var hammerRot = Turn(-32f * cocked, 0f, 0f);
        hammer.LocalPosition = hammerPivot - hammerRot * hammerPivot;
        hammer.LocalRotation = hammerRot;

        // Trigger pulls cleanly back around its upper pin during firing.
        float trigPull = Impulse(TimeSinceShoot / .026f) * (1f - Ease(TimeSinceShoot, .045f, .145f));
        var triggerPivot = new Vector3(-2.72f, 0f, -1.15f);
        var triggerRot = Turn(22f * trigPull, 0f, 0f);
        trigger.LocalPosition = triggerPivot - triggerRot * triggerPivot;
        trigger.LocalRotation = triggerRot;

        // Visual recoil pivots at the right wrist, independent of gameplay recoil.
        float shot = Impulse((TimeSinceShoot - .021f) / .031f) * (1f - Settle((TimeSinceShoot - .052f) / .20f));
        float click = Pulse(TimeSinceShoot, .049f, .064f, .064f, .098f);

        // Weighty revolver reload motion: open flick -> low muzzle-up dump -> tucked muzzle-down load -> crisp wrist-flick close.
        float workDip = Pulse(t, .18f, .30f, .68f, .82f);
        float openFlick = Pulse(t, .04f, .09f, .11f, .20f);
        float dump = Pulse(t, .22f, .30f, .36f, .45f);
        float dumpJolt = Pulse(t, .275f, .31f, .31f, .365f);
        float feedPose = Pulse(t, .44f, .54f, .66f, .76f);
        float tap = Pulse(t, .585f, .615f, .62f, .675f);
        float windup = Pulse(t, .70f, .76f, .76f, .80f);
        float snapShut = Pulse(t, .76f, .80f, .80f, .88f);

        var wristPivot = PistolWrist * gun.LocalScale.x;
        var before = gun.LocalRotation;
        float pitchDelta = -(7.5f - 4.0f * AimBlend) * shot + .5f * click
            - 3.5f * openFlick - 24f * dump - 5f * dumpJolt + 7f * feedPose + 3.2f * tap - 4.5f * snapShut;
        float yawDelta = 4f * dump - 5f * feedPose - 5f * snapShut;
        float rollDelta = 1.1f * shot
            + 9f * openFlick - 6f * dump + 10f * feedPose + 10f * windup - 18f * snapShut;

        var after = before * Turn(pitchDelta, yawDelta, rollDelta);
        gun.LocalPosition += before * wristPivot - after * wristPivot
            + new Vector3(-.35f * workDip + .30f * dump - .15f * feedPose, -.65f * workDip + .28f * snapShut, -1.65f * workDip - .30f * feedPose + .65f * dumpJolt - .42f * tap)
            + before * new Vector3(-1.12f * shot, .12f * snapShut, .16f * tap);
        gun.LocalRotation = after;

        // Tuck support hand cleanly below the bottom screen edge during reload, re-acquiring smoothly after cylinder close.
        float supportOff = Pulse(t, .02f, .14f, .78f, .94f);
        triggerRelease = Ease(supportOff, 0f, .5f);

        var wrist = SupportWrist;
        var palm = SupportPalm;
        if (supportOff > 0f)
        {
            float seatLift = Pulse(t, .50f, .59f, .63f, .72f);
            var lowRest = new Vector3(-9.6f, 2.8f, -13.2f);
            var lowSeat = new Vector3(-7.4f, 2.6f, -9.8f);
            var workWrist = Mix(lowRest, lowSeat, seatLift);
            var workPalm = Rotation.Slerp(Turn(6f, -16f, 52f), Turn(-8f, -12f, 68f), seatLift);

            wrist = Mix(SupportWrist, workWrist, supportOff);
            palm = Rotation.Slerp(SupportPalm, workPalm, supportOff);
        }

        Forearm(true, wrist, palm, supportOff);
        PoseThumbsForwardSupport(wrist, palm, supportOff);
        FiringHand(true);
    }
}
