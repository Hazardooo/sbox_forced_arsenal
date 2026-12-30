public class ArsenalRifle : IronSightsWeapon
{
    [Sync] public int FireMode { get; set; }
    public virtual int ModeCount => 2;
    public virtual bool ChangingModeAllowed => true;
    private ArsenalMount mount;
    private float inspection;
    public override bool WantsHideHud => mount.IsValid() && mount.Inspecting;
    private Vector3 pendingMag;
    private Rotation pendingRotation;
    private bool pendingPose;
    private GameObject shadow, shadowTarget;

    public void ClearShadow()
    {
        if(shadow.IsValid()) shadow.Destroy();
        shadow=null;
        shadowTarget=null;
    }

    protected override void OnDisabled()
    {
        ClearShadow();
        base.OnDisabled();
    }

    // The local camera excludes the viewer hierarchy from the shadow pass.
    // Share existing meshes and follow the actual hold bone, not the camera.
    public void UpdateShadow()
    {
        if(!ViewModel.IsValid() || !ViewModel.Active || !WorldModel.IsValid() ||
            !WorldModel.Active || !WorldModel.Tags.Has("viewer"))
        {
            if(shadow.IsValid()) ClearShadow();
            return;
        }
        if(!shadow.IsValid() || shadowTarget!=WorldModel)
        {
            ClearShadow();
            shadowTarget=WorldModel;
            shadow=new GameObject(true,DisplayName+" local shadow");
            shadow.Flags|=GameObjectFlags.NotNetworked|GameObjectFlags.NotSaved;
            shadow.WorldTransform=WorldModel.WorldTransform;
            foreach(var part in WorldModel.GetComponentsInChildren<MeshComponent>())
                AddShadowPart(part.Model,part.WorldTransform);
            if(this is ArsenalPistol)
                foreach(var part in WorldModel.GetComponentsInChildren<ModelRenderer>())
                    AddShadowPart(part.Model,part.WorldTransform);
        }
        shadow.WorldTransform=WorldModel.WorldTransform;
    }

    private void AddShadowPart(Model model,Transform transform)
    {
        if(model==null) return;
        var obj=new GameObject(true,"Silhouette");
        obj.Flags|=GameObjectFlags.NotNetworked|GameObjectFlags.NotSaved;
        obj.Parent=shadow;
        obj.WorldTransform=transform;
        var renderer=obj.Components.Create<ModelRenderer>();
        renderer.Model=model;
        renderer.RenderType=ModelRenderer.ShadowRenderType.ShadowsOnly;
    }

    private GameObject rifle, magazine, bolt;
    private SkinnedModelRenderer arms;
    private TimeSince drawClock, reloadClock;
    private bool emptyReload;
    private float phase, sprint, walk;

    public virtual Vector3 HipPosition => new Vector3(13.9f,-4.65f,-4.2f);
    public virtual float HipPitch => -5;
    public virtual float HipYaw => 1.8f;
    public virtual float SightHeight => 2.02f;
    public virtual float KickScale => 1;
    public virtual bool ManualRack => true;
    public virtual Vector3 SupportWrist => new Vector3(4.87f,2.25f,-2.16f);
    public virtual Transform MagazinePose(float t,float loose,float outMag) => new Transform(new Vector3(1,0,-1),Rotation.Identity);

    protected override void OnControl()
    {
        if(mount.IsValid() && mount.Inspecting) { IsAiming=false; return; }
        if (ModeCount>1 && ChangingModeAllowed && !IsReloading && !IsAiming && Input.Keyboard.Pressed("b"))
            FireMode=(FireMode+1)%ModeCount;
        PrimaryAutomatic=ModeCount>1 && FireMode==0;
        AimOffset=Vector3.Zero;
        base.OnControl();
    }

    protected override void OnHolstered()
    {
        inspection=0;
        ClearShadow();
        base.OnHolstered();
        sprint=walk=0;
    }

    protected override void OnPreRender()
    {
        base.OnPreRender();
        UpdateShadow();
        if(!ViewModel.IsValid() || !ViewModel.Active) return;
        var model=ViewModel.GetComponent<BaseWeaponModel>();
        if(!model.IsValid() || !model.MuzzleGameObject.IsValid()) return;
        var gun=model.MuzzleGameObject.Parent;
        if(!gun.IsValid()) return;
        if(gun!=rifle)
        {
            rifle=gun;
            mount=GetComponent<ArsenalMount>();
            inspection=0;
            pendingPose=false;
            arms=model.Renderer;
            drawClock=0;
            BindAction(gun);
        }
        // Skinning consumes bone overrides on the following animation tick.
        // Carry the entire skeleton with the receiver, including during recoil.
        if(arms.GameObject.Parent!=gun)
        {
            arms.GameObject.Parent=gun;
            arms.GameObject.LocalPosition=Vector3.Zero;
            arms.GameObject.LocalRotation=Rotation.Identity;
            arms.GameObject.LocalScale=Vector3.One;
        }
        Animate();
    }

    public virtual void BindAction(GameObject gun)
    {
        magazine=gun.Children.First(c=>c.Name.Contains("Magazine"));
        bolt=gun.Children.First(c=>c.Name.Contains("Bolt carrier"));
    }

    public float Ease(float t,float a,float b)
    {
        float v=Math.Clamp((t-a)/(b-a),0f,1f);
        return v*v*(3-2*v);
    }

    public Vector3 Mix(Vector3 a,Vector3 b,float t) => a+(b-a)*t;
    public Rotation Turn(float pitch,float yaw,float roll) => Rotation.From(new Angles(pitch,yaw,roll));

    protected override void OnReloadStarted()
    {
        pendingPose=false;
        emptyReload=ManualRack && Clip1<=0;
        reloadClock=0;
        base.OnReloadStarted();
    }

    // Pose the receiver, both wrists and the magazine in a common receiver space.
    protected virtual Vector3 AimPosition(float height) => new Vector3(11.9f,0,-height);
    protected virtual Rotation InspectRotation() => Turn(-14,49,6);
    protected virtual Vector3 InspectPosition() => new Vector3(14.4f,-2.5f,-2.65f);

    public void Animate()
    {
        float dt=Time.Delta;
        float aim=AimBlend;
        float speed=Math.Clamp(Input.AnalogMove.Length,0f,1f);
        float run=Input.Down("Run") && !IsAiming && !IsReloading ? speed:0;
        sprint+=(run-sprint)*(1-MathF.Exp(-dt*10));
        phase+=dt*(8+5*sprint)*speed;
        float drop=1-Ease(drawClock,0,.37f);
        float down=this is ArsenalPistol ? sprint*Ease(TimeSinceShoot,.55f,.80f) : sprint;
        float t=IsReloading && !IncrementalReloading?Math.Clamp(reloadClock/ReloadTime,0f,1f):0;
        float pose=Ease(t,0,.18f)*(1-Ease(t,emptyReload?.84f:.76f,1));
        float pull=Ease(t,.181f,.29f);
        float insert=Ease(t,.53f,.655f);
        float loose=pull-insert;
        float outMag=Ease(t,.24f,.395f)-Ease(t,.412f,.565f);
        float hand=Ease(t,.028f,.18f)-Ease(t,.637f,.743f);
        float rack=emptyReload?Ease(t,.797f,.854f)-Ease(t,.858f,.897f):0;
        float reach=emptyReload?Ease(t,.72f,.794f)-Ease(t,.875f,.973f):0;
        float cant=emptyReload?Ease(t,.63f,.78f)-Ease(t,.87f,.996f):0;
        float kick=KickScale*(1-Ease(TimeSinceShoot,.014f,.132f))*Ease(TimeSinceShoot,0,.012f);
        walk+=(speed-walk)*(1-MathF.Exp(-dt*12));
        float sway=(1-aim)*(1-pose)*walk;
        float snap=Ease(t,.598f,.651f)-Ease(t,.651f,.73f);
        float height=SightHeight;
        var pos=Mix(HipPosition,AimPosition(height),aim);
        pos+=new Vector3(-1.3f*kick,MathF.Sin(phase)*.31f*sway,.25f*MathF.Cos(phase*2)*sway+.036f*MathF.Sin(Time.Now*2)*(1-aim));
        pos+=new Vector3(3.7f,.32f,3.1f)*pose+new Vector3(.35f,-.2f,.19f)*snap;
        pos+=new Vector3(1,1,-1.7f)*down+new Vector3(1,-2,-10)*drop;
        pos+=new Vector3(-.72f,.35f,-.6f)*outMag+new Vector3(-.62f,0,-.12f)*rack;
        var rot=Turn(HipPitch*(1-aim)-kick*(3-2*aim)+down*24+drop*32-3*pose+2*snap+3*outMag-1.6f*rack,
            HipYaw*(1-aim)+down*28+drop*17+10*pose-11*cant,down*19+19*pose+drop*28-43*cant);
        // Keep both wrists in receiver space for the whole inspection transition.
        bool inspecting=mount.IsValid() && mount.Inspecting;
        inspection=Math.Clamp(inspection+dt*(inspecting?4.8f:-6f),0f,1f);
        if(inspection>0)
        {
            float blend=Ease(inspection,0,1);
            pos=Mix(pos,InspectPosition(),blend);
            rot=Rotation.Slerp(rot,InspectRotation(),blend);
        }
        rifle.LocalPosition=pos;
        rifle.LocalRotation=rot;

        PoseAction(rifle,t,loose,outMag,hand,rack,reach,kick);
    }

    public virtual void PoseAction(GameObject gun,float t,float loose,float outMag,float hand,float rack,float reach,float kick)
    {
        var placement=MagazinePose(t,loose,outMag);
        var mag=placement.Position;
        var magRot=placement.Rotation;
        // Skinning applies the wrist pose on the next animation tick.
        // Present the matching local transform, skipping the queue on cancel.
        var gripPoint=new Vector3(-1.54f,1.84f,-5.01f);
        var gripRotation=Turn(-21,-6,91);
        bool showPrevious=IsReloading && pendingPose;
        magazine.LocalPosition=showPrevious?pendingMag:mag;
        magazine.LocalRotation=showPrevious?pendingRotation:magRot;
        pendingMag=mag;
        pendingRotation=magRot;
        pendingPose=IsReloading;
        bolt.LocalPosition=new Vector3(1-2.67f*Math.Max(kick,rack),0,1);

        var fore=SupportWrist;
        var grasp=mag+magRot*gripPoint;
        var wrist=Mix(fore,grasp,hand)+new Vector3(.25f,1.63f,-1.43f)*(4*hand*(1-hand));
        var palm=Rotation.Slerp(Turn(0,-49,5),magRot*gripRotation,hand);
        Arm(true,wrist,palm,4*hand*(1-hand),hand);
        var right=Mix(new Vector3(-8.28f,-1.65f,-3.08f),new Vector3(-3.68f-2.67f*rack,-3.99f,-.48f),reach);
        right+=new Vector3(0,-2.1f,0)*(4*reach*(1-reach));
        Arm(false,right,Rotation.Slerp(Turn(-3,-3,92),Turn(-4,6,82),reach),4*reach*(1-reach),reach);
    }

    public void Bone(string name,Vector3 p,Rotation q)
    {
        arms.TrySetBoneTransform(name,new Transform(p,q));
    }

    // Each knuckle follows the handguard contour, with room for the finger pad.
    public Rotation Contact(Rotation free,Vector3 direction,float weight)
    {
        var aligned=Rotation.FromToRotation(free.Forward,direction.Normal)*free;
        return Rotation.Slerp(free,aligned,weight);
    }

    public void Thumb(bool left,Vector3 wrist,Rotation palm,float contact,float release)
    {
        float side=left?1:-1;
        string suffix=left?"_L":"_R";
        var at=wrist+palm*new Vector3(.78f,1.04f,.77f*side);
        for(int i=0;i<3;i++)
        {
            var free=palm*Turn(-side*20,i==0?28:3,side*70);
            var direction=left
                ? (i==0?new Vector3(1.51f,-.71f,.72f):i==1?new Vector3(1.16f,-.36f,.68f):new Vector3(.87f,-.13f,.46f))
                : (i==0?new Vector3(1.05f,1.46f,-.35f):i==1?new Vector3(1.33f,.49f,-.18f):new Vector3(.97f,-.05f,-.12f));
            var q=Contact(free,direction,contact);
            if(left && release>0)
            {
                var around=i==0?new Vector3(-.27f,-1.62f,.84f):i==1?new Vector3(1.24f,-.53f,.25f):new Vector3(1,.14f,-.12f);
                q=Contact(q,palm*Turn(-21,-6,91).Inverse*around,Ease(release,.6f,1));
            }
            Bone("finger_thumb_"+i+suffix,at,q);
            at+=q.Forward*(i==0?1.87f:1.43f);
        }
    }

    protected void Forearm(bool left,Vector3 wrist,Rotation palm,float release)
    {
        var suffix=left?"_L":"_R";
        var shoulder=rifle.LocalRotation.Inverse*(new Vector3(-2,left?13f:-9f,left?-16f:-13f)-rifle.LocalPosition);
        var axis=(wrist-shoulder / rifle.LocalScale.x).Normal;
        // Follow the turning palm with the forearm during the magazine exchange.
        if(left) axis=Mix(axis,palm.Forward,.46f*Ease(release,0,1)).Normal;
        var elbow=wrist-axis*10.4f;
        var twist=Rotation.LookAt(axis,palm.Up);
        Bone("arm_upper"+suffix,elbow-axis*11,twist);
        Bone("arm_lower"+suffix,elbow,twist);
        for(int i=0;i<3;i++)
        {
            var p=Mix(elbow,wrist,i/3f);
            Bone("arm_lower"+suffix+"_twist"+i,p,twist);
            Bone("arm_lower"+suffix+"_twistctrl"+i,p,twist);
        }
        Bone("hand"+suffix,wrist,palm);
    }

    public void Arm(bool left,Vector3 wrist,Rotation palm,float open,float release)
    {
        Forearm(left,wrist,palm,release);
        var suffix=left?"_L":"_R";
        float side=left?1:-1;
        float contact=1-Ease(release,0,.36f);
        Thumb(left,wrist,palm,contact,release);
        for(int i=0;i<4;i++)
        {
            string finger=i==0?"index":i==1?"middle":i==2?"ring":"pinky";
            float curl=1-.53f*open;
            if(!left && i==0) curl*=.89f;
            float x=i<2?3.72f:i==2?3.44f:2.95f;
            float y=i==0?1.13f:i==1?.14f:i==2?-.84f:-1.6f;
            float z=i==0?0:i==1?-.18f:i==2?.04f:.4f;
            var at=wrist+palm*new Vector3(x,y,z*side);
            for(int j=0;j<3;j++)
            {
                float angle=j==0?45:j==1?105:161;
                var q=palm*Turn(-side*angle*curl,(1.5f-i)*3,0);
                if(left && contact>0)
                {
                    var dir=j==0 ? (i==0 ? new Vector3(1.02f,-1.52f,.99f) :
                        i==1 ? new Vector3(.96f,-1.02f,1.52f) :
                        i==2 ? new Vector3(.68f,-.52f,1.41f) : new Vector3(.55f,-.34f,1.26f))
                        : j==1 ? new Vector3(.45f,.08f,1f) : new Vector3(.36f,.19f,.85f);
                    q=Contact(q,dir,contact);
                }
                else if(!left && i==0 && contact>0)
                {
                    var dir=j==0?new Vector3(1.62f,.56f,0):j==1?new Vector3(.91f,.74f,-.05f):new Vector3(-.23f,.94f,0);
                    q=Contact(q,dir,contact);
                }
                if(left && release>.6f && i>=2)
                {
                    var dir=j==0?new Vector3(1.37f,-.89f,.18f):j==1?new Vector3(.05f,-1,.06f):new Vector3(-.84f,-.53f,-.18f);
                    q=Contact(q,palm*Turn(-21,-6,91).Inverse*dir,Ease(release,.6f,1));
                }
                Bone("finger_"+finger+"_"+j+suffix,at,q);
                float len=j==0?(i==1?2.12f:i==3?1.5f:1.75f):(i==3?.88f:1.18f);
                at+=q.Forward*len;
            }
        }
    }
}
