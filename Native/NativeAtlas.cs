using System.Runtime.InteropServices;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KernelTexture = FFXIVClientStructs.FFXIV.Client.Graphics.Kernel.Texture;

namespace SentinelPrism;

// One immutable, plugin-owned set per active style. No original ULD resources are
// edited, released or recreated. Only an eligible node's parts pointer borrows a
// plate while its owner is drawing. See NativeDraw.Restore and NativePrism.Retire.
internal sealed unsafe class NativeAtlas : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Plate
    {
        public AtkUldPartsList List;
        public AtkUldPart Part;
        public AtkUldAsset Asset;
        public short Slice;
        public bool Created;
    }

    internal long ByteCount { get; private set; }
    internal Plate* Plates { get; private set; }
    internal Plate* Icons { get; private set; }
    private AtkUldPart* cells;

    internal NativeAtlas(NativeStyle style, ITextureProvider textures)
    {
        try
        {
            Plates = (Plate*)NativeMemory.AllocZeroed((nuint)GlassAtlas.Surface.Count + 1, (nuint)sizeof(Plate));
            int side = style.Quality switch { 0 => 48, 1 => 80, 2 => 112, _ => 144 };
            for (int i = 0; i < (int)GlassAtlas.Surface.Count; i++)
            {
                var kind = (GlassAtlas.Surface)i;
                bool button = GlassAtlas.IsControl(kind);
                if (button && !style.Tabs && !style.Buttons && !style.Rails && !style.Panels) continue;
                if (kind == GlassAtlas.Surface.Panel && !style.Panels && !style.Rails) continue;
                int width = button ? 64 : side, height = button ? 32 : side;
                var rgba = GlassAtlas.Render(style, width, height, kind);
                var plate = Plates + i;
                Upload(textures, plate, rgba, width, height, kind.ToString());
                plate->Part.Width = (ushort)width;
                plate->Part.Height = (ushort)height;
                plate->Part.UldAsset = &plate->Asset;
                plate->List.Parts = &plate->Part;
                plate->List.PartCount = 1;
                plate->Slice = (short)Math.Ceiling(GlassAtlas.Radius(style, width, height, button) + 2);
            }
            if (style.Icons)
            {
                var sheet = Plates + (int)GlassAtlas.Surface.Count;
                Upload(textures, sheet, IconArt.Render(style), IconArt.Width, IconArt.Height, "Symbols");
                const int count = IconArt.Columns * IconArt.Rows;
                cells = (AtkUldPart*)NativeMemory.AllocZeroed(count, (nuint)sizeof(AtkUldPart));
                for (int i = 0; i < count; i++)
                {
                    cells[i].UldAsset = &sheet->Asset;
                    cells[i].Width = cells[i].Height = IconArt.Size;
                    cells[i].U = (ushort)(i % IconArt.Columns * IconArt.Size);
                    cells[i].V = (ushort)(i / IconArt.Columns * IconArt.Size);
                }
                sheet->List.Parts = cells;
                sheet->List.PartCount = count;
                Icons = sheet;
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void Upload(ITextureProvider textures, Plate* plate, byte[] rgba, int width, int height, string label)
    {
        using var wrap = textures.CreateFromRaw(RawImageSpecification.Rgba32(width, height), rgba, "Sentinel Prism " + label);
        var texture = &plate->Asset.AtkTexture;
        texture->Ctor();
        plate->Created = true;
        // Dalamud transfers one native reference. DecRef it exactly once
        // after detaching it from our AtkTexture to avoid a second release.
        var kernel = (KernelTexture*)textures.ConvertToKernelTexture(wrap, leaveWrapOpen: true);
        if (kernel == null) throw new InvalidOperationException("Missing native texture");
        texture->KernelTexture = kernel;
        texture->TextureType = TextureType.KernelTexture;
        if (!texture->IsTextureReady() || texture->GetKernelTexture() != kernel)
            throw new InvalidOperationException("Native texture not ready");
        ByteCount += rgba.Length;
    }

    public void Dispose()
    {
        var plates = Plates;
        if (plates == null) return;
        Plates = Icons = null;
        NativeMemory.Free(cells);
        cells = null;
        for (int i = 0; i <= (int)GlassAtlas.Surface.Count; i++)
        {
            var plate = plates + i;
            if (!plate->Created) continue;
            var texture = &plate->Asset.AtkTexture;
            var kernel = texture->TextureType == TextureType.KernelTexture ? texture->KernelTexture : null;
            texture->KernelTexture = null;
            texture->TextureType = 0;
            texture->Destroy(false);
            if (kernel != null) kernel->DecRef();
        }
        NativeMemory.Free(plates);
        ByteCount = 0;
    }
}
