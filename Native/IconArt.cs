using System.Numerics;

namespace SentinelPrism;

internal static unsafe partial class IconArt
{
    internal const int Size = 32, Columns = 8, Rows = 22, Count = Columns * Rows;
    internal const int Width = Columns * Size, Height = Rows * Size;

    internal const int Beastmaster = 54, TitleSort = 55, Plus = 67, Minus = 85;

    internal const int StepUp = Count - 2, StepDown = Count - 1;

    internal const int GearSetList = 77, UpdateGear = 56, RecommendedGear = 86, GlamourPlates = 87;

    internal const int RecipeLevels = 88, TrialCraft = 89, Cog = 90;

    internal const int CompanionOrders = 91, SquadronOrders = 92, PetOrders = 93;

    private static readonly (uint Icon, sbyte[] Art)[] Commands = CommandArt();

    // Original line art on a 24-unit grid. A negative pair lifts the pen.
    // Slots 1–42 use ClassJob row numbers. No game textures or fonts are read.
    private static readonly sbyte[][] Paths =
    [
        [14,14,20,20, -1,-1, 4,10,5,6,9,4,13,5,16,9,15,13,11,16,7,15,4,12,4,10], // search
        [5,19,17,7,20,4,19,9,10,18, -1,-1, 5,12,12,19], // gladiator
        [6,19,4,13,4,7,8,7,8,4,12,4,12,5,16,5,16,7,20,7,20,14,16,19,6,19, -1,-1, 8,7,8,11,13,11,14,14], // pugilist
        [5,20,18,4, -1,-1, 7,5,14,7,17,10,20,16,15,15,11,11,7,10,7,5], // marauder
        [5,19,13,11, -1,-1, 12,12,13,7,20,4,17,11,12,12, -1,-1, 7,13,11,17], // lancer
        [4,12,20,12,17,9, -1,-1, 20,12,17,15, -1,-1, 6,4,11,6,14,12,11,18,6,20,6,4], // archer
        [12,20,12,10,6,9,4,4,10,5,12,10,18,9,20,5,15,6,12,10, -1,-1, 8,16,16,16], // conjurer
        [12,20,12,13, -1,-1, 6,7,7,11,12,14,17,11,18,7, -1,-1, 12,3,10,7,12,9,14,7,12,3], // thaumaturge
        [4,5,20,5,20,12,17,10,15,13,12,10,10,13,8,10,4,11,4,5, -1,-1, 4,11,4,19,8,19,8,10], // carpenter
        [4,6,19,6,17,10,13,11,14,15,18,18,7,18,10,15,10,11,6,10,4,6, -1,-1, 10,11,13,11], // blacksmith
        [5,17,5,10,7,6,12,4,17,6,19,10,19,17,15,20,15,13,19,11,5,11,9,13,9,20,5,17], // armourer
        [3,10,8,5,16,5,21,10,12,20,3,10,21,10, -1,-1, 8,5,12,10,16,5, -1,-1, 12,10,12,20], // goldsmith
        [4,7,8,4,12,7,16,4,20,7,17,12,20,17,16,20,12,17,8,20,4,17,7,12,4,7], // leatherworker
        [4,20,14,6,18,4,20,6,18,10,4,20, -1,-1, 17,7,7,6,4,9,5,12,12,15,18,16,19,20], // weaver
        [9,4,15,4, -1,-1, 10,4,10,10,4,18,5,20,19,20,20,18,14,10,14,4, -1,-1, 8,14,16,14], // alchemist
        [4,12,17,12,19,10,21,10, -1,-1, 4,12,6,17,10,19,14,17,17,12, -1,-1, 8,9,7,7,8,5, -1,-1, 13,9,12,7,13,5], // culinarian
        [4,20,18,5, -1,-1, 6,4,11,4,16,7,19,12,20,17], // miner
        [5,20,15,10, -1,-1, 7,18,5,13,7,8,13,6,20,4,18,13,14,18,7,18], // botanist
        [15,4,12,6,15,8,18,6,15,4, -1,-1, 15,8,15,16,13,19,9,20,6,18,5,12,9,15], // fisher
        [5,6,12,4,19,6,19,13,17,17,12,20,7,17,5,13,5,6, -1,-1, 12,8,12,16, -1,-1, 8,11,16,11], // paladin
        [4,12,6,7,18,7,20,12,16,17,8,17,4,12, -1,-1, 9,7,9,12, -1,-1, 15,7,15,12, -1,-1, 4,12,20,12], // monk
        [12,20,12,4, -1,-1, 4,5,9,8,15,8,20,5,18,10,20,15,15,12,9,12,4,15,6,10,4,5], // warrior
        [4,20,20,4, -1,-1, 9,10,10,5,20,4,19,14,15,15, -1,-1, 4,11,8,12,11,16,13,19], // dragoon
        [4,5,9,7,14,5,20,5,16,8,14,16,10,19,6,17,4,5, -1,-1, 9,8,9,15, -1,-1, 13,7,13,12], // bard
        [12,20,12,6, -1,-1, 12,12,8,7,3,5,5,12,9,16, -1,-1, 12,12,16,7,21,5,19,12,15,16], // white mage
        [4,6,10,7,17,13,15,18,9,20,5,17,4,6, -1,-1, 8,15,10,11,14,11, -1,-1, 12,4,20,10], // black mage
        [4,5,9,5,12,8,15,5,20,5,20,17,15,17,12,20,9,17,4,17,4,5, -1,-1, 12,8,12,20], // arcanist
        [4,4,10,9,11,15,15,14,20,9,18,16,12,20,6,17,8,12,4,4, -1,-1, 17,4,17,8, -1,-1, 15,6,19,6], // summoner
        [3,10,8,12,12,16,16,12,21,10,20,17,16,17,12,20,8,17,4,17,3,10, -1,-1, 12,4,12,11, -1,-1, 8,7,16,7], // scholar
        [4,4,8,6,19,19, -1,-1, 20,4,16,6,5,19, -1,-1, 5,13,10,18, -1,-1, 14,18,19,13], // rogue
        [12,3,15,9,21,12,15,15,12,21,9,15,3,12,9,9,12,3, -1,-1, 11,12,13,12], // ninja
        [4,6,20,6,20,10,11,10,9,18,4,18,6,10,4,9,4,6, -1,-1, 15,10,14,14,11,14], // machinist
        [12,3,16,9,14,14,10,14,8,9,12,3, -1,-1, 5,12,7,15,17,15,19,12, -1,-1, 12,15,12,20], // dark knight
        [12,3,14,9,20,11,14,13,12,20,10,13,4,11,10,9,12,3, -1,-1, 6,5,6,5, -1,-1, 18,17,18,17], // astrologian
        [4,20,9,15,16,11,20,4,12,10,9,15, -1,-1, 5,11,13,19], // samurai
        [4,20,20,4, -1,-1, 4,11,4,15,9,20,13,20, -1,-1, 7,4,4,7,7,10,10,7,7,4], // red mage
        [3,6,9,7,12,10,15,7,21,6,19,15,15,17,12,14,9,17,5,15,3,6, -1,-1, 7,11,9,12, -1,-1, 15,12,17,11], // blue mage
        [5,20,9,14,6,10,19,4,17,10,12,13,11,18,5,20, -1,-1, 4,8,7,11, -1,-1, 11,9,13,11], // gunbreaker
        [12,4,17,5,20,10,19,15,16,19,10,20,5,17,4,12,6,7,12,4, -1,-1, 5,12,10,10,14,14,19,12], // dancer
        [4,20,14,5, -1,-1, 7,5,14,5,19,9,20,17,15,12,10,11,7,5], // reaper
        [4,4,8,10, -1,-1, 20,4,16,10, -1,-1, 4,20,8,14, -1,-1, 20,20,16,14, -1,-1, 12,8,12,16, -1,-1, 9,12,15,12], // sage
        [4,4,7,6,12,16,17,6,20,4,17,14,12,20,7,14,4,4, -1,-1, 5,17,9,13, -1,-1, 15,13,19,17], // viper
        [4,20,5,15,9,12,12,15,9,19,4,20, -1,-1, 9,12,18,4,20,6,12,15], // pictomancer

        [12,4,16,6,16,10,12,12,8,10,8,6,12,4, -1,-1, 5,20,6,16,12,14,18,16,19,20,5,20], // character
        [12,4,12,13, -1,-1, 12,18,12,19, -1,-1, 8,4,8,8, -1,-1, 16,4,16,8], // duty
        [6,4,19,4,19,20,6,20,6,4, -1,-1, 4,8,8,8, -1,-1, 4,15,8,15, -1,-1, 12,8,16,8, -1,-1, 12,12,16,12], // logs
        [4,20,8,4,14,7,20,6,18,14,13,15,6,12], // travel
        [9,5,12,7,12,10,9,12,6,10,6,7,9,5, -1,-1, 3,19,4,16,9,14,14,16,15,19, -1,-1, 16,6,18,9,16,12, -1,-1, 18,14,21,18], // party
        [4,5,20,5,20,16,13,16,7,20,7,16,4,16,4,5, -1,-1, 8,10,8,10, -1,-1, 12,10,12,10, -1,-1, 16,10,16,10], // social
        [4,7,8,7, -1,-1, 9,5,12,5,12,9,9,9,9,5, -1,-1, 12,7,20,7, -1,-1, 4,16,13,16, -1,-1, 13,14,16,14,16,18,13,18,13,14, -1,-1, 16,16,20,16], // system
        [4,20,19,5, -1,-1, 13,4,9,8,9,15,16,15,20,11], // spearfishing
        [4,9,10,6,15,8,20,5,20,17,15,20,10,17,4,19,4,9, -1,-1, 10,6,10,17, -1,-1, 15,8,15,20], // fishing guide
        [7,4,17,4,17,11,15,14,12,15,9,14,7,11,7,4, -1,-1, 7,6,3,6,4,10,7,11, -1,-1, 17,6,21,6,20,10,17,11, -1,-1, 12,15,12,20, -1,-1, 8,20,16,20], // records
        [4,5,20,5,14,12,14,17,10,20,10,12,4,5], // filter

        [3,12,6,9,7,16,11,19,16,18,20,14,20,5,16,4,16,11,13,14,9,13,6,9, -1,-1, 15,8,20,9], // beastmaster, field horn
        [4,9,8,5,12,9, -1,-1, 8,5,8,19, -1,-1, 12,15,16,19,20,15, -1,-1, 16,19,16,5], // sort
        [19,10,17,6,13,4,8,5,5,8,4,12,5,16,8,19,13,20,18,17, -1,-1, 14,10,20,10,20,4], // refresh
        [10,4,4,10,10,16, -1,-1, 4,10,14,10,18,12,20,16,20,19], // undo
        [4,12,20,12, -1,-1, 13,5,20,12,13,19], // right
        [4,12,20,12, -1,-1, 11,5,4,12,11,19], // left
        [12,4,12,20, -1,-1, 5,11,12,4,19,11], // up
        [12,4,12,20, -1,-1, 5,13,12,20,19,13], // down
        [3,12,7,8,12,6,17,8,21,12,17,16,12,18,7,16,3,12, -1,-1, 10,12,12,10,14,12,12,14,10,12], // eye
        [4,12,6,7,12,4,18,7,20,12,20,18,15,20,15,13,19,11,5,11,9,13,9,20,4,18,4,12, -1,-1, 12,4,12,8], // headgear
        [3,8,9,6,15,6,21,8,19,15,12,18,5,15,3,8, -1,-1, 7,11,10,12, -1,-1, 14,12,17,11], // visor
        [5,4,10,6,19,16,19,20,15,19,6,9,5,4, -1,-1, 11,18,18,11], // weapon
        [4,20,5,15,16,4,20,8,9,19,4,20, -1,-1, 13,7,17,11, -1,-1, 14,20,20,20], // edit
        [6,12,18,12, -1,-1, 12,6,12,18], // add
        [6,8,8,5,12,4,16,5,18,8,17,11,12,14,12,15, -1,-1, 12,19,12,20], // help
        [4,20,10,14, -1,-1, 5,10,10,10,15,5,15,3,21,9,19,9,14,14,14,19,5,10], // pin
        [4,12,12,4,19,11,11,19,4,12,19,12, -1,-1, 7,4,12,9, -1,-1, 19,16,18,19,20,19,19,16], // dye
        [12,3,14,5,12,7,10,5,12,3, -1,-1, 5,8,12,10,19,8, -1,-1, 12,10,12,14,8,20, -1,-1, 12,14,16,20], // character preview
        [4,19,5,14,10,8,19,4, -1,-1, 19,4,19,15,17,18,14,18,12,15,12,12,15,14], // fishing log
        [7,4,4,8,4,13,8,16,8,20,13,16,20,16,20,4,7,4, -1,-1, 8,8,16,8, -1,-1, 8,12,13,12], // notes
        [3,6,21,6,21,18,3,18,3,6,12,13,21,6], // envelope
        [3,12,6,12,8,6,12,18,14,9,16,12,21,12], // pulse
        [4,11,10,17,20,6], // check
        [5,6,19,6,19,20,5,20,5,6, -1,-1, 10,4,14,4,14,8,10,8,10,4, -1,-1, 9,12,15,12, -1,-1, 9,16,13,16], // clipboard
        [4,6,18,6,18,18,4,18,4,6, -1,-1, 10,6,10,18, -1,-1, 18,9,21,9,21,15,18,15], // pane
        [12,20,12,10, -1,-1, 12,14,7,13,4,10,3,6,8,7,12,12,17,7,21,6,20,10,17,13,12,14], // sprout
        [4,4,20,4,20,20,4,20,4,4, -1,-1, 8,8,8,8, -1,-1, 16,8,16,8, -1,-1, 12,12,12,12, -1,-1, 8,16,8,16, -1,-1, 16,16,16,16], // dice
        [4,10,8,10,13,5,13,19,8,14,4,14,4,10, -1,-1, 16,10,20,14, -1,-1, 16,14,20,10], // mute
        [12,4,12,14, -1,-1, 12,19,12,20], // alert
        [4,5,20,5,20,19,4,19,4,5, -1,-1, 9,5,9,19, -1,-1, 12,9,17,9, -1,-1, 12,13,16,13], // document
        [4,6,7,6,10,16,19,16,21,9,8,9, -1,-1, 10,20,10,20, -1,-1, 18,20,18,20, -1,-1, 13,5,16,5], // cart
        [6,12,18,12], // minus
        [4,6,8,4,10,7,13,7,15,4, -1,-1, 4,6,3,11,7,12,7,20,16,20,16,14, -1,-1, 10,12,13,15,20,7], // recommended gear
        [8,6,16,6,16,20,8,20,8,6, -1,-1, 8,11,3,13,6,20, -1,-1, 16,11,21,13,18,20, -1,-1, 12,3,12,9, -1,-1, 10,14,14,14], // glamour plates
        [4,20,4,16,8,16,8,12,12,12,12,8,16,8,16,4,20,4,20,20,4,20], // recipe levels
        [5,20,13,12, -1,-1, 9,9,13,5,21,13,17,17,9,9, -1,-1, 4,4,4,9, -1,-1, 2,6,7,6], // trial synthesis
        [4,10,7,9,6,6,9,7,10,4,14,4,15,7,18,6,17,9,20,10,20,14,17,15,18,18,15,17,14,20,10,20,9,17,6,18,7,15,4,14,4,10, -1,-1, 9,12,12,9,15,12,12,15,9,12], // settings
        [4,18,7,12,6,6,10,8,11,3,14,6,17,6,20,10,16,11,14,16,17,20, -1,-1, 6,14,10,16,14,16, -1,-1, 14,9,14,9], // companion orders
        [4,6,12,3,20,6,19,14,12,21,5,14,4,6, -1,-1, 8,9,12,7,16,9, -1,-1, 8,14,12,12,16,14], // squadron orders
        [5,17,8,13,12,10,16,13,19,17,17,20,12,18,7,20,5,17, -1,-1, 4,9,5,11, -1,-1, 9,4,9,7, -1,-1, 15,4,15,7, -1,-1, 20,9,19,11], // pet orders
        .. Commands.Select(c => c.Art),
        // Numeric inputs have tighter spacing than map zoom and chat controls.
        [7,12,17,12, -1,-1, 12,7,12,17],
        [7,12,17,12]
    ];

