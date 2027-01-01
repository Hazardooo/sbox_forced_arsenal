[Title("P-12")]
public sealed class ArsenalPump : ArsenalShotgun
{
    public override float SightHeight => 2.055f;
    public override float KickScale => 1.48f;
    public override bool UseElbowIk => true;
    public override bool ShowInspectAmmo => true;
    public override string FormatInspectReserve(ArsenalMount mount, int loose) => "УСТАНОВКА МОДУЛЕЙ НЕДОСТУПНА";
    public override Vector3 HipPosition => new Vector3(13.1f, -4.65f, -4.2f);
    public override Vector3 AimPosition(float height) => new Vector3(13.2f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(16f, -3.3f, -3.2f);
    public override Rotation InspectRotation() => Turn(-11f + .8f * MathF.Sin(Time.Now * 2f), 42f, 10f);
    public override Vector3 ReloadOffset => new Vector3(1.1f, -1.15f, -.55f);
    public override Angles ReloadAngles => new Angles(4f, 7f, 18f);
    public override Vector3 SupportWrist => new Vector3(4.86f, 2.12f, -2.52f);
    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.57f, -.76f, .52f) : i == 1 ? new Vector3(1.34f, -.45f, .38f) : new Vector3(1.08f, -.29f, .24f);

    public override Vector3 LeftFingerDirection(int i, int j) =>
        j == 0 ? (i == 0 ? new Vector3(.65f, -2.42f, .46f) :
                  i == 1 ? new Vector3(.75f, -1.24f, .89f) :
                  i == 2 ? new Vector3(.59f, -.68f, .98f) : new Vector3(.49f, -.38f, .94f))
               : j == 1 ? new Vector3(.21f, .01f, 1f) : new Vector3(.15f, .52f, .72f);

    private GameObject pump, slide, shell;
    private float loading, previousTravel;
    private TimeSince insertClock;
    private bool firstRound, pumpSound;
    [Property] public SoundEvent CycleSound {get;set;}

    public override bool CanReload() => TimeSinceShoot>.62f && base.CanReload();

    protected override void OnReloadStarted()
    {
        base.OnReloadStarted();
        firstRound=true;
        insertClock=0;
    }

    protected override void OnReloadInserted()
    {
        base.OnReloadInserted();
        firstRound=false;
        insertClock=0;
    }

    public override void BindAction(GameObject gun)
    {
        pump=gun.Children.First(x=>x.Name.Contains("Pump"));
        slide=gun.Children.First(x=>x.Name.Contains("Slide"));
        shell=gun.Children.First(x=>x.Name.Contains("Shell"));
        shell.Enabled=false;
        previousTravel=loading=0;
        pumpSound=false;
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float shot=TimeSinceShoot;
        float back=Pulse(shot,.162f,.32f,.361f,.55f);
        var shoulder = new Vector3(-18.5f, 0f, -1.7f);
        var pitch = Turn(kick * (3f - 2f * AimBlend), 0f, 0f);
        gun.LocalPosition += gun.LocalRotation * (pitch * shoulder - shoulder);
        if(shot<.15f) pumpSound=true;
        if(pumpSound && shot>=.18f)
        {
            if(shot<.55f && CycleSound!=null) GameObject.PlaySound(CycleSound);
            pumpSound=false;
        }
        // Render the slide on the same skinning tick as the supporting hand.
        pump.LocalPosition=new Vector3(-2.51f*previousTravel,0,0);
        slide.LocalPosition=pump.LocalPosition;
        previousTravel=back;
        loading=Math.Clamp(loading+(IsReloading?4.7f:-5.2f)*Time.Delta,0,1);
        float tilt=Ease(loading,0,1);
        float progress=IsReloading?Math.Clamp(insertClock/(firstRound?ReloadStartTime:ReloadTime),0,1):0;
        // The last quarter is the empty hand returning for the next round.
        float cycle=firstRound?Math.Clamp((progress-.231f)/.769f,0f,1f):progress;
        float seat=Ease(cycle,.446f,.744f);
        float lift=Ease(cycle,.13f,.568f);
        var reload = ReloadAngles;
        gun.LocalPosition+=new Vector3(-.69f*back,0,-.58f*back)+ReloadOffset*tilt;
        gun.LocalRotation*=Turn(3.1f*back+reload.pitch*tilt,reload.yaw*tilt,reload.roll*tilt+3*back);
        var rest=SupportWrist-new Vector3(2.51f*back,0,0);
        var feed=new Vector3(.29f+2.42f*seat,2.54f*(1-lift),-1.18f-6.695f*(1-lift)+.61f*seat);
        shell.Enabled=IsReloading && cycle>.03f && cycle<.75f;
        shell.LocalPosition=feed;
        shell.LocalRotation=Turn(-8*(1-lift),-12*(1-lift),0);
        var palmAnchor=Mix(feed,new Vector3(.29f,2.54f,-7.875f),Ease(cycle,.75f,1));
        var wrist=Mix(rest,palmAnchor+new Vector3(-3.71f,1.56f,-1.23f),tilt);
        wrist+=new Vector3(0,1.78f,-1.4f)*(4*tilt*(1-tilt));
        Arm(true,wrist,Rotation.Slerp(Turn(-4.7f,-32f,6.5f),Turn(-4,-24,8),tilt),.34f*tilt,0);
        Arm(false,new Vector3(-9.04f,-1.62f,-3.10f),Turn(-3,-3,92),0,0);
    }
}
