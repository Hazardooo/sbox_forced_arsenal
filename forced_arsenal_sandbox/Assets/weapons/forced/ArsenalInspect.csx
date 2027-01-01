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
        bool held = (Input.Down("inspectmenu") || Input.Keyboard.Down("c")) && !Input.Down("spawnmenu");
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
    private Sandbox.UI.Panel dot, menu, opticLine, opticPin, muzzleLine, muzzlePin;
    private ArsenalWeapon cachedGun;
    private ArsenalPouch cachedPouch;
    private GameObject cachedViewModel;
    private BaseWeaponModel cachedModel;
    private string cachedLang;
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

    private Sandbox.UI.Panel MakeMarker(string style)
    {
        var panel = menu.AddChild<Sandbox.UI.Panel>();
        panel.Style.Set("position:absolute; pointer-events:none; " + style);
        return panel;
    }

    private void DrawSlot(Sandbox.UI.Label label, int slot, string title, int loose)
    {
        if (!Mount.Supports(slot)) { label.Style.Set("display:none;"); return; }
        bool installed = AttachmentSlot.Has(Mount.Installed, slot);
        bool carried = AttachmentSlot.Has(loose, slot);
        bool allowed = installed != carried;
        string action = installed
            ? (carried ? ArsenalLoc.Phrase("forced_arsenal.hud.spare_full") : ArsenalLoc.Phrase("forced_arsenal.hud.remove"))
            : (carried ? ArsenalLoc.Phrase("forced_arsenal.hud.install") : ArsenalLoc.Phrase("forced_arsenal.hud.no_spare"));
        string color = installed ? "#94d4b8" : (carried ? "#efbe70" : "#92999d");
        label.Text = (installed ? "●  " : "○  ") + title + "    /    " + action;
        label.Style.Set("position:absolute; transform:translateX(-50%); padding:17px 22px; background-color:rgba(13,18,21,.96); border-left:3px solid " + color + "; color:" + color + "; font-size:17px; font-weight:700; pointer-events:" + (allowed ? "all; cursor:pointer;" : "none;"));
    }

    private bool ProjectAnchor(GameObject gunRoot, Vector3 localOffset, out Vector2 screen)
    {
        screen = Vector2.Zero;
        if (!gunRoot.IsValid() || !Scene.Camera.IsValid()) return false;
        var worldPos = gunRoot.WorldTransform.PointToWorld(localOffset);
        var projected = Scene.Camera.PointToScreenNormal(worldPos, out bool behind);
        if (behind) return false;
        screen = projected;
        return true;
    }

    private void PlaceCallout(Sandbox.UI.Label label, Sandbox.UI.Panel line, Sandbox.UI.Panel pin,
        Vector2 anchor, float lineSpan, float cardXOverride)
    {
        float ax = Math.Clamp(anchor.x, 0.08f, 0.92f);
        float ay = Math.Clamp(anchor.y, 0.24f, 0.86f);
        float cardX = Math.Clamp(cardXOverride >= 0f ? cardXOverride : ax, 0.14f, 0.86f);
        float cardBottomY = Math.Clamp(ay - lineSpan, 0.22f, 0.72f);
        float height = Math.Max(0.025f, ay - cardBottomY);

        label.Style.Left = Sandbox.UI.Length.Percent(cardX * 100f);
        label.Style.Bottom = Sandbox.UI.Length.Percent((1f - cardBottomY) * 100f);

        line.Style.Left = Sandbox.UI.Length.Percent(ax * 100f);
        line.Style.Top = Sandbox.UI.Length.Percent(cardBottomY * 100f);
        line.Style.Height = Sandbox.UI.Length.Percent(height * 100f);

        pin.Style.Left = Sandbox.UI.Length.Percent(ax * 100f);
        pin.Style.Top = Sandbox.UI.Length.Percent(ay * 100f);
    }

    private void UpdateCallouts(ArsenalWeapon gun)
    {
        if (cachedViewModel != gun.ViewModel)
        {
            cachedViewModel = gun.ViewModel;
            cachedModel = cachedViewModel.IsValid() ? cachedViewModel.GetComponent<BaseWeaponModel>() : null;
        }

        GameObject gunRoot = null;
        GameObject muzzleObj = null;
        if (cachedModel.IsValid() && cachedModel.MuzzleGameObject.IsValid())
        {
            muzzleObj = cachedModel.MuzzleGameObject;
            gunRoot = muzzleObj.Parent;
        }

        bool hasOpticSlot = Mount.Supports(AttachmentSlot.Optic);
        bool hasMuzzleSlot = Mount.Supports(AttachmentSlot.Suppressor);

        var opticPt = new Vector2(0.59f, 0.41f);
        var muzzlePt = new Vector2(0.23f, 0.36f);

        if (hasOpticSlot && gunRoot.IsValid())
        {
            var railOffset = Mount.Rail + Vector3.Up * (Mount.HasOptic ? 2.25f : 0.45f);
            if (ProjectAnchor(gunRoot, railOffset, out var opticProjected)) opticPt = opticProjected;
        }

        if (hasMuzzleSlot && gunRoot.IsValid() && muzzleObj.IsValid())
        {
            // When installed, MuzzleGameObject sits at the suppressor tip (+5.94 forward); aim at the tube midpoint.
            var muzzleOffset = Mount.HasSuppressor
                ? muzzleObj.LocalPosition - Vector3.Forward * 2.95f + Vector3.Up * 0.65f
                : muzzleObj.LocalPosition + Vector3.Up * 0.45f;
            if (ProjectAnchor(gunRoot, muzzleOffset, out var muzzleProjected)) muzzlePt = muzzleProjected;
        }

        // Prevent dual callout cards from colliding horizontally on compact weapons.
        float opticCardX = -1f;
        float muzzleCardX = -1f;
        if (hasOpticSlot && hasMuzzleSlot)
        {
            float ox = Math.Clamp(opticPt.x, 0.14f, 0.86f);
            float mx = Math.Clamp(muzzlePt.x, 0.14f, 0.86f);
            if (MathF.Abs(ox - mx) < 0.24f)
            {
                float mid = (ox + mx) * 0.5f;
                if (mx <= ox) { muzzleCardX = mid - 0.12f; opticCardX = mid + 0.12f; }
                else { opticCardX = mid - 0.12f; muzzleCardX = mid + 0.12f; }
            }
        }

        if (hasOpticSlot && optic != null && opticLine != null && opticPin != null)
            PlaceCallout(optic, opticLine, opticPin, opticPt, 0.14f, opticCardX);
        if (hasMuzzleSlot && muzzle != null && muzzleLine != null && muzzlePin != null)
            PlaceCallout(muzzle, muzzleLine, muzzlePin, muzzlePt, 0.14f, muzzleCardX);
    }

    protected override void OnUpdate()
    {
        if (!Mount.IsValid() || !Panel.IsValid()) return;
        if (!cachedGun.IsValid()) cachedGun = Mount.GetComponent<ArsenalWeapon>();
        var gun = cachedGun;
        if (!gun.IsValid()) return;

        string lang = ArsenalLoc.Phrase("forced_arsenal.hud.attachments");
        if (!Panel.HasChildren || dot == null || cachedLang != lang)
        {
            if (Panel.HasChildren) Panel.DeleteChildren(true);
            cachedLang = lang;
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
            Make(ArsenalLoc.Resolve(gun.DisplayName) + "   /   " + ArsenalLoc.Phrase("forced_arsenal.hud.attachments"), "left:6%; top:8%; font-size:24px; background-color:#10171bea; padding:12px 20px;");
            Make(ArsenalLoc.Phrase("forced_arsenal.hud.release_exit"), "left:6%; bottom:8%; font-size:15px; padding:10px 15px; background-color:#10171bdd;");

            opticLine = Mount.Supports(AttachmentSlot.Optic) ? MakeMarker("width:1px; background-color:#e1e4df;") : null;
            opticPin = Mount.Supports(AttachmentSlot.Optic) ? MakeMarker("width:5px; height:5px; border-radius:50%; background-color:#e1e4df; transform:translate(-50%, -50%);") : null;
            muzzleLine = Mount.Supports(AttachmentSlot.Suppressor) ? MakeMarker("width:1px; background-color:#e1e4df;") : null;
            muzzlePin = Mount.Supports(AttachmentSlot.Suppressor) ? MakeMarker("width:5px; height:5px; border-radius:50%; background-color:#e1e4df; transform:translate(-50%, -50%);") : null;

            if (gun.ShowInspectAmmo)
            {
                var ammo = gun.Clip1 < 0
                    ? ArsenalLoc.Phrase("forced_arsenal.hud.capacity") + "   " + gun.ClipMaxSize
                    : ArsenalLoc.Phrase("forced_arsenal.hud.ammo") + "   " + gun.Clip1 + " / " + gun.ClipMaxSize;
                Make(ArsenalLoc.Phrase("forced_arsenal.hud.semi") + "   /   " + ammo,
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
        if (state != previous)
        {
            previous = state;
            reserve.Text = gun.FormatInspectReserve(Mount, loose);
            menu.Style.Set(Mount.Inspecting ? "display:flex;" : "display:none;");
            DrawSlot(optic, AttachmentSlot.Optic, ArsenalLoc.Phrase("forced_arsenal.hud.optic"), loose);
            DrawSlot(muzzle, AttachmentSlot.Suppressor, ArsenalLoc.Phrase("forced_arsenal.hud.suppressor"), loose);
        }

        if (Mount.Inspecting) UpdateCallouts(gun);
    }
}
