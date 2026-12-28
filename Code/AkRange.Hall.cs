using System;

public sealed partial class AkRange
{
    readonly Color amber=new(1,.51f,.12f), dark=new(.13f,.16f,.18f), concrete=new(.52f,.56f,.56f);
    Material white;
    GameObject range;
    class Plate
    {
        public GameObject Root;
        public float Down, Blink;
        public int Health=100;
        public ModelRenderer Face;
    }
    readonly List<Plate> plates=new();
    readonly Dictionary<GameObject,Plate> hits=new();
    readonly GameObject[] marks=new GameObject[24];
    readonly GameObject[] brass=new GameObject[10];
    readonly Vector3[] velocities=new Vector3[10];
    readonly float[] ages=new float[10];
    int markIndex, caseIndex;

    GameObject Node(string name,GameObject parent,Vector3 pos)
    {
        var obj=new GameObject(true,name);
        if(parent!=null) obj.Parent=parent;
        obj.LocalPosition=pos;
        obj.LocalRotation=Rotation.Identity;
        return obj;
    }
    GameObject Box(GameObject parent,Vector3 pos,Vector3 size,Color tint,bool solid=false,string name="Detail")
    {
        var obj=Node(name,parent,pos);
        obj.LocalScale=size/50;
        var r=obj.Components.Create<ModelRenderer>();
        r.Model=Model.Cube; r.MaterialOverride=white; r.Tint=tint;
        if(solid)
        {
            var c=obj.Components.Create<BoxCollider>();
            c.Static=true; c.Scale=new Vector3(50);
        }
        else r.RenderType=ModelRenderer.ShadowRenderType.Off;
        return obj;
    }

