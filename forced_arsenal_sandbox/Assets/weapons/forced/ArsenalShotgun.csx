// Input edge shared by shotguns. The host still owns ammo and shell insertion.
public class ArsenalShotgun : ArsenalRifle
{
    public override int ModeCount => 1;
    public override bool ManualRack => false;
    private bool triggerHeld;

    protected override void OnControl()
    {
        if(!Input.Down("attack1")) triggerHeld=false;
        base.OnControl();
    }

    protected override bool WantsPrimaryAttack() => !triggerHeld && Input.Pressed("attack1");

    public override void PrimaryAttack()
    {
        triggerHeld=true;
        base.PrimaryAttack();
    }
}
