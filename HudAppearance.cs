using System.Numerics;
using SentinelCore.UI;

namespace SentinelPrism;

// Store only the original Prism selection in Settings. SentinelCore owns the
// per-character edits. Resolving a different renderer must never rewrite either.
internal sealed partial class Feature
{
    private IDisposable? hudSession;
    private Finish? publishedFinish;
    private string[] publishedGroups = [];
    private bool publishedReady;

    private void HudChanged()
    {
        dirty = true;
        listAt = 0;
    }

    private bool GroupEnabled(NativeGroup g) => g.Hud && hudSession != null
        ? HudStudio.For(g.Id).UsePrism : settings.Groups.Contains(g.Id);

    private void ReportPrism()
    {
        if (hudSession == null) return;
        var effective = Effective;
        bool ready = Enabled && !settings.PackOnly;
        if (publishedReady == ready && publishedFinish == effective && settings.Groups.SetEquals(publishedGroups))
            return;
        publishedGroups = settings.EnabledGroups;
        publishedFinish = effective;
        publishedReady = ready;
        HudStudio.ReportPrism(ready, publishedGroups, HudAppearance.Theme(effective));
    }
}

internal static class HudAppearance
{
    // Prism saves RRGGBB. ImGui uses AABBGGRR. Native alpha is an independent
    // multiplier so a hidden or partially faded game node stays that way.
    private static uint Swap(uint rgb) => ((rgb & 0xff) << 16) | (rgb & 0xff00) | ((rgb >> 16) & 0xff);
    private static uint ImColor(uint rgb) => Swap(rgb) | 0xff000000u;
    private static Vector3 ToRgb(uint packed) => Finish.Rgb(Swap(packed));

    internal static HudLook Theme(Finish f) => new()
    {
        Background = ImColor(f.Tint),
        Foreground = ImColor(f.Accent),
        Border = ImColor(f.Accent),
        Opacity = f.Opacity / 100f,
        Frost = f.Frost / 100f,
        Glass = f.Reflection / 100f,
        Glow = f.Hover / 100f,
        Rounding = f.Rounding / 5f,
        Thickness = f.Border / 50f
    };

    // Resolve once per change. The native PreDraw callback only looks up the
    // immutable style. Neither IPC nor config I/O belongs in the draw transaction.
    internal static NativeStyle Apply(NativeStyle original, Func<string, HudDecision> resolve)
    {
        var enabled = new List<string>();
        var looks = new Dictionary<string, HudLook>(StringComparer.Ordinal);
        foreach (var group in NativeCatalog.Groups)
        {
            if (!group.Hud)
            {
                if (Array.IndexOf(original.Groups, group.Id) >= 0) enabled.Add(group.Id);
                continue;
            }
            var choice = resolve(group.Id);
            if (!choice.UsePrism) continue;
            enabled.Add(group.Id);
            looks.Add(group.Id, choice.Look);
        }
        var current = original with { Groups = enabled.ToArray() };
        var styles = new Dictionary<string, NativeStyle>(StringComparer.Ordinal);
        foreach (var (id, look) in looks)
        {
            if (look.Background == null && look.Border == null && look.Opacity == null) continue;
            styles.Add(id, current with
            {
                HudOriginal = current,
                TintHudBorder = look.Border.HasValue,
                FadeHudBackground = look.Opacity.HasValue,
                Tint = look.Background is uint background ? ToRgb(background) : current.Tint,
                Accent = look.Border is uint border ? ToRgb(border) : current.Accent,
                Opacity = look.Opacity is float a && float.IsFinite(a) ? Math.Clamp(a, 0, 1) : current.Opacity
            });
        }
        return current with { HudStyles = styles };
    }
}
