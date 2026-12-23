using System.Numerics;

namespace SentinelPrism;

// ULD keeps the four corner quadrants together, the two horizontal
// edges together, the two vertical edges together and the middle alone.
// Paint in logical pixels so standard and high-resolution layouts agree.
// All artwork is generated here. No game files or captured pixels are read.
internal static class WindowTiles
{
    internal const int FileCount = 50;

    private readonly record struct Layout(string Stem, int Height, int MiddleWidth, int MiddleHeight,
        bool Focus = false, bool Compact = false);

    private static readonly Layout[] Layouts =
    [
        new("windowa_bgnormal", 96, 32, 32),
        new("windowa_bgselected", 96, 32, 32, Focus: true),
        new("windowpvp_bgnormal", 96, 32, 32),
        new("windowpvp_bgselected", 96, 32, 32, Focus: true),
        new("windowf_bgnormal", 96, 32, 32),
        new("windowh_bg", 32, 16, 8, Compact: true)
    ];

    private static readonly string[] Parts = ["corner", "h", "v", "hv"];

    internal static IEnumerable<(string Path, int Width, int Height, byte[] Pixels)> Render(NativeStyle style)
    {
        var material = new Material(style);
        for (int scale = 1; scale <= 2; ++scale)
        {
            string suffix = scale == 2 ? "_hr1.tex" : ".tex";
            foreach (var frame in Layouts)
            foreach (string part in Parts)
            {
                bool sides = part is "corner" or "v";
                bool ends = part is "corner" or "h";
                int width = scale * (sides ? 32 : frame.MiddleWidth);
                int height = scale * (ends ? frame.Height : frame.MiddleHeight);
                var data = new byte[width * height * 4];
                for (int y = 0; y < height; ++y)
                {
                    float top = ends ? (y + .5f) / scale : 128;
                    float bottom = ends ? (height - y - .5f) / scale : 128;
                    for (int x = 0; x < width; ++x)
                    {
                        float side = sides ? (Math.Min(x, width - 1 - x) + .5f) / scale : 128;
                        var pixel = material.Shade(side, top, bottom, scale, frame.Compact, frame.Focus);
                        int i = 4 * (y * width + x);
                        data[i] = Channel(pixel.X);
                        data[i + 1] = Channel(pixel.Y);
                        data[i + 2] = Channel(pixel.Z);
                        data[i + 3] = Channel(pixel.W);
                    }
                }
                yield return ($"ui/uld/{frame.Stem}_{part}{suffix}", width, height, data);
            }

            // This separate image stretches a 24-by-24 inset across the
            // window. Its old square edge would cover the new rounded face.
            int w = 32 * scale, h = 28 * scale;
            yield return ("ui/uld/windowa_gradation" + suffix, w, h, new byte[w * h * 4]);
        }
    }

    private static byte Channel(float x) => (byte)(GlassAtlas.Clamp(x) * 255 + .5f);

    private readonly struct Material
    {
        private readonly Vector3 body, accent, ice;
        private readonly float alpha, radius, gloss, border, shadow;

        internal Material(NativeStyle style)
        {
            accent = GlassAtlas.Color(style.Accent);
            ice = Vector3.Lerp(Vector3.One, accent, .15f);
            float grade = .55f + .15f * Math.Clamp(style.Quality, 0, 3);
            float contrast = GlassAtlas.Clamp(style.Contrast);
            float frost = GlassAtlas.Clamp(style.Frost);
            var tint = Vector3.Lerp(GlassAtlas.Color(style.Tint), accent, .055f);
            var gray = new Vector3(Luma(tint));
            var color = Vector3.Lerp(gray, tint, GlassAtlas.Clamp(style.Saturation) * 1.18f);
            color = Vector3.Max(Vector3.Zero, color * (.91f - .44f * contrast)) + ice * (.047f * frost);
            // Native window text is generally light, even with a pale custom tint.
            body = color * Math.Min(1, .35f / Math.Max(.01f, Luma(color)));
            alpha = Math.Clamp(GlassAtlas.Clamp(style.Opacity, .85f), .35f, 1);
            radius = 11.75f * GlassAtlas.Clamp(style.Rounding);
            gloss = grade * GlassAtlas.Clamp(style.Reflection);
            border = GlassAtlas.Clamp(style.Border);
            shadow = GlassAtlas.Clamp(style.Shadow);
        }

        private static float Luma(Vector3 rgb) => Vector3.Dot(rgb, new Vector3(.213f, .715f, .072f));

        // A finite falloff matters. The final pixels of every slice must
        // meet an exactly flat colour at each seam even when the game tiles it.
        private static float Fade(float distance, float length)
        {
            float t = Math.Clamp(1 - distance / length, 0, 1);
            return t * t * (3 - 2 * t);
        }

        internal Vector4 Shade(float side, float top, float bottom, int scale, bool compact, bool focus)
        {
            float x = side - 2f, y = Math.Min(top - 2f, bottom - 3f);
            var q = new Vector2(radius - x, radius - y);
            float d = radius - Vector2.Max(q, Vector2.Zero).Length() - Math.Min(0, Math.Max(q.X, q.Y));
            float coverage = GlassAtlas.Clamp(.5f + d * scale);
            float rim = Fade(Math.Abs(d - .63f), 1.15f);
            float bevel = Fade(Math.Max(0, d), 5.5f);
            float crest = Fade(top, compact ? 14 : 30);
            float baseShade = Fade(bottom, compact ? 14 : 23);

            // The focus texture is composited over the normal texture.
            // Empty centres prevent the opacity from doubling on selection.
            if (focus)
            {
                float light = coverage * Math.Max(rim, .26f * bevel) * (.48f + .52f * border);
                if (light <= 0) return default;
                return new Vector4(Vector3.Lerp(accent, ice, .14f + .52f * crest), light);
            }
            if (coverage <= 0)
            {
                float cast = .38f * shadow * Fade(-d, 2.25f) * (.35f + .65f * baseShade);
                return cast <= 0 ? default : new Vector4(body * .16f, cast);
            }

            float glint = Fade(Math.Abs(top - 4.3f), 2.2f);
            float shine = gloss * (.095f * crest + .10f * glint + .12f * bevel * crest);
            float shade = shadow * (.09f * baseShade + .33f * bevel * (1 - crest));
            var fill = body * (1 - shade) + accent * (.044f * crest + .033f * bevel);
            float reflection = GlassAtlas.Clamp(shine + border * rim * (.63f + .28f * crest));
            var rgb = Vector3.Lerp(fill, ice, reflection);
            return new Vector4(rgb, coverage * (alpha + (1 - alpha) * rim * border));
        }
    }
}
