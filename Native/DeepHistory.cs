using System.Text;

namespace SentinelPrism;

internal sealed partial class DeepScan
{
    // Versioned summary only. No resource bytes, text, raw paths or addresses.
    // Native recognition never consults this file. Names are derived anew from
    // stock metadata on each scan, so cached labels remain opaque resource IDs.
    private const uint Schema = 0x31444C55;
    private const int RecordBytes = 4 + 32 + 7 * 4;
    private const int HeaderBytes = 4 + 8 + 8 + 8 + 4;
    private void Load(bool newerOnly=false)
    {
        if (file.Length == 0) return;
        try
        {
            if (!File.Exists(file)) return;
            using var stream = new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read | FileShare.Delete);
            if (stream.Length is < HeaderBytes or > HeaderBytes + RecordBytes * MaxLayouts) throw new InvalidDataException();
            using var input = new BinaryReader(stream);
            if (input.ReadUInt32() != Schema) throw new InvalidDataException();
            ulong version = input.ReadUInt64();
            var date = new DateTime(input.ReadInt64(),DateTimeKind.Utc);
            if (date > DateTime.UtcNow.AddMinutes(1)) throw new InvalidDataException();
            if (newerOnly && LastScan.HasValue && date <= LastScan.Value) return;
            var length = TimeSpan.FromTicks(input.ReadInt64());
            int count = input.ReadInt32();
            if (length < TimeSpan.Zero || count is <= 0 or > MaxLayouts ||
                stream.Length != HeaderBytes + count * RecordBytes) throw new InvalidDataException();
            var rows = new List<DeepLayout>(count);
            var seen = new HashSet<uint>();
            int ReadCount()
            {
                int number = input.ReadInt32();
                return number is >= 0 and <= 65536 ? number : throw new InvalidDataException();
            }
            for (int i=0; i<count; i++)
            {
                uint id = input.ReadUInt32();
                if (!seen.Add(id)) throw new InvalidDataException();
                ulong layout = input.ReadUInt64(), geometry = input.ReadUInt64(), asset = input.ReadUInt64(), controls = input.ReadUInt64();
                rows.Add(new($"ULD_{id:X8}", $"ui/uld/#{id:X8}",ReadCount(),ReadCount(),ReadCount(),ReadCount(),ReadCount(),ReadCount(),
                    [],["Saved summary · scan again for current stock resource names and details"])
                {
                    Identity = id, LayoutHash = layout, GeometryHash = geometry, AssetHash = asset,
                    ControlHash = controls, MissingTextures = ReadCount()
                });
            }
            Layouts = baseline = rows;
            ContrastBackground = null;
            Changes = [];
            pendingSave = false;
            done = total = failures = limited = textures = 0;
            Interlocked.Exchange(ref ticks,0);
            saved = version;
            LastScan = date;
            Duration = length;
            Bytes = stream.Length;
            Status = "Saved summary · rescan for details";
        }
        catch { Status = "Unreadable cache ignored"; }
    }

    private void Save()
    {
        string temp = file + ".tmp";
        try
        {
            using (var output = new BinaryWriter(new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)))
            {
                output.Write(Schema);
                output.Write(saved);
                output.Write(LastScan!.Value.Ticks);
                output.Write(Duration.Ticks);
                output.Write(baseline.Count);
                foreach (var row in baseline)
                {
                    output.Write(row.Identity);
                    output.Write(row.LayoutHash);
                    output.Write(row.GeometryHash);
                    output.Write(row.AssetHash);
                    output.Write(row.ControlHash);
                    output.Write(row.Nodes);
                    output.Write(row.Components);
                    output.Write(row.Matched);
                    output.Write(row.Missing);
                    output.Write(row.Protected);
                    output.Write(row.Issues);
                    output.Write(row.MissingTextures);
                }
            }
            File.Move(temp,file,true);
            Bytes = HeaderBytes + RecordBytes * baseline.Count;
            pendingSave = false;
            Writes++;
        }
        catch { Status = "Completed · cache could not be saved"; }
        finally { try { File.Delete(temp); } catch { } }
    }

    internal string Report(string kind = "all", string filter = "")
    {
        var b = new StringBuilder();
        b.AppendLine($"Deep UI Scan · {Summary}");
        b.AppendLine($"Last UTC {LastScan:u} · {Duration.TotalSeconds:F1}s · worker time including reads {ProcessingMs:F1}ms");
        b.AppendLine($"Resources {Done}/{Total} · texture checks {textures} · resource limits {limited} · unreadable {failures}");
        b.AppendLine($"Summary file {Bytes} bytes · committed writes {Writes} · no screenshots or character data");
        if (kind is "performance" or "perf") return b.ToString();
        b.AppendLine("Stock ULD candidates only. Runtime eligibility, visual contrast and conflicts require live verification.");
        if (kind=="conflicts") return b.ToString();
        bool Include(string value) => string.IsNullOrWhiteSpace(filter) || value.Contains(filter,StringComparison.OrdinalIgnoreCase);
        if (kind == "contrast")
        {
            if (!HasContrastData)
            {
                b.AppendLine(Running ? "Scan in progress." : "Run Deep UI Scan for current contrast data.");
                return b.ToString();
            }
            var risks = Layouts.Where(x => x.ContrastRisks > 0 && Include(x.Name))
                .OrderByDescending(x => x.ContrastRisks).ThenBy(x => x.Name,StringComparer.Ordinal).ToArray();
            b.AppendLine($"Potential text contrast risks · {risks.Sum(x => x.ContrastRisks)} labels in {risks.Length} layouts");
            b.AppendLine($"Estimated panel #{ContrastBackground:X6} at scan time. Actual backgrounds, alpha and dynamic text can differ.");
            foreach (var row in risks)
            {
                if (b.Length > 240000) { b.AppendLine("Report limited. Filter by layout."); break; }
                b.AppendLine($"{row.Name} · {row.ContrastRisks} candidates");
                foreach (var example in row.ContrastExamples) b.AppendLine("  "+example);
            }
            return b.ToString();
        }
        if (kind is "changes" or "all")
        {
            b.AppendLine("Changes compared with prior complete resource scan");
            foreach (string delta in Changes.Where(Include).Take(250)) b.AppendLine(delta);
            if (kind == "changes") return b.ToString();
        }
        bool review = kind is "review" or "developer" or "missing";
        var selected = Layouts.Where(x => (Include(x.Name) || x.Textures.Any(Include)) &&
            (!review || x.Issues > 0 || x.Missing > 0) && (kind!="new" || x.Added)).ToArray();
        foreach (var shared in selected.SelectMany(x=>x.Textures).GroupBy(x=>x,StringComparer.Ordinal)
            .Where(g=>g.Count()>1).OrderByDescending(g=>g.Count()).Take(20))
            b.AppendLine($"Shared {shared.Key} across {shared.Count()} layouts");
        foreach (var row in selected)
        {
            if (b.Length > 240000)
            {
                b.AppendLine("Report capped · filter by addon or sheet. Per-layout examples are bounded.");
                break;
            }
            b.AppendLine($"{row.Name} {row.Path} · nodes {row.Nodes} components {row.Components} structural candidates {row.Matched} missing {row.Missing} protected {row.Protected} issues {row.Issues} unresolved textures {row.MissingTextures}");
            foreach (var detail in row.Details)
                if (!review || !detail.Contains("candidate, destination",StringComparison.Ordinal))
                    b.AppendLine("  " + detail);
        }
        return b.ToString();
    }
}
