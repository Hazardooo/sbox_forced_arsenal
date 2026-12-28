using System;

public sealed partial class AkRange
{
    GameObject body, cuff, band;
    SkinnedModelRenderer person;
    readonly Color glove=new(.16f,.17f,.16f), fabric=new(.25f,.29f,.24f);
    void BuildView()
    {
        optic=Node("Holographic sight",Rifle,new(1,0,1.56f));
        Box(optic,new(-1,0,.26f),new(4.5f,1.95f,.56f),dark);
        Box(optic,new(-1,0,.6f),new(3.2f,1.75f,.2f),glove);
        foreach(int s in new[]{-1,1})
        {
            Box(optic,new(-.65f,s*1.03f,1.79f),new(1.58f,.21f,2.38f),dark);
            Box(optic,new(-.65f,s*.895f,2.9f),new(1.6f,.25f,.48f),dark).LocalRotation=Rotation.FromRoll(s*42);
            Box(optic,new(-1.49f,s*1.03f,1.15f),new(.12f,.15f,.17f),concrete);
            Box(optic,new(-3.29f,s*.38f,.34f),new(.13f,.46f,.28f),glove);
        }
        Box(optic,new(-.65f,0,3.06f),new(1.6f,1.7f,.22f),dark);
        Box(optic,new(-1.47f,0,3.06f),new(.06f,.46f,.06f),amber);
        support=Node("Support hand",Rifle,new(7,0,0));
        Box(support,new(0,1.05f,-.79f),new(3.3f,1.16f,1.95f),glove);
        for(int i=0;i<4;i++)
        {
            float x=i*.77f-1.11f;
            Box(support,new(x,.13f,-1.34f),new(.69f,2.35f,.7f),glove);
            Box(support,new(x,-.97f,-.72f),new(.69f,.64f,1.58f-.08f*i),glove).LocalRotation=Rotation.FromRoll(-9);
        }
        Box(support,new(.46f,1.04f,.28f),new(2.9f,.82f,.9f),glove).LocalRotation=Rotation.FromPitch(-10);
        leftArm=Box(range,Vector3.Zero,new(1,1,1),fabric);
        cuff=Box(range,Vector3.Zero,new(1,1,1),glove);
        band=Box(range,Vector3.Zero,new(1,1,1),new(.095f,.12f,.135f));
        rightArm=Box(range,Vector3.Zero,new(1,1,1),glove);
        flash=Node("Flash",Rifle,new(18,0,0));
        for(int i=0;i<5;i++)
        {
            var a=Rotation.FromRoll(i*72);
            Box(flash,new Vector3(1.65f,0,0)+a.Up*.52f,new(3.6f,.23f,.43f),new(5,2,.3f)).LocalRotation=a*Rotation.FromPitch(-19);
        }
        body=Node("Shooter",range,Vector3.Zero);
        person=body.Components.Create<SkinnedModelRenderer>();
        person.Model=Model.Load("models/citizen_human/human.vmdl");
        var outfit=new ClothingContainer();
        foreach(var item in new[]{"jacket/hoodie/hoodie_black","trousers/cargopants/cargo_pants_army","shoes/boots/army_boots","hat/beanie/beanie"})
        {
            var cloth=ResourceLibrary.Get<Clothing>("models/citizen_clothes/"+item+".clothing");
            if(cloth!=null) outfit.Add(cloth);
        }
        outfit.Apply(person);
        body.Enabled=false;
    }

    void Arm(GameObject arm,Vector3 a,Vector3 b,float width)
    {
        arm.WorldPosition=(a+b)*.5f;
        arm.WorldRotation=Rotation.LookAt(b-a);
        arm.WorldScale=new Vector3(a.Distance(b)+.5f,width,width)/50;
    }

