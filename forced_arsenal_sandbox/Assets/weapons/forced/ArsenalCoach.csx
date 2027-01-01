[Title("Мини-обрез")]
public sealed class ArsenalCoach : ArsenalShotgun
{
    public override float SightHeight => 1.183f;
    public override float KickScale => 1.72f;
    public override bool UseElbowIk => true;
    public override bool AnchorSprintShoulders => true;
    public override bool ShowInspectAmmo => true;
    public override string FormatInspectReserve(ArsenalMount mount, int loose) => "УСТАНОВКА МОДУЛЕЙ НЕДОСТУПНА";
    public override Vector3 HipPosition => new Vector3(13.2f, -4.55f, -4.05f);
    public override Vector3 SupportWrist => new Vector3(4.35f, 2.04f, -2.32f);
    public override Vector3 AimPosition(float height) => new Vector3(13.0f, 0f, -height);
    public override Vector3 InspectPosition() => new Vector3(15.2f, -3.0f, -2.9f);
    public override Rotation InspectRotation() => Turn(-10f + MathF.Sin(Time.Now * 2f) * .8f, 44f, 10f);

    public override Vector3 LeftThumbDirection(int i) =>
        i == 0 ? new Vector3(1.50f, -.82f, .48f) : i == 1 ? new Vector3(1.26f, -.50f, .38f) : new Vector3(1.02f, -.36f, .26f);

    public override Vector3 LeftFingerDirection(int i, int j)
    {
        // Wrap around the wood, then keep the fingertips outside the right barrel.
        if (j == 0)
            return i == 0 ? new Vector3(.55f, -1.65f, .68f) :
                   i == 1 ? new Vector3(.57f, -1.55f, 1.28f) :
                   i == 2 ? new Vector3(.56f, -.96f, 1.38f) : new Vector3(.46f, -.56f, 1.34f);
        if (j == 1)
            return i == 0 ? new Vector3(.28f, -.78f, .95f) : new Vector3(.14f, -.04f, 1f);
        return new Vector3(.12f, .04f, 1f);
    }

    private GameObject barrels, forearm, lever, leftShell, rightShell;
    private float opening;
    private TimeSince breakClock, latchClock;
    private int startClip;
    private bool closing;
    [Property] public SoundEvent LatchSound { get; set; }

    public override void BindAction(GameObject gun)
    {
        barrels = gun.Children.First(x => x.Name.Contains("Twin barrels"));
        forearm = gun.Children.First(x => x.Name.Contains("Forearm"));
        lever = gun.Children.First(x => x.Name.Contains("Opening lever"));
        leftShell = gun.Children.First(x => x.Name.Contains("Left shell"));
        rightShell = gun.Children.First(x => x.Name.Contains("Right shell"));
        opening = 0f;
        closing = false;
    }

    protected override void OnReloadStarted()
    {
        base.OnReloadStarted();
        startClip = Clip1;
        breakClock = 0f;
        closing = true;
    }

    public override bool CanReload() => TimeSinceShoot > .31f && base.CanReload();
    public override bool CanPrimaryAttack() => opening < .02f && base.CanPrimaryAttack();

    // Eject spent shells crisply on crack-open; keep loading shells tucked neatly beneath the screen edge!
    public void ShowShell(GameObject obj, int side, bool full, bool incoming, Vector3 feed, Rotation hinge, Vector3 seat)
    {
        var offset = Vector3.Zero;
        var turn = hinge;
        bool visible = full;
        if (!full && IsReloading)
        {
            float eject = Ease(breakClock, .22f, .52f);
            if (eject < 1f)
            {
                visible = true;
                float clear = Ease(eject, 0f, .28f);
                float arc = Ease(eject, .18f, 1f);
                offset = new Vector3(
                    -2.2f * clear - 4.6f * arc,
                    side * 3.1f * arc,
                    2.6f * arc - 7.6f * arc * arc);
                turn = hinge * Turn(115f * arc, side * 72f * arc, side * 34f * arc);
            }
            else if (incoming)
            {
                visible = true;
                offset = feed;
            }
        }
        obj.Enabled = visible;
        obj.LocalPosition = seat + hinge * offset;
        obj.LocalRotation = turn;
    }

