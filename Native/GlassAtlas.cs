using System.Numerics;

namespace SentinelPrism;

// Original straight-alpha artwork generated once per appearance. Nothing here
// reads the back buffer. The live scene is visible through native alpha blending.
internal static class GlassAtlas
{
    internal enum Surface { Window, Panel, Button, Selected, Tooltip, Inactive, Row, Paper, Clear, ButtonShine, SelectedShine, InactiveShine, MapEdge,
        Stepper, StepperShine, AchievementTrack, AchievementFill, ChatButton, ChatButtonShine, DisciplineCombat, DisciplineTrade, DisciplineRim, Count }

    public static byte[] Render(NativeStyle style, int width, int height, bool button) =>
        Render(style, width, height, button ? Surface.Button : Surface.Window);

    internal static float Clamp(float x, float fallback = 0) =>
        float.IsFinite(x) ? Math.Clamp(x, 0, 1) : fallback;

    internal static Vector3 Color(Vector3 v) => new(Clamp(v.X), Clamp(v.Y), Clamp(v.Z));

    internal static bool IsControl(Surface kind) =>
        kind is Surface.Button or Surface.Selected or Surface.Inactive or Surface.Row
            or Surface.ButtonShine or Surface.SelectedShine or Surface.InactiveShine or Surface.Stepper or Surface.StepperShine
            or Surface.ChatButton or Surface.ChatButtonShine or Surface.DisciplineCombat or Surface.DisciplineTrade or Surface.DisciplineRim;

    internal static Surface Highlight(Surface kind, float glow, NativeStyle style)
        => glow < .045f || style.Reflection <= 0 || style.Hover <= 0 ? kind : kind switch
        {
            Surface.Button => Surface.ButtonShine,
            Surface.Stepper => Surface.StepperShine,
            Surface.ChatButton => Surface.ChatButtonShine,
            Surface.Selected => Surface.SelectedShine,
            Surface.Inactive => Surface.InactiveShine,
            _ => kind,
        };

    internal static float Radius(NativeStyle style, int width, int height, bool button)
        => Math.Min(Math.Min(width, height) * .5f - 1, (button ? 15 : 19) * Clamp(style.Rounding));

    // Shared with the bounded caption check. This is a material estimate,
    // before reflections, native transparency and the scene behind the window.
    internal static Vector3 BaseTint(NativeStyle style, Surface surface)
    {
        var color = Vector3.Lerp(Color(style.Tint), Color(style.Accent),
            surface == Surface.Selected ? .92f : IsControl(surface) ? .26f : .04f);
        var gray = new Vector3(Vector3.Dot(color, new Vector3(.213f, .715f, .072f)));
        color = Vector3.Lerp(gray, color, Clamp(style.Saturation) * 1.22f);
        return color * ((1 - Clamp(style.Contrast) * .49f) * (surface switch
        {
            Surface.Tooltip => .54f, Surface.Panel => .82f, Surface.Selected => 1.25f, _ => 1f
        }));
    }

    internal static Vector3 InactiveTint(NativeStyle style) =>
        new Vector3(.023f, .055f, .119f) + BaseTint(style,Surface.Inactive) * .13f;

