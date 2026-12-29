[Title("Мини-обрез")]
public sealed class ArsenalCoach : ArsenalShotgun
{
    public override float SightHeight => 1.254f;
    public override float KickScale => 1.76f;
    public override Vector3 SupportWrist => new Vector3(3.43f,2.52f,-2.36f);

    private GameObject barrels,forearm,lever,leftShell,rightShell;
    private float opening;
    private TimeSince breakClock;
    private int startClip;
    private bool closing;
    [Property] public SoundEvent LatchSound {get;set;}

    public override void BindAction(GameObject gun)
    {
        barrels=gun.Children.First(x=>x.Name.Contains("Twin barrels"));
        forearm=gun.Children.First(x=>x.Name.Contains("Forearm"));
        lever=gun.Children.First(x=>x.Name.Contains("Opening lever"));
        leftShell=gun.Children.First(x=>x.Name.Contains("Left shell"));
        rightShell=gun.Children.First(x=>x.Name.Contains("Right shell"));
        opening=0;
        closing=false;
    }

    protected override void OnReloadStarted()
    {
        base.OnReloadStarted();
        startClip=Clip1;
        breakClock=0;
        closing=true;
    }

    public override bool CanReload() => TimeSinceShoot>.31f && base.CanReload();
    public override bool CanPrimaryAttack() => opening<.02f && base.CanPrimaryAttack();

    // Shell positions are in the tilted barrel frame, relative to the hinge.
    public void ShowShell(GameObject obj,int side,bool full,bool incoming,Vector3 feed,Rotation hinge,Vector3 seat)
    {
        var offset=Vector3.Zero;
        var turn=hinge;
        bool visible=full;
        if(!full && IsReloading)
        {
            float eject=Ease(breakClock,.31f,.604f);
            if(eject<1)
            {
                visible=true;
                offset=new Vector3(-5.4f*eject,side*3.1f*eject,2.8f*eject-6.7f*eject*eject);
                turn=hinge*Turn(93*eject,side*66*eject,0);
            }
            else if(incoming)
            {
                visible=true;
                offset=feed;
            }
        }
        obj.Enabled=visible;
        obj.LocalPosition=seat+hinge*offset;
        obj.LocalRotation=turn;
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float dt=Time.Delta;
        opening=Math.Clamp(opening+dt*(IsReloading?2.54f:-3.24f),0,1);
        float tilt=Ease(opening,0,1);
        if(closing && !IsReloading && opening<.22f)
        {
            if(LatchSound!=null) GameObject.PlaySound(LatchSound);
            closing=false;
        }
        float open=Ease(opening,.21f,1);
        var hinge=Turn(42*open,0,0);
        var pivot=new Vector3(1.19f,0,-.758f);
        var seat=pivot+hinge*(new Vector3(-1.343f,0,.453f)-pivot);
        float clock=breakClock;
        float cycle=IsReloading?Math.Clamp((clock-.615f-(Clip1-startClip)*ReloadTime)/(ReloadStartTime-.615f),0,1):0;
        var feed=new Vector3(-2.87f-1.11f*(1-Ease(cycle,0,.48f)),5.61f*(1-Ease(cycle,.02f,.56f)), -6.73f*(1-Ease(cycle,0,.484f)));
        feed*=1-Ease(cycle,.53f,.93f);
        float restPose=(1-AimBlend)*(1-tilt);
        gun.LocalPosition+=new Vector3(.86f,.42f,.37f)*restPose+new Vector3(4.1f,1.94f,1.13f)*tilt;
        gun.LocalRotation*=Turn(-1.65f*restPose,6*restPose,3.7f*restPose);
        gun.LocalRotation*=Turn(-4*tilt,7*tilt,13*tilt);
        barrels.LocalRotation=hinge;
        forearm.LocalRotation=hinge;
        lever.LocalPosition=new Vector3(-2.31f,0,.852f);
        lever.LocalRotation=Turn(0,-29*Ease(opening,0,.38f),0);
        ShowShell(leftShell,1,Clip1>=2,Clip1==1,feed,hinge,seat);
        ShowShell(rightShell,-1,Clip1>=1,Clip1==0,feed,hinge,seat);
        float free=IsReloading?Ease(clock,.256f,.587f):tilt;
        var rest=pivot+hinge*(SupportWrist-pivot);
        var palm=seat+hinge*feed+new Vector3(-1.69f,Clip1==0?3.49f:4.76f,-1.62f);
        palm=Mix(palm,new Vector3(-1,8.52f,-1.83f),Ease(cycle,.829f,1));
        var wrist=Mix(rest,palm,free)+new Vector3(0,3,-2)*(4*free*(1-free));
        Arm(true,wrist,Rotation.Slerp(hinge*Turn(0,-49,5),Turn(4,-57,26),free),free*.52f,free*.52f);
        Arm(false,new Vector3(-8.43f,-1.67f,-3.04f),Turn(-4,-3,92),0,0);
    }
}
