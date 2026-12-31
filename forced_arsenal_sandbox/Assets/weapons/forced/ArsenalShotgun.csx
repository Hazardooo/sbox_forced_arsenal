// Base class for manual/single-trigger shotguns (pump and break-action).
public class ArsenalShotgun : ArsenalWeapon
{
    public override int ModeCount => 1;
    private bool triggerHeld;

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
