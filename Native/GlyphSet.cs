using System.Numerics;
using System.Runtime.CompilerServices;

namespace SentinelPrism;

// A value-type work queue. A glyph above 63 must never alias an older job.
internal struct GlyphSet
{
    [InlineArray(4)]
    private struct Blocks { private ulong first; }
    private Blocks blocks;
    internal readonly bool Empty => (blocks[0] | blocks[1] | blocks[2] | blocks[3]) == 0;
    internal void Add(int id)
    {
        if ((uint)id < 256) blocks[id >> 6] |= 1UL << (id & 63);
    }
    internal void Queue(GlyphSet incoming, GlyphSet done)
    {
        for (int i = 0; i < 4; ++i) blocks[i] |= incoming.blocks[i] & ~done.blocks[i];
    }
    internal int Take()
    {
        for (int i = 0; i < 4; ++i)
        {
            ulong value = blocks[i];
            if (value == 0) continue;
            blocks[i] = value & (value - 1);
            return i * 64 + BitOperations.TrailingZeroCount(value);
        }
        return -1;
    }
}
