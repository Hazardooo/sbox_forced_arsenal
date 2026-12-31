// Procedural first-person arm solver: 2-bone analytical elbow IK, twist distribution, fingers, and overlay layer setup.
public static class ArsenalRig
{
    public static void EnsureOverlayLayer(GameObject viewModel, SkinnedModelRenderer arms)
    {
        if (!viewModel.IsValid() || !arms.IsValid() || arms.RenderOptions.Overlay) return;
        foreach (var renderer in viewModel.GetComponentsInChildren<Renderer>(true))
        {
            renderer.RenderOptions.Game = false;
            renderer.RenderOptions.Overlay = true;
        }
    }

    public static void Bone(SkinnedModelRenderer arms, string name, Vector3 pos, Rotation rot)
    {
        arms.TrySetBoneTransform(name, new Transform(pos, rot));
    }

    // Aligns a finger bone toward a weapon contact direction while preserving roll.
    public static Rotation Contact(Rotation free, Vector3 direction, float weight)
    {
        var aligned = Rotation.FromToRotation(free.Forward, direction.Normal) * free;
        return Rotation.Slerp(free, aligned, weight);
    }

    public static void PoseFingerChain(
        SkinnedModelRenderer arms,
        string root, string middle, string tip,
        Vector3 start, Rotation a, Rotation b, Rotation c,
        float firstLen, float secondLen)
    {
        Bone(arms, "finger_" + root, start, a);
        start += a.Forward * firstLen;
        Bone(arms, "finger_" + middle, start, b);
        Bone(arms, "finger_" + tip, start + b.Forward * secondLen, c);
    }

    public static void PoseForearmIk(
        SkinnedModelRenderer arms,
        GameObject gun,
        bool left,
        Vector3 wrist,
        Rotation palm,
        ArmIkConfig config,
        Vector3 hipPosition,
        Rotation hipRotation,
        float aimBlend)
    {
        string suffix = left ? "_L" : "_R";
        float scale = gun.LocalScale.x;
        var camShoulder = gun.LocalRotation.Inverse * (config.Shoulder - gun.LocalPosition) / scale;
        var adsShoulder = hipRotation.Inverse * (config.Shoulder - hipPosition) / scale;
        // Track the weapon frame not only in ADS, but also during large rotations (inspect, sprint, reload, wall-ready)
        // so wrists never kink sideways when the gun turns across the screen.
        float rotDeg = hipRotation.Distance(gun.LocalRotation);
        float track = Math.Max(aimBlend, ArsenalCurves.Ease(rotDeg, 4f, 20f));
        var shoulder = ArsenalCurves.Mix(camShoulder, adsShoulder, track);

        var camPole = (gun.LocalRotation.Inverse * config.ElbowPole).Normal;
        var adsPole = (hipRotation.Inverse * config.ElbowPole).Normal;
        var poleDir = ArsenalCurves.Mix(camPole, adsPole, track).Normal;

        var toWrist = wrist - shoulder;
        float dist = toWrist.Length;
        float upperLen = config.UpperLength;
        float lowerLen = config.LowerLength;
        float maxReach = upperLen + lowerLen - .15f;
        float minReach = MathF.Abs(upperLen - lowerLen) + .15f;

        if (dist > maxReach)
        {
            shoulder = wrist - toWrist.Normal * maxReach;
            toWrist = wrist - shoulder;
            dist = maxReach;
        }
        dist = Math.Max(dist, minReach);

        var chord = toWrist / dist;
        float along = (upperLen * upperLen + dist * dist - lowerLen * lowerLen) / (2f * dist);
        float drop = MathF.Sqrt(MathF.Max(0f, upperLen * upperLen - along * along));
        var bend = poleDir - chord * Vector3.Dot(poleDir, chord);
        bend = bend.LengthSquared > 1e-4f ? bend.Normal : Vector3.Down;

        var elbow = shoulder + chord * along + bend * drop;
        var dir1 = (elbow - shoulder).Normal;
        var dir2 = (wrist - elbow).Normal;
        var hinge = Vector3.Cross(dir1, dir2).Normal;

        var upperRot = Rotation.LookAt(dir1, hinge);
        var lowerRot = Rotation.LookAt(dir2, hinge);
        var wristTwist = Rotation.LookAt(dir2, palm.Up);

        Bone(arms, "arm_upper" + suffix, shoulder, upperRot);
        Bone(arms, "arm_lower" + suffix, elbow, lowerRot);
        for (int i = 0; i < 3; i++)
        {
            var pos = ArsenalCurves.Mix(elbow, wrist, i / 3f);
            float frac = i == 0 ? .20f : i == 1 ? .65f : 1f;
            var rot = Rotation.Slerp(lowerRot, wristTwist, frac);
            Bone(arms, "arm_lower" + suffix + "_twist" + i, pos, rot);
            Bone(arms, "arm_lower" + suffix + "_twistctrl" + i, pos, rot);
        }
        Bone(arms, "hand" + suffix, wrist, palm);
    }

