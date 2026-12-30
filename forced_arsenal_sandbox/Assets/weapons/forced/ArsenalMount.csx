// Slot 1 is the optic. Slot 2 is the muzzle device.
public sealed class ArsenalMount : Component
{
    [Property] public GameObject Optic { get; set; }
    [Property] public GameObject Suppressor { get; set; }
    [Property] public Vector3 Rail { get; set; }
    [Property] public string IronPart { get; set; }
    [Sync(SyncFlags.FromHost)] public int Installed { get; set; }
    private ArsenalRifle weapon;
    private SoundEvent loud, quiet;
    private GameObject view, held, dropped;
    private int shown=-1;
    public bool Inspecting { get; set; }

    public bool Supports(int slot)
    {
        return slot==1 ? Optic.IsValid() : slot==2 && Suppressor.IsValid();
    }

    [Rpc.Host]
    public void Transfer(int slot,bool install)
    {
        var gun=GetComponent<ArsenalRifle>();
        if(!gun.IsValid() || !gun.Owner.IsValid() || gun.Owner.Network.Owner!=Rpc.Caller) return;
        var inventory=gun.Owner.GetComponent<PlayerInventory>();
        if(!inventory.IsValid() || inventory.ActiveWeapon!=gun || gun.IsReloading || !Supports(slot)) return;
        var pouch=gun.Owner.GetComponentInChildren<ArsenalPouch>();
        if(!pouch.IsValid())
        {
            if(install || (Installed & slot)==0) return;
            pouch=ArsenalPouch.CreateFor(gun.Owner);
        }
        // Reject repeated, stale or conflicting requests before touching either side.
        if(((Installed & slot)!=0)==install || ((pouch.Loose & slot)!=0)!=install) return;
        pouch.Loose=pouch.Loose ^ slot;
        Installed=Installed ^ slot;
    }

    public void Fit(GameObject root,bool local)
    {
        if(!root.IsValid()) return;
        var model=root.GetComponent<BaseWeaponModel>(true);
        if(!model.IsValid() || !model.MuzzleGameObject.IsValid()) return;
        var muzzle=model.MuzzleGameObject;
        var gun=muzzle.Parent;
        var old=gun.Children.FirstOrDefault(x=>x.Name=="Arsenal fittings");
        var socket=muzzle.LocalPosition;
        if(old.IsValid())
        {
            socket=old.LocalPosition;
            old.Destroy();
        }
        muzzle.LocalPosition=socket;
        var sight=gun.Children.FirstOrDefault(x=>x.Name==IronPart);
        if(sight.IsValid()) sight.Enabled=(Installed & 1)==0;
        if(Installed==0) return;
        var group=new GameObject(true,"Arsenal fittings");
        group.Flags|=GameObjectFlags.NotNetworked|GameObjectFlags.NotSaved;
        group.Parent=gun;
        group.LocalPosition=socket;
        group.LocalRotation=Rotation.Identity;
        group.LocalScale=Vector3.One;
        if((Installed & 1)!=0) Attach(group,Optic,Rail-socket,local);
        if((Installed & 2)!=0)
        {
            Attach(group,Suppressor,Vector3.Zero,local);
            muzzle.LocalPosition=socket+Vector3.Forward*5.94f;
        }
    }

    public void Attach(GameObject group,GameObject prefab,Vector3 position,bool local)
    {
        if(!prefab.IsValid()) return;
        var part=prefab.Clone();
        part.Flags|=GameObjectFlags.NotNetworked|GameObjectFlags.NotSaved;
        part.Parent=group;
        part.LocalPosition=position;
        part.LocalRotation=Rotation.Identity;
        part.LocalScale=Vector3.One;
        if(local) foreach(var mesh in part.GetComponentsInChildren<MeshComponent>())
            mesh.RenderType=ModelRenderer.ShadowRenderType.Off;
    }

    protected override void OnUpdate()
    {
        if(!weapon.IsValid()) weapon=GetComponent<ArsenalRifle>();
        if(!weapon.IsValid()) return;
        if(loud==null && weapon.AttackSound!=null)
        {
            loud=weapon.AttackSound;
            quiet=new SoundEvent();
            quiet.Sounds=loud.Sounds;
            quiet.Volume=.19f;
            quiet.Pitch=.86f;
            quiet.Distance=650;
            quiet.DistanceAttenuation=true;
        }
        if(loud!=null && shown!=Installed) weapon.AttackSound=(Installed & 2)!=0?quiet:loud;
        if(!Scene.Camera.IsValid()) return;
        bool change=shown!=Installed;
        if(change || view!=weapon.ViewModel) { view=weapon.ViewModel; Fit(view,true); }
        if(change || held!=weapon.WorldModel) { held=weapon.WorldModel; Fit(held,false); weapon.ClearShadow(); }
        if(change || dropped!=weapon.DroppedGameObject) { dropped=weapon.DroppedGameObject; Fit(dropped,false); }
        shown=Installed;
    }
}
