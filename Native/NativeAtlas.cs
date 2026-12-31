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
    internal int Glyphs { get; private set; }
    internal Plate* Plates { get; private set; }
    internal Plate* Icons { get; private set; }
    private const int Total = (int)GlassAtlas.Surface.Count + IconArt.LiveCount;
    private readonly NativeStyle appearance;
    private byte[]? cpuSymbols;
    private readonly byte[] tile = new byte[IconArt.Size * IconArt.Size * 4];
    private GlyphSet pending, completed, classWarmup;

    internal NativeAtlas(NativeStyle style, ITextureProvider textures)
    {
        appearance = style;
        try
        {
            Plates = (Plate*)NativeMemory.AllocZeroed(Total, (nuint)sizeof(Plate));
            int side = style.Quality switch { 0 => 48, 1 => 80, 2 => 112, _ => 144 };
            for (int i = 0; i < (int)GlassAtlas.Surface.Count; i++)
            {
                var kind = (GlassAtlas.Surface)i;
                bool button = GlassAtlas.IsControl(kind);
                if (kind == GlassAtlas.Surface.MapEdge && !style.Panels) continue;
                if (button && !style.Tabs && !style.Buttons && !style.Rails && !style.Panels) continue;
                if (kind == GlassAtlas.Surface.Panel && !style.Panels && !style.Rails) continue;
                int width = button ? 64 : side, height = button ? 32 : side;
                if (kind is GlassAtlas.Surface.Stepper or GlassAtlas.Surface.StepperShine)
                {
                    if (!style.Buttons) continue;
                    width = height = 22;
                }
                if (kind is GlassAtlas.Surface.ChatButton or GlassAtlas.Surface.ChatButtonShine)
                {
                    if (!style.Buttons) continue;
                    width = height = 32;
                }
                if (kind is GlassAtlas.Surface.AchievementTrack or GlassAtlas.Surface.AchievementFill)
                {
                    if (!style.Panels) continue;
                    width = 32;
                    height = 14;
                }
                if (kind is GlassAtlas.Surface.DisciplineCombat or GlassAtlas.Surface.DisciplineTrade)
                {
                    if (!style.Tabs) continue;
                    width = 292;
                    height = 22;
                }
                if (kind == GlassAtlas.Surface.DisciplineRim)
                {
                    if (!style.Tabs) continue;
                    width = 64;
                    height = 22;
                }
                if (kind == GlassAtlas.Surface.Clear) width = height = 8;
                var rgba = GlassAtlas.Render(style, width, height, kind);
                var plate = Plates + i;
                Upload(textures, plate, rgba, width, height, kind.ToString());
                plate->Part.Width = (ushort)width;
                plate->Part.Height = (ushort)height;
                plate->Part.UldAsset = &plate->Asset;
                plate->List.Parts = &plate->Part;
                plate->List.PartCount = 1;
                plate->Slice = (short)Math.Ceiling(GlassAtlas.Radius(style, width, height, button) + 2);
                if (kind is GlassAtlas.Surface.DisciplineCombat or GlassAtlas.Surface.DisciplineTrade) plate->Slice = 2;
                if (kind is GlassAtlas.Surface.Stepper or GlassAtlas.Surface.StepperShine) plate->Slice = 6;
                if (kind is GlassAtlas.Surface.ChatButton or GlassAtlas.Surface.ChatButtonShine) plate->Slice = 9;
                if (kind is GlassAtlas.Surface.AchievementTrack or GlassAtlas.Surface.AchievementFill) plate->Slice = 3;
            }
            if (style.Icons) Icons = Plates + (int)GlassAtlas.Surface.Count;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // Allocate only the glyphs actually requested by a visible native window.
    // Between draws, bound the upload cost and retain every cell until retirement.
    internal void Request(GlyphSet mask)
    {
        if (Icons != null) pending.Queue(mask, completed);
    }

    internal void Preload()
    {
        if (Icons == null) return;
        GlyphSet warm = default;
        foreach (int id in new[] { 0,48,53,55,56,58,59,60,61,62,63,64,65,66,67,68,71,77,85,86,87,90,IconArt.StepUp,IconArt.StepDown })
            warm.Add(id);
        Request(warm);
        classWarmup = ClassWarmup(appearance);
    }

    internal static GlyphSet ClassWarmup(NativeStyle style)
    {
        GlyphSet jobs = default;
        if (style.Icons && style.JobIcons && style.Groups.Contains("character"))
            for (int cell=1; cell<IconArt.Drawn; ++cell)
                if (IconArt.IsJob(cell)) jobs.Add(cell);
        return jobs;
    }

    internal void Prepare(ITextureProvider textures, int limit = 5)
    {
        // Keep the first common-controls upload and visible requests ahead
        // of class artwork. Fill both class pages under the usual frame cap.
        if (pending.Empty && !classWarmup.Empty)
        {
            Request(classWarmup);
            classWarmup = default;
        }
        if (pending.Empty || Icons == null) return;
        cpuSymbols ??= IconArt.Render(appearance);
        for (int i = 0; i < limit && !pending.Empty; i++)
        {
            int id = pending.Take();
            if (id >= IconArt.LiveCount) continue;
            IconArt.CopyLiveCell(cpuSymbols, id, tile);
            var plate = Icons + id;
            // A failed upload can own a partial AtkTexture. Leave the cell
            // unbound and retire it with this atlas, never initialize it twice.
            completed.Add(id);
            Upload(textures, plate, tile, IconArt.Size, IconArt.Size, "Glyph " + id);
            plate->Part = new AtkUldPart { UldAsset = &plate->Asset, Width = IconArt.Size, Height = IconArt.Size };
            plate->List.Parts = &plate->Part;
            plate->List.PartCount = 1;
            Glyphs++;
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
        cpuSymbols = null;
        for (int i = 0; i < Total; i++)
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