    private static readonly Dictionary<uint, int> CommandCells = BuildCommandCells();
    private static readonly Dictionary<uint, int> CommandPaths = TexturePaths(CommandCells, 0);

    internal static int Drawn => Paths.Length;

    // Cache fractional line coverage, independent of appearance. Each segment
    // touches only its own padded bounding box. No work during individual draws.
    private static readonly byte[] Coverage = Rasterize();

    private static byte[] Rasterize()
    {
        var mask = new byte[Size * Size * Paths.Length];
        const float scale = Size / 24f;
        for (int id = 0; id < Paths.Length; id++)
        {
            // Keep a solid 16-pixel stroke on the shorter numeric signs after
            // antialiasing, without changing the zoom or chat symbols.
            float radius = (id is StepUp or StepDown ? 1.16f : 1.04f) * scale, pad = radius + 1;
            var p = Paths[id];
            for (int j = 2; j < p.Length; j += 2)
            {
                if (p[j - 2] < 0 || p[j] < 0) continue;
                var a = new Vector2(p[j - 2], p[j - 1]) * scale;
                var b = new Vector2(p[j], p[j + 1]) * scale;
                var dir = b - a;
                float inv = 1 / Math.Max(.0001f, dir.LengthSquared());
                for (int y = Math.Max(0, (int)(Math.Min(a.Y, b.Y) - pad)); y < Size && y < Math.Max(a.Y, b.Y) + pad; y++)
                for (int x = Math.Max(0, (int)(Math.Min(a.X, b.X) - pad)); x < Size && x < Math.Max(a.X, b.X) + pad; x++)
                {
                    var delta = new Vector2(x + .5f, y + .5f) - a;
                    float t = Math.Clamp(Vector2.Dot(delta, dir) * inv, 0, 1);
                    float distance = (delta - dir * t).Length();
                    int offset = (id * Size + y) * Size + x;
                    mask[offset] = Math.Max(mask[offset], Byte(radius + .5f - distance));
                }
            }
        }
        return mask;
    }