    public override void PoseAction(GameObject gun, float t, float loose, float outMag, float hand, float rack, float reach, float kick)
    {
        float dt = Time.Delta;
        float clock = breakClock;

        if (IsReloading)
        {
            opening = Math.Clamp(opening + dt * 3.4f, 0f, 1f);
        }
        else if (opening > 0f)
        {
            opening = Math.Clamp(opening - dt * 4.2f, 0f, 1f);
            if (closing && opening < .14f)
            {
                if (LatchSound != null) GameObject.PlaySound(LatchSound);
                latchClock = 0f;
                closing = false;
            }
        }

        float tilt = Ease(opening, 0f, 1f);
        float openCurve = IsReloading ? Ease(clock, .12f, .34f) : opening * opening;
        float openBounce = IsReloading && clock > .32f
            ? MathF.Sin((clock - .32f) * 20f) * MathF.Exp(-(clock - .32f) * 8.5f) * 2.8f
            : 0f;
        float openDeg = 46f * openCurve + openBounce;
        var hinge = Turn(openDeg, 0f, 0f);

        var pivot = new Vector3(1.19f, 0f, -.758f);
        var seatBase = new Vector3(-1.343f, 0f, .453f);
        var seat = pivot + hinge * (seatBase - pivot);

        // Per-shell reload beat u (0..1) for crisp tactile thump when each shell drops in below screen edge!
        int loadedCount = Math.Max(0, Clip1 - startClip);
        float u = 0f;
        bool inserting = false;
        if (IsReloading && clock > .50f)
        {
            if (loadedCount == 0)
            {
                u = Math.Clamp((clock - .50f) / Math.Max(.1f, ReloadStartTime - .50f), 0f, 1f);
                inserting = true;
            }
            else
            {
                float tStart = ReloadStartTime + (loadedCount - 1) * ReloadTime;
                u = Math.Clamp((clock - tStart) / Math.Max(.1f, ReloadTime), 0f, 1f);
                inserting = true;
            }
        }

        // Tactile dip below the bottom screen edge while loading shells (so hand/shell insertion is cleanly hidden,
        // while crack-open, brass shell ejection, load thumps, and snappy slam-shut stay super crisp & readable!).
        float dipLow = IsReloading
            ? Ease(clock, .34f, .62f)
            : Ease(opening, .35f, .95f);

        float push = Ease(u, .35f, .72f);
        float seatThump = inserting ? Pulse(u, .64f, .72f, .74f, .90f) : 0f;
        var feed = new Vector3(-3.2f * (1f - push), 0f, -1.6f * (1f - push));

        float crackFlick = IsReloading ? Pulse(clock, .10f, .21f, .23f, .40f) : 0f;
        float latchSettle = !IsReloading && latchClock < .30f
            ? MathF.Sin(latchClock * 26f) * MathF.Exp(-latchClock * 11f)
            : 0f;
        float barrelTorque = (Clip1 == 1 ? 1f : -1f) * kick;

        float restPose = (1f - AimBlend) * (1f - tilt);
        // Crack-open shows breech near bottom-right, then dips cleanly BELOW the screen edge during shell insertion!
        gun.LocalPosition += new Vector3(.45f, .22f, .18f) * restPose
            + new Vector3(1.1f, -.35f, -2.1f) * tilt
            + new Vector3(-.7f, -.95f, -5.2f) * dipLow
            + new Vector3(.28f, -.12f, .55f) * seatThump
            + new Vector3(0f, 0f, .42f) * latchSettle;
        gun.LocalRotation *= Turn(-1.2f * restPose, 4.2f * restPose, 2.8f * restPose + 2.4f * barrelTorque);
        gun.LocalRotation *= Turn(
            4f * tilt + 13f * dipLow + 6.5f * crackFlick - 3.2f * seatThump - 3.8f * latchSettle,
            9f * tilt + 7f * dipLow + 2.2f * crackFlick,
            14f * tilt + 9f * dipLow + 2.2f * latchSettle);

        barrels.LocalRotation = hinge;
        forearm.LocalRotation = hinge;

        float leverAmt = IsReloading ? Ease(clock, .02f, .16f) : Ease(opening, .05f, .30f);
        lever.LocalPosition = new Vector3(-2.31f, 0f, .852f);
        lever.LocalRotation = Turn(0f, -34f * leverAmt, 0f);

        ShowShell(leftShell, 1, Clip1 >= 2, false, feed, hinge, seat);
        ShowShell(rightShell, -1, Clip1 >= 1, false, feed, hinge, seat);

        // Left hand stays naturally on the forend during crack-open & slam-shut, and dips cleanly off-screen below
        // during the hidden under-screen shell loading phase (ZERO awkward fingers or wrists on screen!).
        var restWrist = pivot + hinge * (SupportWrist - pivot);
        var restPalm = hinge * Turn(6f, -35f, 18f);
        var hiddenWrist = new Vector3(-2.0f, 4.5f, -11.5f);
        var hiddenPalm = Turn(14f, -60f, 24f);

        float hideHand = IsReloading
            ? Ease(clock, .22f, .50f)
            : Ease(opening, .45f, .95f);

        var leftWrist = Mix(restWrist, hiddenWrist, hideHand);
        var leftPalm = Rotation.Slerp(restPalm, hiddenPalm, hideHand);

        Arm(true, leftWrist, leftPalm, hideHand * .15f, hideHand * .35f);
        PoseRightHand();
    }

