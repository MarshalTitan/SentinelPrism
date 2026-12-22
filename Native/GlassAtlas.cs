using System.Numerics;

namespace SentinelPrism;

// Original straight-alpha artwork generated once per appearance. Nothing here
// reads the back buffer. The live scene is visible through native alpha blending.
internal static class GlassAtlas
{
    internal enum Surface { Window, Panel, Button, Selected, Tooltip, Count }

    public static byte[] Render(NativeStyle style, int width, int height, bool button) =>
        Render(style, width, height, button ? Surface.Button : Surface.Window);

    internal static float Clamp(float x, float fallback = 0) =>
        float.IsFinite(x) ? Math.Clamp(x, 0, 1) : fallback;

    internal static Vector3 Color(Vector3 v) => new(Clamp(v.X), Clamp(v.Y), Clamp(v.Z));

    internal static float Radius(NativeStyle style, int width, int height, bool button)
        => Math.Min(Math.Min(width, height) * .5f - 1, (button ? 11 : 17) * Clamp(style.Rounding));

    internal static byte[] Render(NativeStyle style, int width, int height, Surface surface)
    {
        if (width is < 8 or > 2048 || height is < 8 or > 2048)
            throw new ArgumentOutOfRangeException(nameof(width));
        var pixels = new byte[width * height * 4];
        var selected = surface == Surface.Selected;
        var button = surface == Surface.Button || selected;
        var quality = Math.Clamp(style.Quality, 0, 3);
        var frost = Clamp(style.Frost);
        var contrast = Clamp(style.Contrast);
        var opacity = Math.Clamp(Clamp(style.Opacity, .85f), .35f, 1);
        var shadow = Clamp(style.Shadow);
        var rim = Clamp(style.Border);
        var shine = Clamp(style.Reflection);
        var hue = Color(style.Tint);
        var accent = Color(style.Accent);
        var color = Vector3.Lerp(hue, accent, selected ? .92f : button ? .26f : .04f);
        var gray = new Vector3(Vector3.Dot(color, new Vector3(.213f, .715f, .072f)));
        color = Vector3.Lerp(gray, color, Clamp(style.Saturation) * 1.22f);
        color *= (1 - contrast * .49f) * (surface switch
        {
            Surface.Tooltip => .54f, Surface.Panel => .82f, Surface.Selected => 1.25f, _ => 1f
        });
        if (surface == Surface.Tooltip) opacity = Math.Max(opacity, .92f);
        if (surface == Surface.Panel) opacity *= .74f;
        if (selected) opacity = Math.Max(opacity, .9f);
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
                if (inside < -.5f) continue;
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
