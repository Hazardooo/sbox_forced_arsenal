// Base class for magazine-fed rifles, SMGs, and bolt-action rifles.
public class ArsenalRifle : ArsenalWeapon
{
    private GameObject magazine, bolt;
    private Vector3 pendingMag;
    private Rotation pendingRotation;
    private bool pendingPose;

    public override bool ManualRack => true;
    public virtual Rotation SupportPalm => Turn(0f, -49f, 5f);
    public virtual Vector3 MagazineWrist => new Vector3(-1.54f, 1.84f, -5.01f);
    public virtual Vector3 ShoulderPivot => Vector3.Zero;
    public virtual float BoltPulse(float kick)
    {
        if (ShoulderPivot.x == 0f) return kick;
        float t = TimeSinceShoot;
        return Impulse(t / .019f) * (1f - Ease(t, .024f, .083f));
    }

    public override float RecoilPulse()
    {
        float t = TimeSinceShoot;
        if (ShoulderPivot.x == 0f) return base.RecoilPulse();
        float decay = Math.Max(0f, t - .036f);
        return KickScale * Ease(t, .012f, .036f) * MathF.Exp(-29f * decay) * MathF.Cos(31f * decay);
    }
    public virtual Transform MagazinePose(float t, float loose, float outMag) => new Transform(new Vector3(1f, 0f, -1f), Rotation.Identity);

    protected override void OnReloadStarted()
    {
        pendingPose = false;
        base.OnReloadStarted();
    }

    public override void BindAction(GameObject gun)
    {
        magazine = gun.Children.First(c => c.Name.Contains("Magazine"));
        bolt = gun.Children.First(c => c.Name.Contains("Bolt carrier"));
        pendingPose = false;
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        float cycle = BoltPulse(kick);
        if (ShoulderPivot.x != 0f)
        {
            // Compensate for the pitch already applied by Animate about the receiver.
            var shoulder = ShoulderPivot;
            var pitch = Turn(kick * (3f - 2f * AimBlend), 0f, 0f);
            float seat = Pulse(t, .637f, .655f, .655f, .69f);
            float settle = Pulse(t, .66f, .69f, .69f, .74f);
            var tap = new Vector3(-.08f * cycle, 0f, .14f * seat - .08f * settle);
            gun.LocalPosition += gun.LocalRotation * (pitch * shoulder - shoulder + tap);
        }

        var placement = MagazinePose(t, loose, outMag);
        var mag = placement.Position;
        var magRot = placement.Rotation;

        // Skinning applies the wrist pose on the next animation tick.
        // Present the matching local transform, skipping the queue on cancel.
        var gripRotation = Turn(-21f, -6f, 91f);
        bool showPrevious = IsReloading && pendingPose;
        magazine.LocalPosition = showPrevious ? pendingMag : mag;
        magazine.LocalRotation = showPrevious ? pendingRotation : magRot;
        pendingMag = mag;
        pendingRotation = magRot;
        pendingPose = IsReloading;

        PoseBolt(bolt, cycle, rack);

        var grasp = mag + magRot * MagazineWrist;
        var wrist = Mix(SupportWrist, grasp, hand) + new Vector3(.25f, 1.63f, -1.43f) * (4f * hand * (1f - hand));
        var palm = Rotation.Slerp(SupportPalm, magRot * gripRotation, hand);
        Arm(true, wrist, palm, 4f * hand * (1f - hand), hand);

        PoseFiringHand(rack, reach);
    }

    public virtual void PoseBolt(GameObject carrier, float cycle, float rack)
    {
        carrier.LocalPosition = new Vector3(1f - 2.67f * Math.Max(cycle, rack), 0f, 1f);
    }

    public virtual void PoseFiringHand(float rack, float reach)
    {
        var right = Mix(new Vector3(-8.28f, -1.65f, -3.08f), new Vector3(-3.68f - 2.67f * rack, -3.99f, -.48f), reach);
        right += new Vector3(0f, -2.1f, 0f) * (4f * reach * (1f - reach));
        Arm(false, right, Rotation.Slerp(Turn(-3f, -3f, 92f), Turn(-4f, 6f, 82f), reach), 4f * reach * (1f - reach), reach);
    }
}