    // Tailored right-hand grip for the ~42° sloped sawed-off walnut grip + dual triggers (zero floating fingers, stretched palm, or guard clipping).
    public void PoseRightHand()
    {
        var wrist = new Vector3(-9.12f, -1.22f, -1.28f);
        var palm = Turn(20f, -6f, 88f);
        Forearm(false, wrist, palm, 0f);

        // Right thumb arches cleanly over the walnut grip neck right behind the tang safety.
        var thumbStart = wrist + palm * new Vector3(.78f, 1.04f, -.77f);
        Finger("thumb_0_R", "thumb_1_R", "thumb_2_R", thumbStart,
            Turn(-16f, 34f, -24f), Turn(0f, 18f, -18f), Turn(14f, 6f, -14f), 1.87f, 1.43f);

        // Right index finger originates directly at the palm's index knuckle and curves cleanly onto the rear trigger.
        var idxStart = wrist + palm * new Vector3(3.72f, 1.13f, 0f);
        Finger("index_0_R", "index_1_R", "index_2_R", idxStart,
            Turn(4f, 8f, 86f), Turn(5f, 27f, 88f), Turn(4f, 71f, 92f), 1.75f, 1.18f);

        // Middle, ring, and pinky originate directly from the palm's exact knuckles and hug the sloped walnut grip flush!
        CoachPalmFinger("middle", wrist + palm * new Vector3(3.72f,  .14f,  .18f), 2.12f, 1.18f, 24f, 66f, 126f, 174f);
        CoachPalmFinger("ring",   wrist + palm * new Vector3(3.44f, -.84f, -.04f), 1.84f, 1.18f, 24f, 70f, 130f, 176f);
        CoachPalmFinger("pinky",  wrist + palm * new Vector3(2.95f,-1.60f, -.40f), 1.50f,  .88f, 24f, 74f, 134f, 178f);
    }

    public void CoachPalmFinger(string finger, Vector3 start, float l1, float l2, float pitch, float y0, float y1, float y2)
    {
        Finger(finger + "_0_R", finger + "_1_R", finger + "_2_R", start,
            Turn(pitch, y0, 90f),
            Turn(pitch * .8f, y1, 94f),
            Turn(pitch * .4f, y2, 98f), l1, l2);
    }
}