    void UpdatePose()
    {
        var t=duration-reload;
        var load=reload>0?Ramp(t,0,.34f)*Ramp(reload,0,.34f):0;
        var swap=reload>0?Ramp(t,.4f,.91f)*(1-Ramp(t,1.04f,1.49f)):0;
        var grab=reload>0?Ramp(t,0,.35f)*(1-Ramp(t,1.52f,1.87f)):0;
        var mount=MathF.Sin(attach/.52f*MathF.PI);
        float outOfView=1-deploy;
        var down=Math.Max(lower,sprint);
        var sway=(1-Aim)*movement*(1+.85f*sprint);
        var pos=Mix(new(15,-5.45f,-5.5f),new(13.5f,0,Holo?-3.38f:-2.02f),Aim);
        pos+=new Vector3(-1.3f*kick,MathF.Sin(stride)*.36f*sway,.31f*MathF.Cos(2*stride)*sway+.05f*MathF.Sin(Time.Now*2)*(1-Aim));
        pos+=new Vector3(-2,1.25f,1.55f)*load + new Vector3(-1,0,-1.5f)*mount;
        pos+=new Vector3(-2,1,-1.2f)*down + new Vector3(-4,0,-15)*outOfView;
        float px=-6*(1-Aim)-kick*(3-2*Aim)+down*29+outOfView*48-load*11+mount*12;
        float py=6*(1-Aim)+down*31+load*13;
        float roll=down*23-load*34+mount*35;
        var rot=Rotation.From(new Angles(px,py,roll));
        body.Enabled=Third;
        stock.Enabled=Third;
        cuff.Enabled=band.Enabled=leftArm.Enabled=rightArm.Enabled=support.Enabled=!Third && deploy>.02f;
        optic.Enabled=Holo;
        flash.Enabled=flashTime>0;
        if(!Third)
        {
            Rifle.WorldPosition=eye+view*pos;
            Rifle.WorldRotation=view*rot;
        }
        else
        {
            body.WorldPosition=eye-Vector3.Up*64;
            body.WorldRotation=Rotation.FromYaw(yaw);
            person.Set("holdtype",Equipped?2:0);
            person.Set("aim_body_weight",1f);
            person.Set("aim_body",Rotation.FromPitch(pitch+px)*Vector3.Forward*100);
            person.Set("aim_head",Rotation.FromPitch(pitch)*Vector3.Forward*100);
            person.Set("move_speed",movement*(128+sprint*100));
            person.Set("move_groundspeed",movement*(128+sprint*100));
            person.Set("b_grounded",true);
            Rifle.WorldRotation=view*Rotation.From(new Angles(px+6*(1-Aim),0,roll));
            Rifle.WorldPosition=eye+view.Right*6-Vector3.Up*12+Rifle.WorldRotation.Forward*12;
        }
        if(Third && person.TryGetBoneTransform("hold_R",out var hand))
        {
            Rifle.WorldRotation=hand.Rotation*Rotation.From(new Angles(-kick*3-load*10,0,-load*30));
            Rifle.WorldPosition=hand.Position+Rifle.WorldRotation*new Vector3(4.4f,0,2.4f);
        }
        Rifle.Enabled=deploy>.02f;
        magazine.LocalPosition=new Vector3(1,0,-1)+new Vector3(-3.2f,2,-14)*swap;
        magazine.LocalRotation=Rotation.FromPitch(27*swap);
        var rack=empty && reload>0 ? Ramp(t,1.83f,2.07f)*(1-Ramp(t,2.07f,2.15f)):0;
        bolt.LocalPosition=new Vector3(1-2.7f*Math.Max(kick,rack),0,1);
        support.LocalPosition=Mix(new(7,0,0),magazine.LocalPosition+new Vector3(1.1f,0,-2.35f),grab);
        support.LocalRotation=Rotation.FromPitch(78*grab);
        if(!Third)
        {
            var elbow=eye+view*new Vector3(1,9,-16);
            var wrist=support.WorldPosition+Rifle.WorldRotation*new Vector3(0,1,-1.6f);
            Arm(leftArm,elbow,Mix(elbow,wrist,.85f),3.05f);
            Arm(cuff,Mix(elbow,wrist,.82f),wrist,2.48f);
            Arm(band,Mix(elbow,wrist,.79f),Mix(elbow,wrist,.83f),3.16f);
            Arm(rightArm,eye+view*new Vector3(1,-8,-14),Rifle.WorldPosition+Rifle.WorldRotation*new Vector3(-4.9f,-.4f,-3.3f),2.88f);
        }
    }
}
