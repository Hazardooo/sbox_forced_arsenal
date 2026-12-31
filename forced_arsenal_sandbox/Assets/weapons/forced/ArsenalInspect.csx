// Handles weapon inspection input and attachment HUD overlay uniformly for all ArsenalWeapon instances.
public sealed class ArsenalInspect : GameObjectSystem
{
    private ArsenalMount current;
    private ArsenalWeapon currentWeapon;
    private GameObject overlay;

    public ArsenalInspect(Scene scene) : base(scene)
    {
        Listen(GameObjectSystem.Stage.StartUpdate, -200, ReadInput, "Arsenal inspect");
        Listen(GameObjectSystem.Stage.StartFixedUpdate, -200, Block, "Arsenal controls");
    }

    private void Block()
    {
        if (!current.IsValid() || !current.Inspecting) return;
        Input.Clear("attack1");
        Input.Clear("attack2");
        Input.Clear("reload");
    }

    private void ReadInput()
    {
        if (Scene.IsEditor || !Scene.Camera.IsValid()) return;
        var player = Player.FindLocalPlayer();
        ArsenalMount next = null;
        if (player.IsValid())
        {
            var inv = player.GetComponent<PlayerInventory>();
            if (inv.IsValid() && inv.ActiveWeapon.IsValid())
                next = inv.ActiveWeapon.GetComponent<ArsenalMount>();
        }

        if (next != current || !next.IsValid())
        {
            if (current.IsValid()) current.Inspecting = false;
            if (overlay.IsValid()) overlay.Destroy();
            current = next;
            currentWeapon = next.IsValid() ? next.GetComponent<ArsenalWeapon>() : null;
            if (!next.IsValid()) return;
        }

        if (!currentWeapon.IsValid()) return;
        bool inspectKey = currentWeapon.DirectInspectKey && Input.Keyboard.Down("c");
        bool held = (Input.Down("inspectmenu") || inspectKey) && !Input.Down("spawnmenu");
        if (held) Input.Clear("inspectmenu");
        current.Inspecting = held && !currentWeapon.IsReloading;
        Block();

        bool visible = current.Inspecting || current.HasOptic;
        if (!visible)
        {
            if (overlay.IsValid()) overlay.Destroy();
            return;
        }

        if (!overlay.IsValid())
        {
            overlay = new GameObject(true, "Arsenal inspection");
            overlay.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
            overlay.Components.Create<ScreenPanel>().ZIndex = 150;
            overlay.Components.Create<ArsenalSlots>().Mount = current;
        }
    }
}

public sealed class ArsenalSlots : PanelComponent
{
    public ArsenalMount Mount { get; set; }
    private Sandbox.UI.Label optic, muzzle, reserve;
    private Sandbox.UI.Panel dot, menu;
    private ArsenalWeapon cachedGun;
    private ArsenalPouch cachedPouch;
    private int previous = -1;

    public void Choose(int slot)
    {
        if (!Mount.IsValid() || !Mount.Inspecting || !Mount.Supports(slot)) return;
        Mount.Transfer(slot, !AttachmentSlot.Has(Mount.Installed, slot));
    }

    private Sandbox.UI.Label Make(string text, string style)
    {
        var label = menu.AddChild<Sandbox.UI.Label>();
        label.Style.Set("position:absolute; font-family:Roboto; color:#f2f3ef; font-weight:600; pointer-events:none; " + style);
        label.Text = text;
        return label;
    }

    private void DrawSlot(Sandbox.UI.Label label, int slot, string title, string position, int loose)
    {
        if (!Mount.Supports(slot)) { label.Style.Set("display:none;"); return; }
        bool installed = AttachmentSlot.Has(Mount.Installed, slot);
        bool carried = AttachmentSlot.Has(loose, slot);
        bool allowed = installed != carried;
        string action = installed ? (carried ? "ЗАПАС ЗАНЯТ" : "СНЯТЬ") : (carried ? "УСТАНОВИТЬ" : "НЕТ В ЗАПАСЕ");
        string color = installed ? "#94d4b8" : (carried ? "#efbe70" : "#92999d");
        label.Text = (installed ? "●  " : "○  ") + title + "    /    " + action;
        label.Style.Set("position:absolute; " + position + " padding:17px 22px; background-color:rgba(13,18,21,.96); border-left:3px solid " + color + "; color:" + color + "; font-size:17px; font-weight:700; pointer-events:" + (allowed ? "all; cursor:pointer;" : "none;"));
    }

