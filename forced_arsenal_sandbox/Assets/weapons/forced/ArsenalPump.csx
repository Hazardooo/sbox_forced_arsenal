[Title("P-12")]
public sealed class ArsenalPump : ArsenalShotgun
{
    public override float SightHeight => 2.43f;
    public override float KickScale => 1.48f;
    public override Vector3 SupportWrist => new Vector3(6.26f,2.4f,-2.36f);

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
        float back=Ease(shot,.162f,.32f)-Ease(shot,.361f,.55f);
        if(shot<.15f) pumpSound=true;
        if(pumpSound && shot>=.18f)
        {
            if(shot<.55f && CycleSound!=null) GameObject.PlaySound(CycleSound);
            pumpSound=false;
        }
        // Render the slide on the same skinning tick as the supporting hand.
        pump.LocalPosition=new Vector3(-2.51f*previousTravel,0,0);
        slide.LocalPosition=new Vector3(-2.51f*previousTravel,0,0);
        previousTravel=back;
        loading=Math.Clamp(loading+(IsReloading?4.7f:-5.2f)*Time.Delta,0,1);
        float tilt=Ease(loading,0,1);
        float progress=IsReloading?Math.Clamp(insertClock/(firstRound?ReloadStartTime:ReloadTime),0,1):0;
        // The last quarter is the empty hand returning for the next round.
        float cycle=firstRound?Math.Clamp((progress-.231f)/.769f,0f,1f):progress;
        float seat=Ease(cycle,.446f,.744f);
        float lift=Ease(cycle,.13f,.568f);
        gun.LocalPosition+=new Vector3(-.69f*back,0,-.58f*back)+new Vector3(2.32f,.39f,3.8f)*tilt;
        gun.LocalRotation*=Turn(3.1f*back-7*tilt,9*tilt,47*tilt+3*back);
        var rest=SupportWrist-new Vector3(2.51f*back,0,0);
        var feed=new Vector3(.29f+2.42f*seat,2.54f*(1-lift),-1.855f-6.02f*(1-lift)+.83f*seat);
        shell.Enabled=IsReloading && cycle>.03f && cycle<.75f;
        shell.LocalPosition=feed;
        shell.LocalRotation=Turn(-8*(1-lift),-12*(1-lift),0);
        var palmAnchor=Mix(feed,new Vector3(.29f,2.54f,-7.875f),Ease(cycle,.75f,1));
        var wrist=Mix(rest,palmAnchor+new Vector3(-3.71f,1.56f,-1.23f),tilt);
        wrist+=new Vector3(0,1.78f,-1.4f)*(4*tilt*(1-tilt));
        Arm(true,wrist,Rotation.Slerp(Turn(0,-49,5),Turn(-4,-24,8),tilt),.34f*tilt,0);
        Arm(false,new Vector3(-8.28f,-1.65f,-3.08f),Turn(-3,-3,92),0,0);
    }
}
