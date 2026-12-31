[Title("AWP")]
public sealed class ForcedAwp : ArsenalRifle
{
    [Property] public SoundEvent CycleSound { get; set; }
    public override int ModeCount => 1;
    public override bool ManualRack => false;
    public override float SightHeight => 3.55f;
    public override float KickScale => 1.65f;
    public override Vector3 SupportWrist => new Vector3(6.6f,2.52f,-2.43f);

    private GameObject handle, scopedModel;
    private CameraComponent scopedCamera;
    private SniperScopeEffect scope;
    private bool cycling, playBolt;
    private const float CycleTime = 1.04f;

    protected override bool WantsPrimaryAttack() => Input.Pressed("attack1");
    public override bool CanReload() => (!cycling || TimeSinceShoot>=CycleTime) && base.CanReload();

    public override void PrimaryAttack()
    {
        base.PrimaryAttack();
        cycling=playBolt=true;
    }

    protected override void OnControl()
    {
        base.OnControl();
        if(cycling && TimeSinceShoot>=CycleTime) cycling=false;
        if(cycling) IsAiming=false;
        bool through=IsAiming && AimBlend>.88f && HasOwner && Owner.Controller.IsValid()
            && !Owner.Controller.ThirdPerson && CameraViewSystem.Get(Scene)?.ActiveCamera.IsValid()!=true
            && Scene.Camera.IsValid() && ViewModel.IsValid();
        if(!through || scopedModel!=ViewModel || scopedCamera!=Scene.Camera)
            ClearScope();
        if(through && !scope.IsValid())
        {
            scopedCamera=Scene.Camera;
            scopedModel=ViewModel;
            scopedModel.Tags.Add("awp_scoped");
            scopedCamera.RenderExcludeTags.Add("awp_scoped");
            scope=scopedCamera.Components.Create<SniperScopeEffect>();
            scope.Flags|=ComponentFlags.NotNetworked;
        }
    }

    private void ClearScope()
    {
        if(scope.IsValid()) scope.Destroy();
        if(scopedCamera.IsValid()) scopedCamera.RenderExcludeTags.Remove("awp_scoped");
        if(scopedModel.IsValid()) scopedModel.Tags.Remove("awp_scoped");
        scopedCamera=null;
        scopedModel=null;
        scope=null;
    }

    protected override void OnHolstered()
    {
        ClearScope();
        base.OnHolstered();
    }

    protected override void OnDisabled()
    {
        ClearScope();
        base.OnDisabled();
    }

    public override void BindAction(GameObject gun)
    {
        base.BindAction(gun);
        handle=gun.Children.First(x=>x.Name.Contains("Bolt carrier"));
    }

    public override Transform MagazinePose(float t,float loose,float outMag)
    {
        var pos=new Vector3(1,0,-1-3.45f*loose)+new Vector3(-2,4,-10)*outMag;
        return new Transform(pos,Turn(7*outMag,-32*outMag,-12*outMag));
    }

    public override void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        float shot=cycling ? (float)TimeSinceShoot : CycleTime;
        if(playBolt && shot>=.24f)
        {
            if(shot<.65f && CycleSound!=null) GameObject.PlaySound(CycleSound);
            playBolt=false;
        }
        float grip=Ease(shot,.10f,.29f)-Ease(shot,.85f,CycleTime);
        float lift=Ease(shot,.27f,.4f)-Ease(shot,.74f,.87f);
        float pull=Ease(shot,.4f,.55f)-Ease(shot,.61f,.74f);
        base.PoseAction(gun,t,loose,outMag,hand,0,0,0);
        handle.LocalPosition=new Vector3(-3-2.85f*pull,0,.66f);
        handle.LocalRotation=Turn(0,0,48*(1-lift));
        if(grip<=0) return;
        var knob=handle.LocalPosition+handle.LocalRotation*new Vector3(-1.74f,-2.35f,0);
        var wrist=Mix(new Vector3(-8.28f,-1.65f,-3.08f),knob+new Vector3(-3.48f,-1.45f,-.58f),grip);
        wrist+=new Vector3(0,-1.6f,0)*(4*grip*(1-grip));
        Arm(false,wrist,Rotation.Slerp(Turn(-3,-3,92),Turn(-5,9,72),grip),4*grip*(1-grip),grip);
    }
}

