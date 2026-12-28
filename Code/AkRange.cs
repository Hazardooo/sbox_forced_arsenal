using System;

public sealed partial class AkRange : Component
{
    [Property] public GameObject Rifle { get; set; }
    public int Ammo { get; private set; } = 30;
    public int Reserve { get; private set; } = 120;
    public bool Auto { get; private set; } = true;
    public bool Holo { get; private set; }
    public bool Equipped { get; private set; } = true;
    public bool Third { get; private set; }
    public float Aim { get; private set; }
    public int Score { get; private set; }

    CameraComponent cam;
    GameObject magazine, bolt, optic, flash, support, leftArm, rightArm, stock;
    Vector3 eye = new(0,0,64);
    Rotation view;
    float pitch, yaw, recoil, sideways, kick, stride, sprint, movement, deploy;
    float reload, duration, next, attach, hitTime, flashTime, modeTime;
    bool low, changed, empty, help = true, lethal;
    float lower;
    readonly Random rng = new();
    float Noise() => (float)rng.NextDouble() * 2 - 1;
    static float Damp(float from, float to, float rate) => from + (to-from)*(1-MathF.Exp(-rate*Time.Delta));
    static float Smooth(float x) { x = Math.Clamp(x,0,1); return x*x*(3-2*x); }
    static float Ramp(float t,float a,float b) => Smooth((t-a)/(b-a));
    static Vector3 Mix(Vector3 a,Vector3 b,float t) => a+(b-a)*t;

    protected override void OnStart()
    {
        cam = GetComponent<CameraComponent>();
        cam.ZNear = .15f;
        cam.BackgroundColor = new Color(.62f,.72f,.8f);
        foreach (var m in Rifle.GetComponentsInChildren<MeshComponent>())
            m.Collision = MeshComponent.CollisionType.None;
        magazine = Rifle.Children.First(c=>c.Name.StartsWith("09"));
        bolt = Rifle.Children.First(c=>c.Name.StartsWith("03"));
        stock = Rifle.Children.First(c=>c.Name.StartsWith("01"));
        BuildRange();
        BuildView();
        BuildAudio();
    }

    protected override void OnUpdate()
    {
        float dt = Time.Delta;
        next = Math.Max(0,next-dt);
        hitTime -= dt; modeTime -= dt; flashTime -= dt;
        kick = Damp(kick,0,17);
        recoil = Damp(recoil,0,6);
        sideways = Damp(sideways,0,8);
        var look = Input.AnalogLook;
        float sensitivity = 1 - .38f*Aim;
        pitch = Math.Clamp(pitch+look.pitch*sensitivity,-78,78);
        yaw += look.yaw*sensitivity;
        view = Rotation.From(new Angles(pitch-recoil,yaw+sideways,0));
        if (Input.Keyboard.Pressed("h")) help = !help;
        if (Input.Pressed("View")) Third = !Third;
        if (Input.Pressed("Slot1") || Input.Keyboard.Pressed("x"))
        {
            Equipped = !Equipped;
            reload = attach = 0;
            low = false;
            Click();
        }
        bool ready = Equipped && deploy>.98f && reload<=0 && attach<=0;
        if (ready && Input.Keyboard.Pressed("b")) { Auto=!Auto; Click(); modeTime=.6f; }
        if (ready && Input.Pressed("Walk")) low=!low;
        if (ready && Input.Keyboard.Pressed("t")) { attach=.52f; changed=false; Click(); }
        if (ready && Input.Pressed("Reload") && Ammo<30 && Reserve>0)
        {
            empty=Ammo==0;
            duration=empty?2.45f:1.98f;
            reload=duration; changed=false; low=false;
        }
        if (Input.Pressed("Flashlight") && reload<=0) { Reserve=120; Click(); }
        if (attach>0)
        {
            attach = Math.Max(0,attach-dt);
            if (!changed && attach<.26f) { Holo=!Holo; changed=true; Click(); }
        }
        if (reload>0)
        {
            var prev=reload;
            reload=Math.Max(0,reload-dt);
            if (prev>duration-.42f && reload<=duration-.42f) Click();
            if (!changed && reload<=duration-1.48f)
            {
                int add=Math.Min(Reserve,30-Ammo);
                Reserve-=add; Ammo+=add;
                changed=true; Click();
            }
            if (empty && prev>.34f && reload<=.34f) Click();
        }

        var move=Input.AnalogMove.WithZ(0);
        if (move.Length>1) move=move.Normal;
        bool running=Input.Down("Run") && move.x>.1f && reload<=0 && !Input.Down("Attack2");
        sprint=Damp(sprint,running?1:0,11);
        lower=Damp(lower,low?1:0,12);
        deploy=Damp(deploy,Equipped?1:0,12);
        var delta=Rotation.FromYaw(yaw)*move*((running?230:Input.Down("Attack2")?72:128)*Math.Min(.08f,dt));
        var old=eye;
        // Slide along solid faces on a level range.
        for(int i=0;i<2 && delta.Length>.001f;i++)
        {
            var center=eye-Vector3.Up*29;
            var tr=Scene.Trace.Box(new Vector3(30,30,68),center,center+delta).IgnoreGameObjectHierarchy(Rifle).Run();
            if(!tr.Hit){eye+=delta;break;}
            if(tr.StartedSolid) break;
            eye+=delta.Normal*Math.Max(0,tr.Distance-.04f);
            delta=(delta-tr.Normal*Vector3.Dot(delta,tr.Normal))*(1-tr.Fraction);
        }
        float travel=eye.Distance(old);
        movement=Damp(movement,travel>.01f?1:0,12);
        stride+=travel*.073f;
        bool handling=reload>0 || attach>0 || !Equipped || deploy<.98f || low || running || sprint>.18f || lower>.18f;
        Aim=Damp(Aim,Input.Down("Attack2") && !handling ? 1:0,16);
        cam.FieldOfView=Third?82-18*Aim:86-24*Aim+4*sprint;
        cam.WorldRotation=view;
        cam.WorldPosition=eye;
        if(Third)
        {
            var dest=eye-view.Forward*100+view.Right*23+Vector3.Up*10;
            var tr=Scene.Trace.Ray(eye,dest).Radius(5).IgnoreGameObjectHierarchy(Rifle).Run();
            cam.WorldPosition=tr.Hit?tr.EndPosition:dest;
            // Project the same aim point the bullet trace will use, even for near targets.
            var aimTrace=Scene.Trace.Ray(eye,eye+view.Forward*3500).IgnoreGameObjectHierarchy(Rifle).Run();
            cam.WorldRotation=Rotation.LookAt(aimTrace.EndPosition-cam.WorldPosition);
        }
        if(!handling && next<=0 && (Auto?Input.Down("Attack1"):Input.Pressed("Attack1")))
        {
            if(Ammo>0) Fire();
            else if(Input.Pressed("Attack1")) { Click(); }
        }
        UpdatePose();
        UpdateRange(dt);
        DrawHud();
    }

    void Fire()
    {
        next=.1f;
        Ammo--;
        var spread=(.009f+.012f*movement)*(1-.91f*Aim);
        var dir=(view.Forward+spread*(view.Right*Noise()+view.Up*Noise())).Normal;
        var tr=Scene.Trace.Ray(eye,eye+dir*3500).IgnoreGameObjectHierarchy(Rifle).Run();
        if(tr.Hit) Impact(tr);
        recoil+=1.24f-.35f*Aim;
        sideways+=Noise()*.64f;
        kick=1; flashTime=.043f;
        Sound.PlayFile(shot);
        Eject();
    }
}
