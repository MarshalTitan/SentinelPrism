namespace SentinelPrism;

// ButtonA is a single 100 x 28 ULD face. Native controls stretch the
// centre between 16-pixel caps and apply their own hover and press state.
// ButtonA_Custom and the other sprite sheets have different layouts.
internal static class ButtonTiles
{
    internal static IEnumerable<(string Path, int Width, int Height, byte[] Pixels)> Render(NativeStyle style)
    {
        if (!style.Buttons) yield break;
        for (int scale = 1; scale <= 2; scale++)
        {
            int width = 100 * scale, height = 28 * scale;
            int left = 4 * scale, top = 3 * scale, w = 92 * scale, h = 18 * scale;
            var pixels = new byte[width * height * 4];
            // Keep the rounded ends inside both fixed caps. Leave the UV
            // gutters clear and generate the high-resolution artwork directly.
            float radius = GlassAtlas.Radius(style, 92, 18, true) * scale;
            var face = GlassAtlas.Render(style with { Rounding = Math.Min(1f, radius / 15f) },
                w, h, GlassAtlas.Surface.Button);
            for (int y = 0; y < h; ++y)
                Buffer.BlockCopy(face, y * w * 4, pixels, ((top + y) * width + left) * 4, w * 4);
            string path = scale == 1 ? "ui/uld/buttona.tex" : "ui/uld/buttona_hr1.tex";
            yield return (path, width, height, pixels);
        }
    }
}
