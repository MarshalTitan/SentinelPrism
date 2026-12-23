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
            Check(!sizes.Keys.Any(k => k.StartsWith("ui/uld/img", StringComparison.Ordinal)),
                "Numbered schemes remain opt-in");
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
                    "ui/uld/buttona.tex", "ui/uld/maincommand_icon.tex", "ui/uld/maincommandcategory_icon_hr1.tex", "ui/icon/000000/000001.tex", "ui/icon/062000/062043_hr1.tex" })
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
                Check(names.All(n => !n.Contains("buttona") && !n.Contains("maincommand") && !n.Contains("ui/icon/") &&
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
            Variants(directory.FullName, finish, sizes.Keys.Count(k => k.StartsWith("ui/icon/", StringComparison.Ordinal)));
            Check(directory.GetFiles().Length == 3, "One additional archive for alternate schemes");
            Console.WriteLine($"PASS Penumbra v4 package, {sizes.Count} base TEX paths, opt-in native schemes, exclusions, independent resolutions and failed export");
        }
        finally { directory.Delete(true); }
    }

    private static void Variants(string directory, Finish finish, int expectedIcons)
    {
        var all = TexturePack.Art(finish.Style(), true, true, includeVariants: true).ToDictionary(t => t.Key);
        var uld = all.Values.Where(t => t.Key.StartsWith("ui/uld/", StringComparison.Ordinal)).ToArray();
        int perScheme = WindowTiles.FileCount + 2 + 4;
        Check(all.Count - uld.Length == expectedIcons && uld.Length == 4 * perScheme,
            "Variants only extend ULD targets");
        Check(!uld.Any(t => t.Key.Contains("/img01/") || t.Key.Contains("/img04/")),
            "Light and Clear White excluded");
        foreach (string folder in new[] { "img02", "img03", "img05" })
        {
            string prefix = $"ui/uld/{folder}/";
            var parts = uld.Where(t => t.Key.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            Check(parts.Length == perScheme, "Complete variant candidates " + folder);
            foreach (var part in parts)
            {
                var original = all["ui/uld/" + part.Key[prefix.Length..]];
                Check(part.W == original.W && part.H == original.H && ReferenceEquals(part.Rgba, original.Rgba),
                    "Shared pixel generation " + part.Key);
                Check(part.Family == prefix + original.Family["ui/uld/".Length..] && part.Expected == original.Expected,
                    "Independent family " + part.Key);
            }
        }

        var pack = new TexturePack(finish);
        foreach (var part in uld)
        {
            int w = part.W, h = part.H;
            switch (part.Key)
            {
                case "ui/uld/img02/windowa_bgnormal_hv.tex": ++w; break;
                case "ui/uld/img03/windowpvp_bgnormal_corner_hr1.tex": w = h = 0; break;
                case "ui/uld/img05/windowa_bgnormal_v_hr1.tex": ++h; break;
                case "ui/uld/img03/buttona.tex": w *= 2; h *= 2; break;
            }
            pack.Add(part, w, h);
        }
        var saved = pack.Write(directory);
        // Two nine-file WindowA sets, one eight-file PvP set and one button.
        Check(saved.Skipped == 27 && saved.Textures == uld.Length - 27, "Variant dependency counts");
        using var archive = ZipFile.OpenRead(saved.File);
        using var meta = archive.GetEntry("meta.json")!.Open();
        using var doc = JsonDocument.Parse(meta);
        var files = doc.RootElement.GetProperty("DefaultData").GetProperty("Files");
        foreach (var part in uld)
        {
            string key = part.Key;
            bool high = key.EndsWith("_hr1.tex", StringComparison.Ordinal);
            bool omit = key.StartsWith("ui/uld/img02/windowa_", StringComparison.Ordinal) && !high ||
                        key.StartsWith("ui/uld/img03/windowpvp_", StringComparison.Ordinal) && high ||
                        key.StartsWith("ui/uld/img05/windowa_", StringComparison.Ordinal) && high ||
                        key == "ui/uld/img03/buttona.tex";
            Check(files.TryGetProperty(key, out var target) == !omit &&
                (omit ? archive.GetEntry("files/" + key) == null : target.GetString() == "files/" + key &&
                    archive.GetEntry("files/" + key)?.Length == 80 + part.W * part.H * 4),
                "Variant scope and resolution " + key);
        }
    }
}
