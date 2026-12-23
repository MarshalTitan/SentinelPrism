using System.IO.Compression;
using System.Text.Json;

namespace SentinelPrism;

// Local Penumbra package. Only generated artwork is written. The game supplies
// file existence and dimensions, never the payloads or a destination path.
internal sealed class TexturePack
{
    internal readonly record struct Tile(string Key, int W, int H, byte[] Rgba, string Family, int Expected);
    internal readonly record struct Result(string File, int Textures, int Groups, int Skipped);
    internal readonly record struct Content(string Path, byte[] Tex);
    private readonly Dictionary<string, (int Expected, List<Content> Files)> groups = new(StringComparer.Ordinal);
    private int skipped;
    private readonly string theme;
    // Native schemes with light text. Light (01) and Clear White (04)
    // need a different foreground/background pairing.
    private const string BaseFolder = "ui/uld/";
    private static readonly string[] Folders =
        [BaseFolder, "ui/uld/img02/", "ui/uld/img03/", "ui/uld/img05/"];

    internal TexturePack(Finish finish)
    {
        if (!finish.Valid) throw new ArgumentException("Unknown finish");
        theme = finish.Theme;
    }

    internal static IEnumerable<Tile> Art(NativeStyle style, bool includeCommands, bool includeJobs,
        bool includeVariants = false)
    {
        foreach (var item in WindowTiles.Render(style).Concat(ButtonTiles.Render(style)))
        {
            if (!item.Path.StartsWith(BaseFolder, StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected ULD path");
            string key = item.Path[BaseFolder.Length..];
            bool high = key.EndsWith("_hr1.tex", StringComparison.Ordinal);
            string stem = key[..^(high ? 8 : 4)];
            bool single = stem.EndsWith("buttona", StringComparison.Ordinal) ||
                stem.EndsWith("_gradation", StringComparison.Ordinal);
            string family = (single ? stem : stem[..stem.LastIndexOf('_')]) + (high ? "_hr1" : "");
            // Render once, then check each installed destination independently.
            // The game can fall back to the base folder for individual assets.
            int count = includeVariants ? Folders.Length : 1;
            for (int i = 0; i < count; ++i)
                yield return new(Folders[i] + key, item.Width, item.Height, item.Pixels,
                    Folders[i] + family, single ? 1 : 4);
        }
        if (!includeCommands && !includeJobs) yield break;
        var sheet = IconArt.Render(style);
        if (includeCommands)
        {
            foreach (var item in MenuTiles.Render(sheet))
            {
                string key = item.Path[BaseFolder.Length..];
                for (int n=0; n < (includeVariants ? Folders.Length : 1); ++n)
                {
                    string path = Folders[n] + key;
                    yield return new(path, item.Width, item.Height, item.Pixels, path, 1);
                }
            }
        }
        for (uint icon = 1; icon < 62844; icon++)
        {
            if (icon == 98) icon = 62001;
            bool job = icon >= 62001;
            if (job ? !includeJobs : !includeCommands) continue;
            int cell = job ? IconArt.ClassJob(icon) : IconArt.Command(icon);
            if (cell < 0 || cell >= IconArt.Drawn) continue;
            byte[] pixels = new byte[IconArt.Size * IconArt.Size * 4];
            IconArt.CopyCell(sheet, cell, pixels);
            var stem = FormattableString.Invariant($"ui/icon/{icon / 1000 * 1000:D6}/{icon:D6}");
            foreach (string suffix in new[] { ".tex", "_hr1.tex" })
                yield return new(stem + suffix, IconArt.Size, IconArt.Size, pixels, stem + suffix, 1);
        }
    }

    // Missing paths and incompatible sheets cannot be emitted. A window set
    // must have its corner, both edges and centre at the same resolution.
    internal void Add(Tile item, int width, int height)
    {
        if (width is < 1 or > 1024 || height is < 1 or > 1024 ||
            width * item.H != height * item.W || width > item.W * 4 || height > item.H * 4 ||
            item.Key.StartsWith("ui/uld/", StringComparison.Ordinal) && (width != item.W || height != item.H))
        {
            skipped++;
            return;
        }
        var pixels = width == item.W && height == item.H ? item.Rgba : Scale(item, width, height);
        var path = item.Key;
        if (!(path.StartsWith("ui/uld/", StringComparison.Ordinal) || path.StartsWith("ui/icon/", StringComparison.Ordinal)) ||
            !path.EndsWith(".tex", StringComparison.Ordinal) || path.Contains("..") ||
            !path.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '/' or '.'))
            throw new InvalidDataException("Unexpected texture destination");
        if (!groups.TryGetValue(item.Family, out var group))
            groups.Add(item.Family, group = (item.Expected, new()));
        group.Files.Add(new(path, TexWriter.Encode(width, height, pixels)));
    }

    private static byte[] Scale(Tile item, int w, int h)
    {
        // Interpolate the generated icon at the installed resource dimensions.
        var dst = new byte[w*h*4];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = Math.Clamp((x+.5f)*item.W/w-.5f, 0, item.W-1);
            float v = Math.Clamp((y+.5f)*item.H/h-.5f, 0, item.H-1);
            int x0=(int)u, y0=(int)v, x1=Math.Min(x0+1,item.W-1), y1=Math.Min(y0+1,item.H-1);
            for (int c = 0; c < 4; c++)
            {
                float a = item.Rgba[(y0*item.W+x0)*4+c]*(1-u+x0) + item.Rgba[(y0*item.W+x1)*4+c]*(u-x0);
                float b = item.Rgba[(y1*item.W+x0)*4+c]*(1-u+x0) + item.Rgba[(y1*item.W+x1)*4+c]*(u-x0);
                dst[(y*w+x)*4+c] = (byte)MathF.Round(a*(1-v+y0)+b*(v-y0));
            }
        }
        return dst;
    }