    void BuildRange()
    {
        white=Material.Load("materials/default/white.vmat");
        range=Node("Training hall",null,Vector3.Zero);
        Box(range,new(360,0,-6),new(1260,820,12),new(.32f,.36f,.37f),true,"Floor");
        Box(range,new(980,0,110),new(16,820,220),dark,true);
        Box(range,new(-255,0,110),new(16,820,220),concrete,true);
        foreach(int s in new[]{-1,1})
        {
            Box(range,new(360,402*s,110),new(1260,12,220),concrete,true);
            Box(range,new(360,395*s,60),new(1260,1,7),amber);
            for(int x=-215;x<980;x+=120)
                Box(range,new(x,391*s,110),new(10,10,220),dark,true);
        }
        // Open skylights alternate with steel roof beams.
        for(int x=-220;x<980;x+=120)
        {
            Box(range,new(x,0,211),new(10,808,16),dark);
            Box(range,new(x+36,0,222),new(64,808,4),new(.27f,.32f,.34f));
            foreach(int s in new[]{-1,1})
            {
                Box(range,new(x,208*s,201),new(8,201,4),dark);
                Box(range,new(x,208*s,198),new(5,192,2),new(3.2f,3.55f,3.7f));
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Box(range,new(360,318*s,182),new(1240,7,9),dark);
            Box(range,new(360,311*s,184),new(1240,3,3),amber);
        }
        for(int y=-380;y<400;y+=40)
            Box(range,new(969,y,110),new(6,37,220),new(.23f,.27f,.28f));
        for(int y=-300;y<=300;y+=120)
        {
            Box(range,new(962,y,148),new(6,70,44),dark);
            for(int i=-1;i<=1;i++)
                Box(range,new(958,y+i*12,147),new(2,7,24),amber).LocalRotation=Rotation.FromRoll(22);
        }
        Box(range,new(965,0,92),new(2,790,5),amber);
        for(int x=-200;x<=950;x+=100)
            Box(range,new(x,0,.03f),new(.55f,790,.04f),dark);
        for(int y=-350;y<400;y+=100)
            Box(range,new(360,y,.03f),new(1220,.55f,.04f),dark);
        for(int y=-300;y<=300;y+=120)
        {
            Box(range,new(415,y,.09f),new(990,1.8f,.08f),new(.9f,.83f,.66f));
            for(int x=20;x<930;x+=50)
                Box(range,new(x,y+5,.1f),new(1.3f,8,.1f),amber);
        }
        Box(range,new(60,0,.14f),new(4,720,.06f),amber);
        // Two offset concrete partitions leave a clear lane down the centre.
        foreach(int s in new[]{-1,1})
        {
            int x=s==1?112:158;
            Box(range,new(x,149*s,60),new(12,178,120),concrete,true,"Wall");
            Box(range,new(x-6.2f,149*s,35),new(.5f,177,70),new(.21f,.31f,.34f));
            Box(range,new(x-6.4f,149*s,70),new(.6f,177,3),amber);
            Box(range,new(x,61*s,60),new(13,3,121),dark);
            Box(range,new(x-6.5f,72*s,94),new(.6f,4,36),amber);
            for(int i=0;i<3;i++)
                Box(range,new(x-6.6f,(84+8*i)*s,90),new(1,4,15),dark).LocalRotation=Rotation.FromRoll(-20);
        }
        foreach(var pos in new Vector3[]{new(310,0,0),new(475,115,0),new(510,-126,0),new(710,258,0),new(820,-260,0),new(895,0,0)})
        {
            var p=new Plate{Root=Node("Steel target",range,pos)};
            plates.Add(p);
            Box(range,pos+Vector3.Up*2,new(22,32,4),dark,true);
            Box(p.Root,new(0,0,19),new(3,3,34),dark);
            var torso=Box(p.Root,new(0,0,48),new(3,23,31),new(.87f,.88f,.82f),true,"Torso");
            var head=Box(p.Root,new(0,0,69),new(3,12,12),amber,true,"Head");
            p.Face=torso.Components.Get<ModelRenderer>();
            hits.Add(torso,p); hits.Add(head,p);
            Box(p.Root,new(-1.6f,0,51),new(.4f,15,17),dark);
            Box(p.Root,new(-1.9f,0,51),new(.3f,7,8),amber);
            Box(p.Root,new(-1.6f,0,69),new(.4f,5,5),dark);
        }
        for(int i=0;i<marks.Length;i++)
        {
            marks[i]=Box(range,Vector3.Zero,new(.12f,1.15f,1.15f),new(.055f,.05f,.04f));
            marks[i].Enabled=false;
        }
        for(int i=0;i<brass.Length;i++)
        {
            brass[i]=Box(range,Vector3.Zero,new(1.45f,.34f,.34f),new(.84f,.58f,.24f));
            brass[i].Enabled=false;
        }
    }

    void Impact(SceneTraceResult hit)
    {
        if(hits.TryGetValue(hit.GameObject,out var p))
        {
            if(p.Down>0)return;
            p.Health-=hit.GameObject.Name=="Head"?100:38;
            lethal=p.Health<=0;
            if(lethal){p.Down=2.3f; Score++;}
            p.Blink=.13f; hitTime=.18f;
            Sound.PlayFile(ring);
        }
        else
        {
            var m=marks[markIndex++%marks.Length];
            m.Enabled=true;
            m.WorldPosition=hit.EndPosition+hit.Normal*.09f;
            m.WorldRotation=Rotation.LookAt(hit.Normal);
        }
    }

    void Eject()
    {
        int i=caseIndex++%brass.Length;
        var c=brass[i];
        c.Enabled=true; c.WorldPosition=Rifle.WorldPosition+Rifle.WorldRotation.Right*1.6f;
        velocities[i]=view.Right*86+Vector3.Up*(50+Noise()*21)-view.Forward*18;
        ages[i]=0;
    }

    void UpdateRange(float dt)
    {
        foreach(var p in plates)
        {
            if(p.Blink>0)
            {
                p.Blink-=dt;
                p.Face.Tint=p.Blink>0?amber:new Color(.87f,.88f,.82f);
            }
            if(p.Down<=0)continue;
            p.Down=Math.Max(0,p.Down-dt);
            float drop=Ramp(2.3f-p.Down,0,.26f)*Ramp(p.Down,0,.32f);
            p.Root.LocalRotation=Rotation.FromPitch(89*drop);
            if(p.Down==0)p.Health=100;
        }
        for(int i=0;i<brass.Length;i++)
        {
            var c=brass[i]; if(!c.Enabled)continue;
            ages[i]+=dt;
            velocities[i]-=Vector3.Up*385*dt;
            c.WorldPosition+=velocities[i]*dt;
            c.WorldRotation=Rotation.From(new Angles(ages[i]*700,ages[i]*440,0));
            if(c.WorldPosition.z<.3f||ages[i]>1)c.Enabled=false;
        }
    }
}