    internal static byte[] Render(NativeStyle style, int width, int height, Surface surface)
    {
        if (width is < 8 or > 2048 || height is < 8 or > 2048)
            throw new ArgumentOutOfRangeException(nameof(width));
        var pixels = new byte[width * height * 4];
        if (surface == Surface.Clear) return pixels;
        if (surface == Surface.DisciplineRim)
        {
            // The native switch may draw its outer frame after the lettering.
            // No interior pixels are allowed on this foreground layer.
            var framePixels = Render(style, width, height, Surface.Inactive);
            for (int y = 1; y < height - 1; ++y)
                Array.Clear(framePixels, (y * width + 1) * 4, (width - 2) * 4);
            return framePixels;
        }
        if (surface is Surface.DisciplineCombat or Surface.DisciplineTrade)
        {
            // Use only the top and bottom rules of the themed tabs. A native
            // frame may draw last, even over a separate selection indicator.
            // Transparent black also avoids colour bleed with filtered edges.
            int left = width / 2;
            bool combat = surface == Surface.DisciplineCombat;
            for (int halfIndex = 0; halfIndex < 2; ++halfIndex)
            {
                int offset = halfIndex == 0 ? 0 : left;
                int span = halfIndex == 0 ? left : width - left;
                int sourceWidth = Math.Max(8, span);
                var face = Render(style, sourceWidth, height, (halfIndex == 0) == combat ? Surface.Selected : Surface.Inactive);
                int edgeRows = Math.Min(2, height / 4);
                for (int row = 0; row < edgeRows; row++)
                {
                    int lower = height - 1 - row;
                    Buffer.BlockCopy(face, row * sourceWidth * 4, pixels, (row * width + offset) * 4, span * 4);
                    Buffer.BlockCopy(face, lower * sourceWidth * 4, pixels, (lower * width + offset) * 4, span * 4);
                }
            }
            return pixels;
        }
        if (surface is Surface.Stepper or Surface.StepperShine or Surface.ChatButton or Surface.ChatButtonShine)
        {
            // Transparent pixels supply the gutter. Hitboxes, ULD offsets,
            // scaling and labels remain entirely under the game's control.
            int pad = Math.Min(width,height) >= 32 ? 4 : 2;
            if (surface is Surface.ChatButton or Surface.ChatButtonShine && Math.Min(width,height) >= 32) pad = 5;
            if (Math.Min(width,height) < 12) pad = 0;
            int w = width - 2 * pad, h = height - 2 * pad;
            var face = Render(style with { Rounding = .23f }, w, h,
                surface is Surface.Stepper or Surface.ChatButton ? Surface.Button : Surface.ButtonShine);
            for (int y = 0; y < h; y++)
                Buffer.BlockCopy(face, y*w*4, pixels, ((y+pad)*width+pad)*4, w*4);
            return pixels;
        }
        if (surface is Surface.AchievementTrack or Surface.AchievementFill)
        {
            // An opaque, dark channel is legible on both parchment and glass.
            // Bound both extremes of a custom accent independently of window alpha.
            bool active = surface == Surface.AchievementFill;
            var tone = active ? Vector3.Lerp(new(.29f,.74f,.79f), Color(style.Accent), .26f)
                : new Vector3(.07f,.11f,.15f) + Color(style.Tint)*.045f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int edge = Math.Min(Math.Min(x, width-1-x), Math.Min(y, height-1-y));
                float factor = edge==0 ? .84f : y==1 ? 1.06f : 1f;
                int i = (y*width+x)*4;
                pixels[i]=Byte(tone.X*factor);
                pixels[i+1]=Byte(tone.Y*factor);
                pixels[i+2]=Byte(tone.Z*factor);
                int corner = Math.Min(x,width-1-x)+Math.Min(y,height-1-y);
                pixels[i+3] = (byte)(corner<2 ? 0 : corner==2 ? 148 : 255);
            }
            return pixels;
        }
        bool hot = surface is Surface.ButtonShine or Surface.SelectedShine or Surface.InactiveShine;
        surface = surface switch
        {
            Surface.ButtonShine => Surface.Button, Surface.SelectedShine => Surface.Selected,
            Surface.InactiveShine => Surface.Inactive, _ => surface
        };
        var selected = surface == Surface.Selected;
        var button = IsControl(surface);
        var quality = Math.Clamp(style.Quality, 0, 3);
        var frost = Clamp(style.Frost);
        var opacity = Math.Clamp(Clamp(style.Opacity, .85f), .35f, 1);
        var shadow = Clamp(style.Shadow);
        var rim = Clamp(style.Border);
        var shine = Clamp(style.Reflection);
        var hue = Color(style.Tint);
        var accent = Color(style.Accent);
        var color = BaseTint(style, surface);
        if (surface == Surface.Tooltip)
        {
            opacity = Math.Max(opacity, .97f);
            color = Vector3.Min(color * .84f, new(.13f, .18f, .26f));
        }
        if (surface == Surface.Button) opacity = Math.Max(opacity, .92f);
        if (surface == Surface.Panel && opacity < 1f) opacity *= .74f;
        if (selected || surface is Surface.Inactive or Surface.Paper or Surface.Row)
            opacity = Math.Max(opacity, surface == Surface.Paper ? .98f : .94f);
        // Preserve the game's dark type on book and PvP pages. The selected
        // tab has a light floor even when the user has a black accent.
        if (selected) color = Vector3.Lerp(new(.11f, .47f, .87f), accent, .41f) + new Vector3(.035f);
        if (surface == Surface.Inactive) color = InactiveTint(style);
        if (surface == Surface.Row) color *= .57f;
        var radius = Radius(style, width, height, button);
        var half = new Vector2(width, height) * .5f;
        var ice = Vector3.Lerp(Vector3.One, accent, .1f);
        var grade = quality switch { 0 => .3f, 1 => .72f, 2 => .91f, _ => 1f };
        for (var y = 0; y < height; ++y)
        {
            float v = y / (height - 1f);
            float gleam = shine * (.13f * MathF.Pow(1 - v, 5) + .34f * MathF.Exp(-y * .45f));
            for (var x = 0; x < width; ++x)
            {
                var d = Vector2.Abs(new Vector2(x + .5f, y + .5f) - half) - (half - new Vector2(radius));
                float inside = radius - Vector2.Max(d, Vector2.Zero).Length() - Math.Min(Math.Max(d.X, d.Y), 0);
                if (inside < -.5f || surface == Surface.MapEdge && inside > 3.5f) continue;
                float u = x / (width - 1f);
                float edge = MathF.Exp(-Math.Abs(inside - .72f) * 1.8f);
                float bevel = MathF.Exp(-Math.Max(0, inside) * .29f);
                float lower = Math.Max(0, v - .2f);
                float light = gleam + (1 - v) * bevel * .12f * shine;
                var fill = color * (1.12f - v * .24f);
                if (quality >= 1)
                {
                    // Two broad colour lobes, plus fine deterministic frost. No
                    // shimmer between frames or unbounded per-window texture work.
                    float a = Math.Max(0, 1 - 1.6f * (u * u + v * v));
                    float b = Math.Max(0, 1 - 2 * ((1 - u) * (1 - u) + (v - .42f) * (v - .42f)));
                    fill += .13f * grade * (a * accent + b * new Vector3(hue.Z, hue.X * .2f, hue.Y));
                    uint noise = unchecked((uint)(x * 374761393 + y * 668265263));
                    noise = unchecked((noise ^ (noise >> 13)) * 1274126177u);
                    light += frost * (.048f + ((noise & 255) / 255f - .5f) * .03f);
                }
                if (quality >= 2)
                {
                    float band = v - .18f - .26f * u;
                    light += shine * .057f * MathF.Exp(-band * band * 26f);
                    if (quality == 3) fill += accent * (.25f * shine * bevel * v);
                }
                fill *= 1 - .59f * shadow * lower * bevel;
                fill = Vector3.Lerp(fill, ice, Clamp(grade * light + rim * edge * (1.4f - .74f * v)));
                if (surface == Surface.Inactive)
                    fill = Vector3.Lerp(color, fill, .32f);
                if (surface == Surface.Paper)
                {
                    var paper = Vector3.Lerp(new(.82f, .91f, 1), Vector3.One, (1 - v) * .62f);
                    fill = Vector3.Lerp(paper, fill, .09f + .24f * edge);
                }
                if (selected)
                {
                    // Keep the centre legible under white type. The contrasting
                    // double rule survives a reduced UI scale and dark presets.
                    fill = Vector3.Min(fill, new(.28f, .55f, .89f));
                    if (y >= height - 4 && x >= radius && x < width - radius)
                        fill = y == height - 4 ? new(.03f, .14f, .32f) : ice;
                    else fill = Vector3.Lerp(fill, ice, edge * .95f);
                }
                if (button && surface != Surface.Row && (!selected || y < height - 4))
                {
                    // A rounded upper reflection and a concave bottom shadow.
                    // The hover plate has a second glint. All states are cached.
                    float arc = 4 * u * (1 - u);
                    float cap = Math.Clamp((.27f + .085f * arc - v) * 17, 0, 1);
                    float crest = v - .115f - .045f * arc;
                    float spec = MathF.Exp(-crest * crest * 470) * (.44f + .56f * arc);
                    float gain = hot ? .32f * Clamp(style.Hover) : 0;
                    float depth = Math.Max(0, v - .51f) * .82f * shadow;
                    fill *= 1 - depth;
                    float gloss = (.12f * cap + .13f * spec + gain * (cap + spec + .32f * edge)) * shine;
                    fill = Vector3.Lerp(fill, ice, Clamp(gloss));
                    if (v > .31f && v < .76f && inside > 2)
                        fill = Vector3.Min(fill, selected ? new(.29f,.55f,.91f) : new(.34f,.43f,.59f));
                }
                int i = (y * width + x) * 4;
                pixels[i] = Byte(fill.X);
                pixels[i + 1] = Byte(fill.Y);
                pixels[i + 2] = Byte(fill.Z);
                pixels[i + 3] = Byte(Clamp(inside + .5f) * (opacity + (1 - opacity) * edge * rim));
            }
        }
        return pixels;
    }

    private static byte Byte(float x) => (byte)(Clamp(x) * 255f + .5f);
}
