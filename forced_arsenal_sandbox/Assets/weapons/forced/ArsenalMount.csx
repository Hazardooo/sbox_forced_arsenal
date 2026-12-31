// Manages weapon attachments (optic and suppressor) across viewmodel, worldmodel, and dropped weapon.
public sealed class ArsenalMount : Component
{
    [Property] public GameObject Optic { get; set; }
    [Property] public GameObject Suppressor { get; set; }
    [Property] public Vector3 Rail { get; set; }
    [Property] public string IronPart { get; set; }
    [Sync(SyncFlags.FromHost)] public int Installed { get; set; }

    public bool Inspecting { get; set; }
    public bool HasOptic => AttachmentSlot.Has(Installed, AttachmentSlot.Optic);
    public bool HasSuppressor => AttachmentSlot.Has(Installed, AttachmentSlot.Suppressor);

    private ArsenalWeapon weapon;
    private SoundEvent loud, quiet;
    private GameObject view, held, dropped;
    private int shown = -1;

    public bool Supports(int slot)
    {
        return slot == AttachmentSlot.Optic ? Optic.IsValid()
             : slot == AttachmentSlot.Suppressor && Suppressor.IsValid();
    }

    [Rpc.Host]
    public void Transfer(int slot, bool install)
    {
        var gun = GetComponent<ArsenalWeapon>();
        if (!gun.IsValid() || !gun.Owner.IsValid() || gun.Owner.Network.Owner != Rpc.Caller) return;
        var inventory = gun.Owner.GetComponent<PlayerInventory>();
        if (!inventory.IsValid() || inventory.ActiveWeapon != gun || gun.IsReloading || !Supports(slot)) return;
        var pouch = gun.Owner.GetComponentInChildren<ArsenalPouch>();
        if (!pouch.IsValid())
        {
            if (install || !AttachmentSlot.Has(Installed, slot)) return;
            pouch = ArsenalPouch.CreateFor(gun.Owner);
        }
        // Reject repeated, stale, or conflicting requests before touching either side.
        if (AttachmentSlot.Has(Installed, slot) == install || AttachmentSlot.Has(pouch.Loose, slot) != install) return;
        pouch.Loose ^= slot;
        Installed ^= slot;
    }

    public void Fit(GameObject root, bool local)
    {
        if (!root.IsValid()) return;
        var model = root.GetComponent<BaseWeaponModel>(true);
        if (!model.IsValid() || !model.MuzzleGameObject.IsValid()) return;
        var muzzle = model.MuzzleGameObject;
        var gun = muzzle.Parent;

        // On the break-action shotgun the fittings follow the barrel hinge.
        var barrels = gun.Children.FirstOrDefault(x => x.Name.Contains("Twin barrels"));
        var parent = barrels.IsValid() ? barrels : gun;
        var pivot = barrels.IsValid() ? barrels.LocalPosition : Vector3.Zero;
        var old = parent.Children.FirstOrDefault(x => x.Name == "Arsenal fittings");
        var socket = muzzle.LocalPosition;
        if (old.IsValid())
        {
            socket = old.LocalPosition + pivot;
            old.Destroy();
        }
        muzzle.LocalPosition = socket;

        var sight = gun.Children.FirstOrDefault(x => x.Name == IronPart);
        if (sight.IsValid()) sight.Enabled = !HasOptic;
        if (Installed == AttachmentSlot.None) return;

        var group = new GameObject(true, "Arsenal fittings");
        group.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
        group.Parent = parent;
        group.LocalPosition = socket - pivot;
        group.LocalRotation = Rotation.Identity;
        group.LocalScale = Vector3.One;

        if (HasOptic) Attach(group, Optic, Rail - socket, local);
        if (HasSuppressor)
        {
            if (barrels.IsValid())
            {
                var offset = new Vector3(0f, .635f, 0f);
                Attach(group, Suppressor, offset, local, .76f);
                Attach(group, Suppressor, -offset, local, .76f);
            }
            else Attach(group, Suppressor, Vector3.Zero, local);
            muzzle.LocalPosition = socket + Vector3.Forward * 5.94f;
        }
    }

    public void Attach(GameObject group, GameObject prefab, Vector3 position, bool local, float width = 1f)
    {
        if (!prefab.IsValid()) return;
        var part = prefab.Clone();
        part.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
        part.Parent = group;
        part.LocalPosition = position;
        part.LocalRotation = Rotation.Identity;
        part.LocalScale = new Vector3(1f, width, width);
        if (!local) return;

        foreach (var r in part.GetComponentsInChildren<Renderer>(true))
        {
            r.RenderOptions.Game = false;
            r.RenderOptions.Overlay = true;
            if (r is MeshComponent mesh) mesh.RenderType = ModelRenderer.ShadowRenderType.Off;
            if (r is ModelRenderer model) model.RenderType = ModelRenderer.ShadowRenderType.Off;
        }
    }

    protected override void OnUpdate()
    {
        if (!weapon.IsValid()) weapon = GetComponent<ArsenalWeapon>();
        if (!weapon.IsValid()) return;

        if (loud == null && weapon.AttackSound != null)
        {
            loud = weapon.AttackSound;
            quiet = new SoundEvent
            {
                Sounds = loud.Sounds,
                Volume = .19f,
                Pitch = .86f,
                Distance = 650,
                DistanceAttenuation = true
            };
        }

        bool changed = shown != Installed;
        if (loud != null && changed) weapon.AttackSound = HasSuppressor ? quiet : loud;
        if (!Scene.Camera.IsValid()) return;

        if (changed || view != weapon.ViewModel) { view = weapon.ViewModel; Fit(view, true); }
        if (changed || held != weapon.WorldModel) { held = weapon.WorldModel; Fit(held, false); weapon.ClearShadow(); }
        if (changed || dropped != weapon.DroppedGameObject) { dropped = weapon.DroppedGameObject; Fit(dropped, false); }
        shown = Installed;
    }
}
