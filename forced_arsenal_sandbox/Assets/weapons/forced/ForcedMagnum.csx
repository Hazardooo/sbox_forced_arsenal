[Title("Magnum")]
public sealed class ForcedMagnum : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(14.45f,-4.62f,-3.27f);
    public override float HipPitch => -.65f;
    public override float HipYaw => -1.55f;
    public override Vector3 SupportWrist => new Vector3(-11,7,-22);
    public override float SightHeight => 1.78f;
    protected override Vector3 AimPosition(float height) => new Vector3(16,0,-height*.75f);
    protected override Vector3 InspectPosition() => new Vector3(17.2f,-1.15f,-2.18f+.055f*MathF.Sin(Time.Now*2));
    protected override Rotation InspectRotation() => Turn(-11+MathF.Sin(Time.Now*2),42,18);
    protected override void GripFinger(string finger,float x,float z,float length)
    {
        // Follow the deeper front strap, easing out towards the flared heel.
        float inset=finger=="middle" ? .42f : finger=="ring" ? .39f : .26f;
        base.GripFinger(finger,x-inset,z,length);
    }

    public override float KickScale => 0;

    private float Settle(float u)
    {
        u=Math.Clamp(u,0f,1f);
        return 1-MathF.Exp(-6*u)*(MathF.Cos(6*u)+MathF.Sin(6*u))*(1-Ease(u,.76f,1));
    }

    private float Impulse(float u)
    {
        float left=1-Math.Clamp(u,0f,1f);
        return 1-left*left*left;
    }

    private GameObject cylinder, cartridges;
    private Vector3 center;

    public override void BindAction(GameObject gun)
    {
        cylinder=gun.Children.First(c=>c.Name=="Cylinder");
        cartridges=gun.Children.First(c=>c.Name=="Cartridges");
        center=cylinder.LocalPosition;
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float open=Settle((t-.074f)/.15f)-Settle((t-.748f)/.119f);
        float eject=Impulse((t-.263f)/.093f)-.93f*Ease(t,.521f,.635f)-.07f*Settle((t-.646f)/.045f);
        // Keep the cases clear of the chambers while the hand changes loads.
        float load=Ease(t,.36f,.425f)-Ease(t,.454f,.516f);
        var pivot=new Vector3(0,0,-1.47f);
        var swing=Turn(0,0,-89*open);
        cylinder.LocalPosition=center+pivot-swing*pivot;
        float index=Impulse(TimeSinceShoot/.064f);
        float step=6-Clip1-(1-index);
        cylinder.LocalRotation=Turn(0,0,60*step);
        cartridges.LocalRotation=cylinder.LocalRotation;
        cartridges.LocalPosition=cylinder.LocalPosition+new Vector3(-3.28f*eject,0,-5*load);
        cartridges.Enabled=load<.98f;

        // Visual recoil pivots at the right wrist, independent of gameplay recoil.
        float shot=Impulse((TimeSinceShoot-.021f)/.031f)*(1-Settle((TimeSinceShoot-.052f)/.20f));
        float click=Ease(TimeSinceShoot,.049f,.064f)-Ease(TimeSinceShoot,.064f,.098f);
        float tap=Ease(t,.638f,.655f)-Ease(t,.655f,.697f);
        float latch=Ease(t,.77f,.79f)-Ease(t,.79f,.84f);
        var wristPivot=new Vector3(-9.01f,-1.32f,-3.99f)*gun.LocalScale.x;
        var before=gun.LocalRotation*Turn(0,0,-9f*(1-AimBlend));
        var after=before*Turn(-(7.7f-4.25f*AimBlend)*shot+.5f*click-.69f*tap,0,1.1f*shot-1.6f*latch);
        gun.LocalPosition+=before*wristPivot-after*wristPivot+before*new Vector3(-1.16f*shot,.09f*latch,.10f*tap);
        gun.LocalRotation=after;

        LowerForReload(gun,t);
        Arm(true,SupportWrist,Turn(0,-19,54),0,0);
        FiringHand(true);
    }
}
