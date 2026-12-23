using SentinelPrism;

internal static class MenuTileChecks
{
    public static void Run()
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException("Menu pack " + why);
        }
        int[] ids = [43,44,45,46,47,48,49,IconArt.CompanionOrders,IconArt.SquadronOrders,IconArt.PetOrders];
        Check(ids.Distinct().Count() == 10 && MenuTiles.Category(-1) == -1 && MenuTiles.Category(10) == -1, "category bounds");
        var sheet = IconArt.Render(new NativeStyle());
        var tiles = MenuTiles.Render(sheet).ToArray();
        Check(tiles.Length == 4, "both resolutions");
        // A unique flat ID per source cell verifies coordinates and padding
        // independently from the actual glyphs and their anti-aliased edges.
        for (int y = 0; y < IconArt.Height; ++y)
        for (int x = 0; x < IconArt.Width; ++x)
        {
            int p = (y * IconArt.Width + x) * 4;
            sheet[p] = (byte)(1 + y / IconArt.Size * IconArt.Columns + x / IconArt.Size);
            sheet[p+3] = 255;
        }
        var tagged = MenuTiles.Render(sheet).ToDictionary(t => t.Path);
        foreach (int scale in new[] { 1, 2 })
        foreach (bool bar in new[] { true, false })
        {
            string path = "ui/uld/" + (bar ? "maincommand_icon" : "maincommandcategory_icon") +
                (scale == 1 ? ".tex" : "_hr1.tex");
            var (_, width, height, data) = tiles.Single(t => t.Path == path);
            Check(width == (bar ? 272 : 96) * scale && height == (bar ? 32 : 128) * scale &&
                data.Length == width * height * 4, "dimensions " + path);
            var tags = tagged[path].Pixels;
            int step = 32 * scale, margin = (bar ? 2 : 4) * scale;
            for (int i = 0; i < (bar ? 7 : 10); ++i)
            {
                int center = (((bar ? 0 : i / 3) * step + step / 2) * width +
                    (bar ? i + 1 : i % 3) * step + step / 2) * 4;
                Check(MenuTiles.Category(i) == ids[i] && tags[center] == ids[i] + 1 && data[center+3] > 150, "slot " + i);
            }
            for (int y = 0; y < height; ++y)
            for (int x = 0; x < width; ++x)
            {
                int p = (y * width + x) * 4;
                if (bar && x >= 8 * step)
                {
                    if (Math.Abs(x + .5f - 262 * scale) + Math.Abs(y + .5f - 9 * scale) > 3.5f * scale)
                        Check(data[p+3] == 0, "badge crop");
                    continue;
                }
                if ((bar ? x < step : y / step * 3 + x / step >= 10) ||
                    x % step < margin || x % step >= step - margin || y % step < margin || y % step >= step - margin)
                    Check(data[p+3] == 0 && tags[p+3] == 0, "empty cells and gutters");
            }
            if (bar) Check(data[(9 * scale * width + 262 * scale) * 4 + 3] == 255, "new marker visible");
        }
        Console.WriteLine("PASS menu strip and category sheets, Orders, unused slots and notification badge at both resolutions");
    }
}
