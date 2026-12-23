using Lumina.Data;
using Lumina.Data.Files;
using Lumina.Data.Parsing.Tex.Buffers;
using SentinelPrism;

internal static class TexChecks
{
    internal static unsafe void Run()
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("TEX " + reason);
        }

        static void Reject<T>(Action action) where T : ArgumentException
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException("TEX accepted invalid input");
        }

        Check(sizeof(TexFile.TexHeader) == 80, "header size");
        foreach (var (width, height) in new[] { (1, 1), (3, 2), (32, 32), (512, 128) })
        {
            byte[] source = new byte[width * height * 4];
            for (int i = 0; i < source.Length; ++i) source[i] = (byte)(i * 71 + i / 256);
            source[3] = 0;
            if (source.Length > 7) source[7] = 255;
            var original = source.ToArray();
            var bytes = TexWriter.Encode(width, height, source);
            Check(source.AsSpan().SequenceEqual(original), "source mutation");
            Check(bytes.Length == 80 + original.Length &&
                bytes.AsSpan().SequenceEqual(TexWriter.Encode(width, height, original)), "stable byte count and contents");

            // The same header and pixel decoding steps as Lumina TexFile.LoadFile.
            using var reader = new LuminaBinaryReader(bytes);
            var header = reader.ReadStructure<TexFile.TexHeader>();
            Check(header.Type == TexFile.Attribute.TextureType2D && header.Format == TexFile.TextureFormat.B8G8R8A8,
                "2D format");
            Check(header.Width == width && header.Height == height && header.Depth == 1 &&
                header.MipCount == 1 && !header.MipUnknownFlag && header.ArraySize == 0, "dimensions");
            for (int i = 0; i < 3; ++i) Check(header.LodOffset[i] == 0, "LOD index");
            for (int i = 0; i < 13; ++i) Check(header.OffsetToSurface[i] == (i == 0 ? 80 : 0), "mip offset");
            var decoded = TextureBuffer.FromStream(header, reader);
            Check(decoded.Width == width && decoded.Height == height && decoded.Depth == 1 &&
                decoded.MipmapAllocations.Length == 1 && decoded.RawData.Length == original.Length, "decoded surface size");
            for (int i = 0; i < original.Length; i += 4)
                Check(decoded.RawData[i] == original[i + 2] && decoded.RawData[i + 1] == original[i + 1] &&
                    decoded.RawData[i + 2] == original[i] && decoded.RawData[i + 3] == original[i + 3], "BGRA and alpha");
        }

        Reject<ArgumentNullException>(() => TexWriter.Encode(1, 1, null!));
        Reject<ArgumentOutOfRangeException>(() => TexWriter.Encode(0, 1, []));
        Reject<ArgumentOutOfRangeException>(() => TexWriter.Encode(1, -1, []));
        Reject<ArgumentOutOfRangeException>(() => TexWriter.Encode(int.MaxValue, int.MaxValue, []));
        Reject<ArgumentException>(() => TexWriter.Encode(1, 1, new byte[3]));
        Reject<ArgumentException>(() => TexWriter.Encode(1, 1, new byte[5]));
        Console.WriteLine("PASS Prism TEX encoder and Lumina decoder, four sizes and six invalid inputs");
    }
}
