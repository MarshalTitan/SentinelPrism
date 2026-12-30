namespace SentinelPrism;

internal static unsafe partial class IconArt
{
    // These cells exist only in the live atlas. Packs, the gallery and all
    // non-chat controls continue using the original shared glyphs unchanged.
    private const int ChatKinds = 6;
    internal const int LiveCount = Count + 4 * ChatKinds;

    internal static int ChatCell(int cell, int extent)
    {
        if (extent is < 8 or > 40) return cell;
        int slot = cell switch
        {
            Plus => 0,
            Minus => 1,
            Cog => 2,
            69 => 3, // pin
            78 => 4, // novice network
            _ => cell == Command(26) ? 5 : -1 // close
        };
        if (slot < 0) return cell;
        // Most buttons need only 12.5% inset. Larger stock crops extend
        // beyond a 24-unit tab-bar pitch, so give those extra breathing room.
        return Count + (extent <= 24 ? 0 : extent <= 29 ? 1 : extent <= 35 ? 2 : 3) * ChatKinds + slot;
    }

    // Called once per requested texture on upload. A transparent gutter travels
    // with the artwork at any game UI scale. Node size, position, collision,
    // animation and the tooltip anchor are never touched.
    internal static void CopyLiveCell(ReadOnlySpan<byte> sheet, int id, Span<byte> tile)
    {
        if (id < Count)
        {
            CopyCell(sheet, id, tile);
            return;
        }
        if (id >= LiveCount || sheet.Length != Width * Height * 4 || tile.Length != Size * Size * 4)
            throw new ArgumentOutOfRangeException(nameof(id));
        int offset = id - Count;
        int original = (offset % ChatKinds) switch
        {
            0 => Plus, 1 => Minus, 2 => Cog, 3 => 69, 4 => 78, _ => Command(26)
        };
        int pad = (offset / ChatKinds) switch { 0 => 2, 1 => 4, 2 => 6, _ => 8 };
        int side = Size - 2 * pad;
        int origin = (original / Columns * Width + original % Columns) * Size * 4;
        tile.Clear();
        // Pixel-centred bilinear sampling keeps the signs symmetric at small sizes.
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            float u = (x + .5f) * Size / side - .5f;
            float v = (y + .5f) * Size / side - .5f;
            int src = origin + ((int)v * Width + (int)u) * 4;
            int dst = ((y + pad) * Size + x + pad) * 4;
            float fx = u - (int)u, fy = v - (int)v;
            for (int c = 0; c < 4; ++c)
            {
                int a = src + c, b = a + Width * 4;
                float upper = sheet[a] + (sheet[a + 4] - sheet[a]) * fx;
                float lower = sheet[b] + (sheet[b + 4] - sheet[b]) * fx;
                tile[dst+c] = (byte)(upper + (lower - upper) * fy + .5f);
            }
        }
    }
}
