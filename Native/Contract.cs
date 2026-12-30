using System.Numerics;

namespace SentinelPrism;

internal sealed record NativeGroup(string Id, string Name, bool Hud, params string[] Addons);

// All colours and effect amounts are normalized, except for the quality index and interval.
internal sealed record NativeStyle
{
    internal IReadOnlyDictionary<string, NativeStyle>? HudStyles { get; init; }
    internal NativeStyle? HudOriginal { get; init; }
    internal bool TintHudBorder { get; init; }
    internal bool FadeHudBackground { get; init; }
    internal NativeStyle ForGroup(string id) =>
        HudStyles != null && HudStyles.TryGetValue(id, out var custom) ? custom : this;
    public bool Enabled { get; init; }
    public bool PackOnly { get; init; }
    public string[] Groups { get; init; } = [];
    public int Quality { get; init; } = 1; // 0 through 3, no camera sampling
    public Vector3 Tint { get; init; } = new(.29f, .38f, .77f);
    public Vector3 Accent { get; init; } = new(.06f, .60f, 1f);
    public float Opacity { get; init; } = .85f;
    public float Frost { get; init; } = .5f;
    public float Border { get; init; } = .5f;
    public float Contrast { get; init; } = .4f;
    public float Reflection { get; init; } = .65f;
    public float Shadow { get; init; } = .5f;
    public float Rounding { get; init; } = .85f;
    public float Hover { get; init; } = .55f;
    public float Saturation { get; init; } = .75f;
    public float Speed { get; init; } = 1f;
    public bool ReducedMotion { get; init; }
    public bool Buttons { get; init; } = true;
    public bool JobIcons { get; init; } = true;
    public bool Icons { get; init; } = true;
    public bool ReadableText { get; init; } = true;
    public bool StrongText { get; init; }
    public bool Tabs { get; init; } = true;
    public bool Rails { get; init; } = true;
    public bool Checks { get; init; } = true;
    public bool Panels { get; init; } = true;
    public int IntervalMs { get; init; } = 160;
}

internal readonly record struct NativeStats(
    bool Compatible, string Status, int Windows, int Nodes, int Conflicts, double ScanMs, double PeakMs, long Scans,
    long TextureBytes = 0);

internal readonly record struct NativeGroupStats(int Windows, int Nodes, int Conflicts, long Scans, string Status);
