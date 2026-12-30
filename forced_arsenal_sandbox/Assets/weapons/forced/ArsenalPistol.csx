public class ArsenalPistol : ArsenalRifle
{
    public override int ModeCount => 1;
    public override bool ManualRack => false;
    public override Vector3 HipPosition => new Vector3(14.55f,-4.06f,-2.94f);
    public override float HipPitch => -1.65f;
    public override float HipYaw => 1.4f;
    public override float SightHeight => 1.683f;
    public override float KickScale => .91f;
    public override Vector3 SupportWrist => new Vector3(-8.57f,-.21f,-5.52f);

    private GameObject slide, sights, magazine;
    private Transform previous;
    private bool pending;
    private bool locked;

    public override void BindAction(GameObject gun)
    {
        slide=gun.Children.First(c=>c.Name=="Slide");
        sights=gun.Children.First(c=>c.Name=="Sights");
        magazine=gun.Children.First(c=>c.Name=="Magazine");
        pending=false;
    }

    protected override void OnReloadStarted()
    {
        locked=Clip1<=0;
        pending=false;
        base.OnReloadStarted();
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        float free=Ease(t,.29f,.39f)-Ease(t,.42f,.53f);
        var shift=new Vector3(-1.43f,0,-5.15f)*loose+new Vector3(1.7f,3.8f,-8)*free;
        var pivot=new Vector3(-5.16f,0,-5.4f);
        var rotation=Turn(14*free,-25*free,-12*free);
        return new Transform(shift+pivot-rotation*pivot,rotation);
    }

    protected virtual float SlideTravel(float t,bool empty)
    {
        float travel=Ease(TimeSinceShoot,0,.033f);
        if(empty && t>0) travel=1-Ease(t,.71f,.79f);
        else if(Clip1>0) travel*=1-Ease(TimeSinceShoot,.037f,.107f);
        return travel;
    }

    protected virtual Vector3 MagazineWrist => new Vector3(-6.77f,1.94f,-6.52f);

    protected void LowerForReload(GameObject gun,float t)
    {
        if(t<=0 || t>=1) return;

        // Hide the exchange below the frame, including the shared rifle reload pose.
        float lower=Ease(t,0,.165f)-Ease(t,.765f,.966f);
        float settle=Ease(t,.92f,.965f)-Ease(t,.965f,1);
        gun.LocalPosition=Mix(gun.LocalPosition,new Vector3(11,-5,-12),lower)
            +new Vector3(0,0,.17f*settle);
        gun.LocalRotation=Rotation.Slerp(gun.LocalRotation,Turn(24,7,18),lower)*Turn(-.8f*settle,0,0);
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        LowerForReload(gun,t);
        // Keep both hands on the grip until the pistol has cleared the frame.
        hand*=Ease(t,.115f,.18f)-Ease(t,.70f,.77f);

        float travel=SlideTravel(t,locked);
        slide.LocalPosition=new Vector3(-1.52f*travel,0,0);
        sights.LocalPosition=slide.LocalPosition;

        var pose=MagazinePose(t,loose,outMag);
        var shown=IsReloading && pending?previous:pose;
        magazine.LocalPosition=shown.Position;
        magazine.LocalRotation=shown.Rotation;
        previous=pose;
        pending=IsReloading;

        var grasp=pose.Position+pose.Rotation*MagazineWrist;
        var wrist=Mix(SupportWrist,grasp,hand)+new Vector3(.7f,1.45f,-.5f)*(4*hand*(1-hand));
        var palm=Rotation.Slerp(Turn(-7,18,40),pose.Rotation*Turn(-21,-6,91),hand);
        PoseGrip(wrist,palm,hand);
    }

    protected void PoseGrip(Vector3 wrist,Rotation palm,float hand)
    {
        // A low support palm cups the firing hand. Open it before reaching for the magazine.
        Forearm(true,wrist,palm,hand);
        float release=Ease(hand,0,.68f);
        float spread=4*hand*(1-hand);
        var local=Turn(-7,18,40).Inverse;
        var delta=palm*local;
        SupportFinger("thumb",wrist,delta,release,spread,new Vector3(.49f,.59f,1.31f),
            Turn(-38,30,102),Turn(-23,10,112),Turn(-7,-17,120),1.87f,1.43f);
        SupportFinger("index",wrist,delta,release,spread,new Vector3(3.21f,1.83f,1.29f),
            Turn(-25,-20,69),Turn(-33,-68,94),Turn(-29,-95,108),1.71f,1.15f);
        SupportFinger("middle",wrist,delta,release,spread,new Vector3(3.51f,1.34f,.43f),
            Turn(-34,-30,61),Turn(-42,-93,102),Turn(-24,-138,128),2.13f,1.3f);
        SupportFinger("ring",wrist,delta,release,spread,new Vector3(3.56f,.39f,.03f),
            Turn(-35,-32,48),Turn(-48,-118,112),Turn(-23,-160,138),1.85f,1.19f);
        SupportFinger("pinky",wrist,delta,release,spread,new Vector3(3.34f,-.68f,-.07f),
            Turn(-53,-53,58),Turn(-53,-130,122),Turn(-22,-168,147),1.49f,.88f);
        FiringHand(false);
    }

    private void SupportFinger(string finger,Vector3 wrist,Rotation delta,float release,float spread,
        Vector3 offset,Rotation a,Rotation b,Rotation c,float first,float second)
    {
        if(finger=="thumb")
        {
            a=Rotation.Slerp(a,Turn(-28,-26,107),release);
            b=Rotation.Slerp(b,Turn(-13,-49,112),release);
            c=Rotation.Slerp(c,Turn(0,-67,116),release);
        }
        else
        {
            a=Rotation.Slerp(a,Turn(-9,-12+20*spread,60),release);
            b=Rotation.Slerp(b,Turn(-4,-76+53*spread,83),release);
            c=Rotation.Slerp(c,Turn(3,-135+87*spread,100),release);
        }
        Finger(finger+"_0_L",finger+"_1_L",finger+"_2_L",wrist+delta*offset,
            delta*a,delta*b,delta*c,first,second);
    }

    protected void Finger(string root,string middle,string tip,Vector3 p,Rotation a,Rotation b,Rotation c,float first,float second)
    {
        Bone("finger_"+root,p,a);
        p+=a.Forward*first;
        Bone("finger_"+middle,p,b);
        Bone("finger_"+tip,p+b.Forward*second,c);
    }

    protected virtual Vector3 PistolWrist => new Vector3(-8.58f,-1.39f,-3.37f);

    protected void FiringHand(bool revolver)
    {
        var wrist=revolver?new Vector3(-9.01f,-1.32f,-3.99f):PistolWrist;
        Forearm(false,wrist,revolver?Turn(-16,-6,79):Turn(-8,-2,81),0);
        Finger("thumb_0_R","thumb_1_R","thumb_2_R",wrist+new Vector3(.64f,.96f,.99f),
            Turn(-24,36,-31),Turn(-7,20,-28),Turn(22,3,-32),1.87f,1.43f);
        Finger("index_0_R","index_1_R","index_2_R",wrist+new Vector3(3.49f,-.05f,revolver?2.12f:1.82f),
            Turn(-2,6,74),Turn(3,27,73),Turn(12,66,79),1.71f,1.15f);
        GripFinger("middle",revolver?-3.96f:-2.96f,revolver?-3.16f:-2.94f,2.12f);
        GripFinger("ring",revolver?-4.27f:-3.24f,revolver?-4.01f:-3.81f,1.84f);
        GripFinger("pinky",revolver?-4.45f:-3.52f,revolver?-4.84f:-4.65f,1.5f);
    }

    protected virtual void GripFinger(string finger,float x,float z,float length)
    {
        var bend=new Vector3(x,-.61f,z);
        var start=bend-new Vector3(MathF.Sqrt(length*length-1.11f),1,.33f);
        Finger(finger+"_0_R",finger+"_1_R",finger+"_2_R",start,
            Contact(Turn(9,43,86),bend-start,1),Turn(4,98,93),Turn(-5,157,98),length,1.18f);
    }
}