    // Legacy straight-arm solver retained for older weapons calibrated to fixed shoulder offsets.
    public static void PoseForearmStraight(
        SkinnedModelRenderer arms,
        GameObject gun,
        bool left,
        Vector3 wrist,
        Rotation palm,
        float release,
        Vector3 shoulderCam)
    {
        string suffix = left ? "_L" : "_R";
        var shoulder = gun.LocalRotation.Inverse * (shoulderCam - gun.LocalPosition);
        var axis = (wrist - shoulder / gun.LocalScale.x).Normal;
        if (left) axis = ArsenalCurves.Mix(axis, palm.Forward, .46f * ArsenalCurves.Ease(release, 0f, 1f)).Normal;
        var elbow = wrist - axis * 10.4f;
        var twist = Rotation.LookAt(axis, palm.Up);

        Bone(arms, "arm_upper" + suffix, elbow - axis * 11f, twist);
        Bone(arms, "arm_lower" + suffix, elbow, twist);
        for (int i = 0; i < 3; i++)
        {
            var pos = ArsenalCurves.Mix(elbow, wrist, i / 3f);
            Bone(arms, "arm_lower" + suffix + "_twist" + i, pos, twist);
            Bone(arms, "arm_lower" + suffix + "_twistctrl" + i, pos, twist);
        }
        Bone(arms, "hand" + suffix, wrist, palm);
    }

    public static void PoseThumb(
        SkinnedModelRenderer arms,
        bool left,
        Vector3 wrist,
        Rotation palm,
        float contact,
        float release,
        Func<int, Vector3> leftThumbDirection)
    {
        float side = left ? 1f : -1f;
        string suffix = left ? "_L" : "_R";
        var at = wrist + palm * new Vector3(.78f, 1.04f, .77f * side);
        for (int i = 0; i < 3; i++)
        {
            var free = palm * ArsenalCurves.Turn(-side * 20f, i == 0 ? 28f : 3f, side * 70f);
            var direction = left
                ? leftThumbDirection(i)
                : (i == 0 ? new Vector3(1.05f, 1.46f, -.35f) : i == 1 ? new Vector3(1.33f, .49f, -.18f) : new Vector3(.97f, -.05f, -.12f));
            var q = Contact(free, direction, contact);
            if (left && release > 0f)
            {
                var around = i == 0 ? new Vector3(-.27f, -1.62f, .84f) : i == 1 ? new Vector3(1.24f, -.53f, .25f) : new Vector3(1f, .14f, -.12f);
                q = Contact(q, palm * ArsenalCurves.Turn(-21f, -6f, 91f).Inverse * around, ArsenalCurves.Ease(release, .6f, 1f));
            }
            Bone(arms, "finger_thumb_" + i + suffix, at, q);
            at += q.Forward * (i == 0 ? 1.87f : 1.43f);
        }
    }

    public static void PoseFingers(
        SkinnedModelRenderer arms,
        bool left,
        Vector3 wrist,
        Rotation palm,
        float open,
        float release,
        Func<int, int, Vector3> leftFingerDirection)
    {
        string suffix = left ? "_L" : "_R";
        float side = left ? 1f : -1f;
        float contact = 1f - ArsenalCurves.Ease(release, 0f, .36f);
        for (int i = 0; i < 4; i++)
        {
            string finger = i == 0 ? "index" : i == 1 ? "middle" : i == 2 ? "ring" : "pinky";
            float curl = 1f - .53f * open;
            if (!left && i == 0) curl *= .89f;
            float x = i < 2 ? 3.72f : i == 2 ? 3.44f : 2.95f;
            float y = i == 0 ? 1.13f : i == 1 ? .14f : i == 2 ? -.84f : -1.6f;
            float z = i == 0 ? 0f : i == 1 ? -.18f : i == 2 ? .04f : .4f;
            var at = wrist + palm * new Vector3(x, y, z * side);
            for (int j = 0; j < 3; j++)
            {
                float angle = j == 0 ? 45f : j == 1 ? 105f : 161f;
                var q = palm * ArsenalCurves.Turn(-side * angle * curl, (1.5f - i) * 3f, 0f);
                if (left && contact > 0f)
                {
                    q = Contact(q, leftFingerDirection(i, j), contact);
                }
                else if (!left && i == 0 && contact > 0f)
                {
                    var dir = j == 0 ? new Vector3(1.62f, .56f, 0f) : j == 1 ? new Vector3(.91f, .74f, -.05f) : new Vector3(-.23f, .94f, 0f);
                    q = Contact(q, dir, contact);
                }
                if (left && release > .6f && i >= 2)
                {
                    var dir = j == 0 ? new Vector3(1.37f, -.89f, .18f) : j == 1 ? new Vector3(.05f, -1f, .06f) : new Vector3(-.84f, -.53f, -.18f);
                    q = Contact(q, palm * ArsenalCurves.Turn(-21f, -6f, 91f).Inverse * dir, ArsenalCurves.Ease(release, .6f, 1f));
                }
                Bone(arms, "finger_" + finger + "_" + j + suffix, at, q);
                float len = j == 0 ? (i == 1 ? 2.12f : i == 3 ? 1.5f : 1.75f) : (i == 3 ? .88f : 1.18f);
                at += q.Forward * len;
            }
        }
    }
}
