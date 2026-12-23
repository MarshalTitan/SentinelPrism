using System.Numerics;
using SentinelPrism;

internal static class WindowTileChecks
{
    internal static void Run()
    {
        int checks = 0;
        void Check(bool ok, string why)
        {
            ++checks;
            if (!ok) throw new InvalidOperationException("Window tiles " + why);
        }

        var style = new NativeStyle { Opacity = .74f, Rounding = 1, Border = .9f, Shadow = .8f, Quality = 3 };
        var tiles = WindowTiles.Render(style).ToDictionary(x => x.Path, StringComparer.OrdinalIgnoreCase);
        Check(tiles.Count == 50 && tiles.Count == WindowTiles.FileCount, "unique target count");
        foreach (var copy in WindowTiles.Render(style))
        {
            Check(tiles[copy.Path].Pixels.AsSpan().SequenceEqual(copy.Pixels), "repeatability " + copy.Path);
            Check(copy.Path == copy.Path.ToLowerInvariant() && copy.Path.StartsWith("ui/uld/", StringComparison.Ordinal)
                && copy.Pixels.Length == 4 * copy.Width * copy.Height, "RGBA and canonical path " + copy.Path);
        }

        foreach (int scale in new[] { 1, 2 })
        {
            string suffix = scale == 1 ? ".tex" : "_hr1.tex";
            var gradient = tiles["ui/uld/windowa_gradation" + suffix];
            Check(gradient.Width == 32 * scale && gradient.Height == 28 * scale &&
                gradient.Pixels.All(x => x == 0), "clear gradient");
            foreach (string stem in new[] { "windowa_bgnormal", "windowa_bgselected", "windowpvp_bgnormal",
                "windowpvp_bgselected", "windowf_bgnormal", "windowh_bg" })
            {
                bool compact = stem == "windowh_bg";
                bool focus = stem.EndsWith("selected", StringComparison.Ordinal);
                string path = "ui/uld/" + stem + "_";
                var c = tiles[path + "corner" + suffix];
                var h = tiles[path + "h" + suffix];
                var v = tiles[path + "v" + suffix];
                var m = tiles[path + "hv" + suffix];
                int w = 32 * scale, height = (compact ? 32 : 96) * scale;
                int mw = (compact ? 16 : 32) * scale, mh = (compact ? 8 : 32) * scale;
                int split = (compact ? 16 : 64) * scale;
                Check(c.Width == w && c.Height == height && h.Width == mw && h.Height == height &&
                    v.Width == w && v.Height == mh && m.Width == mw && m.Height == mh, "sheet geometry " + stem);
                Check(c.Pixels[3] == 0 && c.Pixels[^1] == 0, "rounded exterior " + stem);
                Check(c.Pixels.Where((_, i) => i % 4 == 3).Any(a => a > 100), "visible corner " + stem);
                Check(focus ? m.Pixels.All(x => x == 0) : m.Pixels[3] == 189, "single face alpha " + stem);

                // Reassemble the nine ULD subregions conceptually. Compare
                // adjacent pixels at both ends of each join, at both scales.
                static uint Pixel(byte[] data, int width, int x, int y) =>
                    BitConverter.ToUInt32(data, (y * width + x) * 4);
                uint middle = Pixel(m.Pixels, mw, 0, 0);
                bool seamless = true;
                for (int y = 0; y < height; y++)
                {
                    uint left = Pixel(c.Pixels, w, w / 2 - 1, y);
                    uint right = Pixel(c.Pixels, w, w / 2, y);
                    seamless &= left == right;
                    for (int x = 0; x < mw; ++x)
                        seamless &= Pixel(h.Pixels, mw, x, y) == left;
                }
                for (int x = 0; x < w; ++x)
                {
                    uint top = Pixel(c.Pixels, w, x, split - 1);
                    uint bottom = Pixel(c.Pixels, w, x, split);
                    seamless &= top == bottom;
                    for (int y = 0; y < mh; ++y)
                        seamless &= Pixel(v.Pixels, w, x, y) == top;
                }
                for (int x = 0; x < mw; x++)
                {
                    seamless &= Pixel(h.Pixels, mw, x, split - 1) == middle &&
                        Pixel(h.Pixels, mw, x, split) == middle;
                    for (int y = 0; y < mh; y++) seamless &= Pixel(m.Pixels, mw, x, y) == middle;
                }
                for (int y = 0; y < mh; y++)
                    seamless &= Pixel(v.Pixels, w, w / 2 - 1, y) == middle &&
                        Pixel(v.Pixels, w, w / 2, y) == middle;
                Check(seamless, "tile seams " + stem + suffix);
            }
        }

        var custom = WindowTiles.Render(style with { Tint = new Vector3(.4f, .7f, .1f), Rounding = 0,
            Opacity = 1, Reflection = 0, Border = .1f }).ToDictionary(x => x.Path);
        const string face = "ui/uld/windowa_bgnormal_hv_hr1.tex";
        Check(custom[face].Pixels[3] == 255 && !custom[face].Pixels.AsSpan(0, 3)
            .SequenceEqual(tiles[face].Pixels.AsSpan(0, 3)), "custom tint and opacity");
        const string corner = "ui/uld/windowa_bgnormal_corner_hr1.tex";
        int sample = (7 * custom[corner].Width + 6) * 4 + 3;
        Check(custom[corner].Pixels[sample] > tiles[corner].Pixels[sample], "rounding profile");
        Console.WriteLine($"Prism window tile checks passed for {tiles.Count} native textures ({checks} assertions)");
    }
}