    // ULD can auto-fit an icon from the entire kernel texture even when a
    // sub-region was supplied. Only the ImGui gallery uses atlas UVs.
    internal static void CopyCell(ReadOnlySpan<byte> source, int id, Span<byte> destination)
    {
        if ((uint)id >= Drawn || source.Length != Width * Height * 4 || destination.Length != Size * Size * 4)
            throw new ArgumentOutOfRangeException(nameof(id));
        int start = ((id / Columns * Size) * Width + id % Columns * Size) * 4;
        for (int row = 0; row < Size; row++)
            source.Slice(start + row * Width * 4, Size * 4).CopyTo(destination[(row * Size * 4)..]);
    }

    internal static byte[] Render(NativeStyle style)
    {
        var result = new byte[Width * Height * 4];
        var standard = GlassAtlas.Render(style with { Opacity = Math.Max(.9f, GlassAtlas.Clamp(style.Opacity)) },
            Size, Size, GlassAtlas.Surface.Button);
        var stepper = GlassAtlas.Render(style, Size, Size, GlassAtlas.Surface.Stepper);
        var accent = GlassAtlas.Color(style.Accent);
        var ink = Vector3.Lerp(Vector3.One, accent, .075f);
        for (int id = 0; id < Paths.Length; id++)
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int pixel = y * Size + x, src = pixel * 4;
            var tile = id is StepUp or StepDown ? stepper : standard;
            int dst = ((id / Columns * Size + y) * Width + id % Columns * Size + x) * 4;
            int index = id * Size * Size + pixel;
            float body = Coverage[index] / 255f;
            float shadow = y == 0 ? 0 : Coverage[index - Size] / 255f;
            var backdrop = new Vector3(tile[src], tile[src + 1], tile[src + 2]) / 255f;
            // Keep the highlight on the rim. Limit the luminance beneath the
            // mark for light themes as well as saturated custom accents.
            if (Math.Min(Math.Min(x, y), Math.Min(Size - x - 1, Size - y - 1)) >= 2)
            {
                backdrop = Vector3.Lerp(backdrop, accent, .12f);
                float light = Vector3.Dot(backdrop, new Vector3(.213f, .715f, .072f));
                backdrop *= Math.Min(.78f, .39f / Math.Max(.01f, light));
            }
            var rgb = Vector3.Lerp(backdrop * (1 - shadow * .68f), ink, body);
            result[dst] = Byte(rgb.X);
            result[dst + 1] = Byte(rgb.Y);
            result[dst + 2] = Byte(rgb.Z);
            result[dst + 3] = Math.Max(tile[src + 3], Coverage[index]);
        }
        return result;
    }

    private static byte Byte(float value) => (byte)(GlassAtlas.Clamp(value) * 255 + .5f);
}
