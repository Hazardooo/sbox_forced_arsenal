// Base class for manual/single-trigger shotguns (pump and break-action).
public class ArsenalShotgun : ArsenalWeapon
{
    public override int ModeCount => 1;
    private bool triggerHeld;

    protected override void UpdateBodyAnimations(SkinnedModelRenderer body)
    {
        base.UpdateBodyAnimations(body);
        // Use the transition into the two-handed pose without the shotgun spin.
        body.Animation.Parameters.TrySet("b_deploy", false);
    }

    protected override void OnControl()
    {
        if (!Input.Down("attack1")) triggerHeld = false;
        base.OnControl();
    }

    protected override bool WantsPrimaryAttack() => !triggerHeld && Input.Pressed("attack1");

    public override void PrimaryAttack()
    {
        triggerHeld = true;
        base.PrimaryAttack();
    }
}
