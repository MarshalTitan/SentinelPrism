namespace SentinelPrism;

// MainCommand_Icon has a clear leading slot, seven category faces and a
// half-width status slot. MainCommandCategory_Icon is three columns wide.
// Only slot geometry is shared with the client. The source is Prism's atlas.
internal static class MenuTiles
{
    internal static int Category(int index) => index switch
    {
        >= 0 and < 7 => 43 + index,
        7 => IconArt.CompanionOrders, // Companion
        8 => IconArt.SquadronOrders, // Squadron orders
        9 => IconArt.PetOrders, // Pet orders
        _ => -1
    };

    internal static IEnumerable<(string Path, int Width, int Height, byte[] Pixels)> Render(byte[] sheet)
    {
        if (sheet.Length != IconArt.Width * IconArt.Height * 4)
            throw new ArgumentException("Expected the complete Prism glyph atlas", nameof(sheet));
        for (int scale = 1; scale <= 2; scale++)
        {
            int step = 32 * scale;
            var bar = new byte[272 * scale * step * 4];
            var grid = new byte[96 * scale * 128 * scale * 4];
            for (int i = 0; i < 10; ++i)
            {
                int cell = Category(i);
                if (i < 7) Place(sheet, cell, bar, 272 * scale, i + 1, 0, 28 * scale, step);
                Place(sheet, cell, grid, 96 * scale, i % 3, i / 3, 24 * scale, step);
            }
            // The client positions this mark independently when a menu has
            // new content. Paint a small gold diamond in that crop only.
            for (int y = 5 * scale; y < 13 * scale; ++y)
            for (int x = 258 * scale; x < 266 * scale; ++x)
            {
                float d = (Math.Abs(x + .5f - 262 * scale) + Math.Abs(y + .5f - 9 * scale)) / scale;
                if (d > 3.5f) continue;
                int p = (y * 272 * scale + x) * 4;
                bar[p] = 255;
                bar[p+1] = (byte)(d <= 1.5f ? 253 : 174);
                bar[p+2] = (byte)(d <= 1.5f ? 207 : 37);
                bar[p+3] = 255;
            }
            string suffix = scale == 1 ? ".tex" : "_hr1.tex";
            yield return ("ui/uld/maincommand_icon" + suffix, 272 * scale, step, bar);
            yield return ("ui/uld/maincommandcategory_icon" + suffix, 96 * scale, 128 * scale, grid);
        }
    }

    private static void Place(byte[] sheet, int cell, byte[] dst, int width, int col, int row, int size, int step)
    {
        const int side = IconArt.Size;
        int src = (cell / IconArt.Columns * IconArt.Width + cell % IconArt.Columns) * side * 4;
        int x0 = col * step + (step - size) / 2, y0 = row * step + (step - size) / 2;
        // Clamp sampling to one cell so neighboring glyphs cannot bleed in.
        for (int y = 0; y < size; ++y)
        for (int x = 0; x < size; ++x)
        {
            float u = Math.Clamp((x + .5f) * side / size - .5f, 0, side - 1);
            float v = Math.Clamp((y + .5f) * side / size - .5f, 0, side - 1);
            int a = (int)u, b = (int)v;
            int p = src + (b * IconArt.Width + a) * 4;
            int right = a < side - 1 ? 4 : 0, down = b < side - 1 ? IconArt.Width * 4 : 0;
            int target = ((y0 + y) * width + x0 + x) * 4;
            for (int c = 0; c < 4; ++c)
            {
                float above = sheet[p+c] + (sheet[p+c+right] - sheet[p+c]) * (u-a);
                float below = sheet[p+c+down] + (sheet[p+c+down+right] - sheet[p+c+down]) * (u-a);
                dst[target+c] = (byte)MathF.Round(above + (below-above) * (v-b));
            }
        }
    }
}