    protected override void OnUpdate()
    {
        if (!Mount.IsValid() || !Panel.IsValid()) return;
        if (!cachedGun.IsValid()) cachedGun = Mount.GetComponent<ArsenalWeapon>();
        var gun = cachedGun;
        if (!gun.IsValid()) return;

        if (!Panel.HasChildren || dot == null)
        {
            if (Panel.HasChildren) Panel.DeleteChildren(true);
            previous = -1;
            Panel.Style.Set("position:absolute; width:100%; height:100%; pointer-events:none;");

            var center = Panel.AddChild<Sandbox.UI.Panel>();
            center.Style.Set("position:absolute; width:100%; height:100%; align-items:center; justify-content:center; pointer-events:none;");

            dot = center.AddChild<Sandbox.UI.Panel>();
            // The ring is part of the sight only. Keep the centre clear at low resolution.
            dot.Style.Set("width:36px; height:36px; align-items:center; justify-content:center; border:1.6px solid rgba(255,66,36,.94); border-radius:50%; pointer-events:none;");
            var point = dot.AddChild<Sandbox.UI.Panel>();
            point.Style.Set("width:4px; height:4px; background-color:#ff3825; border-radius:50%; box-shadow:0 0 3px #ff4322; pointer-events:none;");

            menu = Panel.AddChild<Sandbox.UI.Panel>();
            menu.Style.Set("position:absolute; width:100%; height:100%; background-color:rgba(10,14,17,.24); pointer-events:all;");
            Make(gun.DisplayName + "   /   ОСНАЩЕНИЕ", "left:6%; top:8%; font-size:24px; background-color:#10171bea; padding:12px 20px;");
            Make("C    ОТПУСТИТЬ ДЛЯ ВЫХОДА", "left:6%; bottom:8%; font-size:15px; padding:10px 15px; background-color:#10171bdd;");

            if (Mount.Supports(AttachmentSlot.Optic)) Make("", "left:59%; top:27%; width:1px; height:14%; background-color:#e1e4df;");
            if (Mount.Supports(AttachmentSlot.Suppressor)) Make("", "left:23%; top:22%; width:1px; height:14%; background-color:#e1e4df;");

            if (gun.ShowInspectAmmo)
            {
                var ammo = gun.Clip1 < 0 ? "ВМЕСТИМОСТЬ   " + gun.ClipMaxSize : "ПАТРОНЫ   " + gun.Clip1 + " / " + gun.ClipMaxSize;
                Make("ОДИНОЧНЫЙ   /   " + ammo,
                    (Mount.Supports(AttachmentSlot.Suppressor) ? "left:6%; bottom:15%;" : "left:6%; top:17%;") +
                    " font-size:17px; padding:12px 20px; background-color:#10171bea;");
            }

            optic = Make("", "");
            muzzle = Make("", "");
            reserve = Make("", "right:6%; bottom:8%; font-size:16px; padding:11px 18px; background-color:#10171bea;");
            optic.AddEventListener("onclick", () => Choose(AttachmentSlot.Optic));
            muzzle.AddEventListener("onclick", () => Choose(AttachmentSlot.Suppressor));
        }

        dot.Style.Opacity = !Mount.Inspecting && Mount.HasOptic && gun.AimBlend > .94f ? 1 : 0;
        if (!Mount.Inspecting && previous == 0) return;

        if (!cachedPouch.IsValid() && gun.Owner.IsValid())
            cachedPouch = gun.Owner.GetComponentInChildren<ArsenalPouch>();

        int loose = cachedPouch.IsValid() ? cachedPouch.Loose : 0;
        int state = Mount.Inspecting ? loose + 4 * Mount.Installed + 16 : 0;
        if (state == previous) return;
        previous = state;

        reserve.Text = gun.FormatInspectReserve(Mount, loose);
        menu.Style.Set(Mount.Inspecting ? "display:flex;" : "display:none;");
        DrawSlot(optic, AttachmentSlot.Optic, "ПРИЦЕЛ", "left:59%; bottom:73%; transform:translateX(-50%);", loose);
        DrawSlot(muzzle, AttachmentSlot.Suppressor, "ГЛУШИТЕЛЬ", "left:23%; bottom:78%; transform:translateX(-50%);", loose);
    }
}
