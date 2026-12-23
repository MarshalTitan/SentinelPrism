using System.Buffers.Binary;

namespace SentinelPrism;

// One generated, uncompressed UI surface. Matches Lumina 7.7 TexHeader
// and Penumbra's TEX reader. All three LODs point at the only mip level.
internal static class TexWriter
{
    internal static byte[] Encode(int width, int height, byte[] rgba)
    {
        ArgumentNullException.ThrowIfNull(rgba);
        if (width is < 1 or > 16384) throw new ArgumentOutOfRangeException(nameof(width));
        if (height is < 1 or > 16384) throw new ArgumentOutOfRangeException(nameof(height));
        int size = checked(width * height * 4);
        if (rgba.Length != size)
            throw new ArgumentException("Expected tightly packed RGBA pixels.", nameof(rgba));

        const int headerSize = 80;
        var result = new byte[checked(headerSize + size)];
        BinaryPrimitives.WriteUInt32LittleEndian(result, 0x00800000); // TextureType2D
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4), 0x1450); // B8G8R8A8
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(8), (ushort)width);
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(10), (ushort)height);
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(12), 1); // Depth
        result[14] = 1; // One mip, no array or extra flags
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(28), headerSize);

        // Keep the original row order and straight alpha, even at clear edges.
        for (int i = 0; i < size; i += 4)
        {
            int j = headerSize + i;
            result[j] = rgba[i + 2];
            result[j + 1] = rgba[i + 1];
            result[j + 2] = rgba[i];
            result[j + 3] = rgba[i + 3];
        }
        return result;
    }
}
