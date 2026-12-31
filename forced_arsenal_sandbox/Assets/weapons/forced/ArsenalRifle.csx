// Base class for magazine-fed rifles, SMGs, and bolt-action rifles.
public class ArsenalRifle : ArsenalWeapon
{
    private GameObject magazine, bolt;
    private Vector3 pendingMag;
    private Rotation pendingRotation;
    private bool pendingPose;

    public override bool ManualRack => true;
    public virtual Rotation SupportPalm => Turn(0f, -49f, 5f);
    public virtual float BoltPulse(float kick) => kick;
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
        var placement = MagazinePose(t, loose, outMag);
        var mag = placement.Position;
        var magRot = placement.Rotation;

        // Skinning applies the wrist pose on the next animation tick.
        // Present the matching local transform, skipping the queue on cancel.
        var gripPoint = new Vector3(-1.54f, 1.84f, -5.01f);
        var gripRotation = Turn(-21f, -6f, 91f);
        bool showPrevious = IsReloading && pendingPose;
        magazine.LocalPosition = showPrevious ? pendingMag : mag;
        magazine.LocalRotation = showPrevious ? pendingRotation : magRot;
        pendingMag = mag;
        pendingRotation = magRot;
        pendingPose = IsReloading;

        bolt.LocalPosition = new Vector3(1f - 2.67f * Math.Max(BoltPulse(kick), rack), 0f, 1f);

        var grasp = mag + magRot * gripPoint;
        var wrist = Mix(SupportWrist, grasp, hand) + new Vector3(.25f, 1.63f, -1.43f) * (4f * hand * (1f - hand));
        var palm = Rotation.Slerp(SupportPalm, magRot * gripRotation, hand);
        Arm(true, wrist, palm, 4f * hand * (1f - hand), hand);

        var right = Mix(new Vector3(-8.28f, -1.65f, -3.08f), new Vector3(-3.68f - 2.67f * rack, -3.99f, -.48f), reach);
        right += new Vector3(0f, -2.1f, 0f) * (4f * reach * (1f - reach));
        Arm(false, right, Rotation.Slerp(Turn(-3f, -3f, 92f), Turn(-4f, 6f, 82f), reach), 4f * reach * (1f - reach), reach);
    }
}
