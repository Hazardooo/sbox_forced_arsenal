// Shared constants, animation curves, and arm IK presets for Forced Arsenal.
public static class AttachmentSlot
{
    public const int None = 0;
    public const int Optic = 1;
    public const int Suppressor = 2;

    public static bool IsValid(int slot) => slot == Optic || slot == Suppressor;
    public static bool Has(int mask, int slot) => (mask & slot) != 0;
}

public static class ArsenalLoc
{
    private static readonly Sandbox.UI.Label resolver = new Sandbox.UI.Label();

    public static string Phrase(string key)
    {
        resolver.Text = "#" + key;
        return resolver.Text;
    }

    public static string Resolve(string text)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '#') return text;
        resolver.Text = text;
        return resolver.Text;
    }
}

public static class ArsenalCurves
{
    public static float Ease(float t, float a, float b)
    {
        float v = Math.Clamp((t - a) / (b - a), 0f, 1f);
        return v * v * (3f - 2f * v);
    }

    public static float Pulse(float t, float riseA, float riseB, float fallA, float fallB)
    {
        return Ease(t, riseA, riseB) - Ease(t, fallA, fallB);
    }

    // Fast mechanical ease-out (1 - (1 - u)^3) for recoil, slide snap, and mag release.
    public static float Impulse(float u)
    {
        float left = 1f - Math.Clamp(u, 0f, 1f);
        return 1f - left * left * left;
    }

    // Damped spring with one small overshoot, settling cleanly at u = 1.
    public static float Settle(float u)
    {
        u = Math.Clamp(u, 0f, 1f);
        return 1f - MathF.Exp(-6f * u) * (MathF.Cos(6f * u) + MathF.Sin(6f * u)) * (1f - Ease(u, .76f, 1f));
    }

    public static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    public static Rotation Turn(float pitch, float yaw, float roll) => Rotation.From(new Angles(pitch, yaw, roll));
}

public sealed class ArmIkConfig
{
    public readonly Vector3 Shoulder;
    public readonly Vector3 ElbowPole;
    public readonly float UpperLength;
    public readonly float LowerLength;

    public ArmIkConfig(Vector3 shoulder, Vector3 elbowPole, float upperLength = 10.95f, float lowerLength = 10.36f)
    {
        Shoulder = shoulder;
        ElbowPole = elbowPole;
        UpperLength = upperLength;
        LowerLength = lowerLength;
    }

    // Measured directly from the stock s&box M4A1 viewmodel idle rig.
    public static readonly ArmIkConfig StockLeft = new ArmIkConfig(new Vector3(-.44f, 2.96f, -7.15f), new Vector3(.204f, .435f, -.877f));
    public static readonly ArmIkConfig StockRight = new ArmIkConfig(new Vector3(-8.81f, .20f, -5.02f), new Vector3(-.372f, -.717f, -.590f));
}