    internal Result Write(string directory)
    {
        var valid = groups.Where(p => p.Value.Files.Count == p.Value.Expected)
            .ToDictionary(p => p.Key, p => p.Value.Files, StringComparer.Ordinal);
        foreach (string prefix in Folders)
        foreach (string suffix in new[] { "", "_hr1" })
        foreach (string skin in new[] { "windowa", "windowpvp" })
        {
            if (valid.ContainsKey(prefix + skin + "_bgnormal" + suffix)) continue;
            valid.Remove(prefix + skin + "_bgselected" + suffix);
            if (skin == "windowa") valid.Remove(prefix + "windowa_gradation" + suffix);
        }
        if (!valid.Keys.Any(k => k is "ui/uld/windowa_bgnormal" or "ui/uld/windowa_bgnormal_hr1"))
            throw new InvalidDataException("No complete WindowA texture set matched this client.");
        var entries = valid.Values.SelectMany(l => l).ToDictionary(i => i.Path, i => i.Tex, StringComparer.Ordinal);
        int omitted = skipped + groups.Values.Sum(g => g.Files.Count) - entries.Count;
        var targets = entries.Keys.ToDictionary(key => key, key => "files/" + key, StringComparer.Ordinal);
        string token = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "SentinelPrism-" + theme.Replace(" ", "") + "-" + token[..10] + ".pmp");
        string tmp = Path.Combine(directory, token + ".tmp");
        try
        {
            using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
            {
                void WriteEntry(string name, byte[] body)
                {
                    using var stream = archive.CreateEntry(name, CompressionLevel.Fastest).Open();
                    stream.Write(body);
                }
                WriteEntry("meta.json", JsonSerializer.SerializeToUtf8Bytes(new
                {
                    FileVersion = 4, Identifier = Guid.ParseExact(token, "N"), LastWrite = DateTime.UtcNow,
                    Name = "Sentinel Prism - " + theme, Author = "MTitan",
                    Version = typeof(TexturePack).Assembly.GetName().Version!.ToString(),
                    Description = "Original shared interface textures. Enable one Prism finish at a time in your interface collection.",
                    Website = "https://github.com/MarshalTitan/SentinelPrism", ModTags = new[] { "UI" },
                    DefaultData = new { Files = targets }
                }));
                foreach (var (key, data) in entries) WriteEntry(targets[key], data);
            }
            using (var archive = ZipFile.OpenRead(tmp))
            {
                if (archive.Entries.Count != targets.Count + 1) throw new InvalidDataException("Wrong file count");
                using var metadata = archive.GetEntry("meta.json")!.Open();
                using var doc = JsonDocument.Parse(metadata);
                var mappings = doc.RootElement.GetProperty("DefaultData").GetProperty("Files");
                foreach (var (key, data) in entries)
                    if (mappings.GetProperty(key).GetString() != targets[key] || archive.GetEntry(targets[key])?.Length != data.Length)
                        throw new InvalidDataException("Missing texture or mapping");
            }
            File.Move(tmp, path);
            return new(path, entries.Count, valid.Count, omitted);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}
