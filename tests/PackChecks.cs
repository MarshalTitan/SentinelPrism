using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using SentinelPrism;

internal static class PackChecks
{
    private static void Check(bool valid, string reason)
    {
        if (!valid) throw new InvalidDataException(reason);
    }

    internal static void Run()
    {
        var directory = Directory.CreateTempSubdirectory("Prism-pack-");
        try
        {
            var finish = new Finish();
            var pack = new TexturePack(finish);
            var sizes = new Dictionary<string,(int W, int H)>();
            foreach (var t in TexturePack.Art(finish.Style(), true, true))
            {
                int side = t.Key.EndsWith("_hr1.tex") ? 80 : 40;
                bool icon = t.Key.StartsWith("ui/icon/");
                int w = icon ? side : t.W, h = icon ? side : t.H;
                sizes.Add(t.Key, (w, h));
                pack.Add(t, w, h);
            }
            var saved = pack.Write(directory.FullName);
            Check(saved.Textures == sizes.Count && saved.Skipped == 0, "All compatible paths");
            using (var zip = ZipFile.OpenRead(saved.File))
            {
                Check(zip.Entries.Count == saved.Textures + 1, "File count");
                using var meta = zip.GetEntry("meta.json")!.Open();
                using var doc = JsonDocument.Parse(meta);
                var root = doc.RootElement;
                Check(root.GetProperty("FileVersion").GetInt32() == 4 &&
                      root.GetProperty("Identifier").GetGuid() != Guid.Empty &&
                      root.GetProperty("Name").GetString()!.Contains(finish.Theme), "Penumbra metadata");
                var files = root.GetProperty("DefaultData").GetProperty("Files").Deserialize<Dictionary<string,string>>()!;
                Check(files.Count == sizes.Count, "Default mapping count");
                foreach (var required in new[] { "ui/uld/windowa_bgnormal_corner.tex", "ui/uld/windowa_gradation_hr1.tex",
                    "ui/uld/buttona.tex", "ui/icon/000000/000001.tex", "ui/icon/062000/062043_hr1.tex" })
                    Check(files.ContainsKey(required), "Missing " + required);
                foreach (var (key, target) in files)
                {
                    Check(target == "files/" + key && !target.Contains("..") && !target.Contains('\\'), "Local archive paths");
                    var (w,h) = sizes[key];
                    using var entry = zip.GetEntry(target)!.Open();
                    var data = new byte[80+w*h*4];
                    entry.ReadExactly(data);
                    Check(entry.ReadByte() == -1 && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(8)) == w &&
                          BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(10)) == h, "TEX dimensions " + key);
                    if (key.Contains("gradation") || key.Contains("_bgselected_hv"))
                        Check(!data.AsSpan(80).ContainsAnyExcept((byte)0), "Clear face " + key);
                }
            }
            var partial = new TexturePack(finish);
            foreach (var t in TexturePack.Art(finish.Style() with { Buttons = false }, false, false))
                partial.Add(t, t.Key == "ui/uld/windowa_bgnormal_corner.tex" ? t.W + 1 : t.W, t.H);
            var second = partial.Write(directory.FullName);
            Check(second.File != saved.File && File.Exists(saved.File) && second.Skipped == 9, "Separate files and incomplete group");
            using (var zip = ZipFile.OpenRead(second.File))
            {
                var names = zip.Entries.Select(x => x.FullName).ToArray();
                Check(names.All(n => !n.Contains("buttona") && !n.Contains("ui/icon/") &&
                      (!n.Contains("windowa_") || n.EndsWith("_hr1.tex"))), "Opt-outs, normal and dependent groups");
                Check(names.Contains("files/ui/uld/windowa_bgnormal_corner_hr1.tex"), "HR retained independently");
            }
            try
            {
                new TexturePack(finish).Write(directory.FullName);
                throw new Exception("Empty export accepted");
            }
            catch (InvalidDataException) { }
            Check(directory.GetFiles().Length == 2, "No partial files");
            Console.WriteLine($"PASS Penumbra v4 package, {sizes.Count} synthetic TEX paths, exclusions, independent resolutions and failed export");
        }
        finally { directory.Delete(true); }
    }
}
