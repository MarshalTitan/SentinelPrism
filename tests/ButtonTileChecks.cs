using SentinelPrism;

internal static class ButtonTileChecks
{
    internal static void Run()
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("ButtonA " + reason);
        }
        var style = new NativeStyle();
        Check(!ButtonTiles.Render(style with { Buttons = false }).Any(), "respects opt-out");
        var tiles = ButtonTiles.Render(style).ToArray();
        Check(tiles.Length == 2 && tiles[0].Path == "ui/uld/buttona.tex" &&
            tiles[1].Path == "ui/uld/buttona_hr1.tex", "only standard and high-resolution ButtonA");
        var plain = ButtonTiles.Render(style with { Reflection = 0 }).ToArray();
        foreach (int scale in new[] { 1, 2 })
        {
            var (_, width, height, rgba) = tiles[scale - 1];
            Check(width == scale * 100 && height == scale * 28 && rgba.Length == width * height * 4, "sheet bounds");
            Check(!rgba.AsSpan().SequenceEqual(plain[scale - 1].Pixels), "reflection follows the selected finish");
            for (int y = 0; y < height; ++y)
            for (int x = 0; x < width; ++x)
            {
                int alpha = rgba[(y * width + x) * 4 + 3];
                if (x < 4 * scale || x >= 96 * scale || y < 3 * scale || y >= 21 * scale)
                    Check(alpha == 0, "transparent gutters");
                if (x >= 16 * scale && x < 84 * scale && y >= 4 * scale && y < 20 * scale)
                    Check(alpha >= 225, "continuous stretch region");
            }
            Check(rgba[(3 * scale * width + 4 * scale) * 4 + 3] == 0, "rounded fixed caps");
            Check(TexWriter.Encode(width, height, rgba).Length == 80 + rgba.Length, "TEX payload");
        }
        Console.WriteLine("PASS ButtonA fixed caps, stretch region, opt-out and two native texture sizes");
    }
}
