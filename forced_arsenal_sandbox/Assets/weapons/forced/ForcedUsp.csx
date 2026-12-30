[Title("USP")]
public sealed class ForcedUsp : ArsenalPistol
{
    public override Vector3 HipPosition => new Vector3(16.55f,-3.93f,-2.81f);
    public override float SightHeight => 1.77f;
    protected override Vector3 AimPosition(float height) => new Vector3(16.4f,0,-height*.77f);
    public override Vector3 SupportWrist => new Vector3(-8.61f,-.21f,-5.66f);
    protected override Vector3 PistolWrist => new Vector3(-8.59f,-1.39f,-3.45f);
    protected override Vector3 MagazineWrist => new Vector3(-6.82f,1.94f,-6.78f);
    // One small overshoot, then settle exactly at the end of the phase.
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

    protected override float SlideTravel(float t,bool empty)
    {
        if(empty && IsReloading) return 1-Settle((t-.725f)/.085f);
        float back=Impulse(TimeSinceShoot/.029f);
        return Clip1<=0 ? back : back*(1-Settle((TimeSinceShoot-.042f)/.083f));
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        float pull=Impulse((t-.184f)/.115f);
        float feed=.94f*Ease(t,.521f,.623f)+.06f*Settle((t-.64f)/.038f);
        float free=Ease(t,.297f,.385f)-Ease(t,.435f,.518f);
        var shift=new Vector3(-1.48f,0,-5.64f)*(pull-feed)+new Vector3(1.7f,3.8f,-8)*free;
        var pivot=new Vector3(-5.15f,0,-5.7f);
        var rotation=Turn(14*free,-25*free,-12*free);
        return new Transform(shift+pivot-rotation*pivot,rotation);
    }

    protected override Vector3 InspectPosition() => new Vector3(16.8f,-1.34f,-2.68f+.065f*MathF.Sin(Time.Now*2));

    protected override Rotation InspectRotation() => Turn(-13+1.2f*MathF.Sin(Time.Now*2),42,9);

    // Apply visual recoil here, around the wrist. Gameplay recoil stays in the prefab.
    public override float KickScale => 0;
    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float shot=Impulse((TimeSinceShoot-.018f)/.023f)*(1-Settle((TimeSinceShoot-.041f)/.116f));
        float close=Clip1>0 ? Ease(TimeSinceShoot,.068f,.09f)-Ease(TimeSinceShoot,.09f,.125f) : 0;
        float tap=Ease(t,.638f,.652f)-Ease(t,.652f,.695f);
        float release=Ease(t,.18f,.19f)-Ease(t,.19f,.235f);
        var pivot=PistolWrist*gun.LocalScale.x;
        var before=gun.LocalRotation;
        var after=before*Turn(-(3.95f-2.25f*AimBlend)*shot+.47f*close-.7f*tap+.32f*release,0,.32f*shot);
        gun.LocalPosition+=before*pivot-after*pivot+before*new Vector3(-.83f*shot+.06f*close,0,.1f*tap-.045f*release);
        gun.LocalRotation=after;
        float grip=Settle((t-.025f)/.154f)-Settle((t-.665f)/.145f);
        base.PoseAction(gun,t,loose,outMag,Math.Clamp(grip,0f,1f),rack,reach,shot);
    }
}
