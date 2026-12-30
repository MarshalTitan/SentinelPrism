using System.Diagnostics;
using System.Text;
using Dalamud.Plugin.Services;

namespace SentinelPrism;

// One voluntary, bounded scan. The worker sees stock resources and immutable
// summaries only. The UI thread receives the finished result in Tick().
internal sealed partial class DeepScan : IDisposable
{
    private const int MaxLayouts = 3072, MaxTargets = 32768, MaxTextures = 4096;
    private readonly IDeepSource source;
    private readonly string file;
    private readonly HashSet<string> known = new(StringComparer.Ordinal);
    private readonly HashSet<int> unknown = [];
    private sealed record Result(DeepLayout[] Rows, string[] Difference, int Limited, int Failures,
        int Textures, long Elapsed, bool Complete, uint Panel);
    private Task<Result>? task;
    private CancellationTokenSource? cancel;
    private volatile bool suspended, slow;
    private volatile int done, total;
    private long ticks;
    private bool disposed, remember, pendingSave;
    private IReadOnlyList<DeepLayout> baseline = [];
    private ulong target, saved;
    private FileStream? lease;
    private int limited, failures, textures;
    internal int Writes { get; private set; }
    internal long Bytes { get; private set; }
    internal bool Running => task != null && cancel?.IsCancellationRequested == false;
    internal bool Paused => Running && suspended;
    internal int Done => done;
    internal int Total => total;
    internal double ProcessingMs => Interlocked.Read(ref ticks) * 1000d / Stopwatch.Frequency;
    internal string Status { get; private set; } = "Ready";
    internal DateTime? LastScan { get; private set; }
    internal TimeSpan Duration { get; private set; }
    internal IReadOnlyList<DeepLayout> Layouts { get; private set; } = [];
    internal uint? ContrastBackground { get; private set; }
    internal bool HasContrastData => ContrastBackground.HasValue;
    internal IReadOnlyList<string> Changes { get; private set; } = [];
    internal string Summary => Running ? $"{(Paused ? "Paused" : "Scanning")} · {Done}/{Total} resources" :
        $"{Layouts.Count} layouts · {Changes.Count} changes · {Status}";

    internal DeepScan(IDataManager data, string directory) : this(new DeepSource(data),directory) { }
    internal DeepScan(IDeepSource source, string directory)
    {
        this.source = source;
        file = string.IsNullOrEmpty(directory) ? "" : Path.Combine(directory, "prism-uld-v1.bin");
        Load();
    }

    // This lookup is intentionally independent of scan history. An index label,
    // stale disk cache or a negative result on a different build is not proof.
    internal bool Known(string addon)
    {
        if (disposed || !DeepSource.ValidName(addon) || addon.StartsWith("ULD_", StringComparison.Ordinal)) return false;
        if (known.Contains(addon)) return true;
        // A negative hint can never authorize styling. Do not retain arbitrary
        // non-game identifiers, even in the in-memory lookup cache.
        int hint = StringComparer.Ordinal.GetHashCode(addon);
        if (unknown.Contains(hint) || known.Count >= 4096) return false;
        try
        {
            if (source.Exists($"ui/uld/{addon}.uld")) { known.Add(addon); return true; }
            if (unknown.Count < 4096) unknown.Add(hint);
            return false;
        }
        catch { return false; }
    }

    private static ulong Build(string build) => DeepReader.Digest(Encoding.UTF8.GetBytes("ULD-1/" + build));
    internal bool NeedsUpdate(string build) => !Running && saved != 0 && !string.IsNullOrEmpty(build) && Build(build) != saved;
    internal void Start(string build, bool remember = true, bool ifOutdated = false, uint? panel = null)
    {
        if (disposed || task != null) return;
        this.remember = remember && file.Length > 0;
        if (this.remember)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                lease = new FileStream(file + ".busy",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,
                    1, FileOptions.DeleteOnClose);
            }
            catch (IOException) { Status = "Local cache busy. Retry later or disable saving."; return; }
            catch { this.remember = false; }
            // Other clients may have committed since this instance started.
            // Refresh inside the lease, then skip redundant automatic work.
            if (lease != null) Load(newerOnly:true);
        }
        if (ifOutdated && !NeedsUpdate(build))
        {
            Release();
            return;
        }
        target = string.IsNullOrEmpty(build) ? 0 : Build(build);
        done = total = 0;
        known.Clear();
        unknown.Clear();
        suspended = false;
        Interlocked.Exchange(ref ticks,0);
        cancel = new();
        Status = "Reading stock UI definitions";
        var snapshot = baseline;
        bool compare = snapshot.Count != 0;
        var token = cancel.Token;
        uint background = panel ?? SentinelCore.UI.ThemeSpec.LiquidCrystal.Card;
        task = Task.Run(() => Run(snapshot,compare,token,background),token);
    }

    internal void Pause(bool paused) { if (Running) suspended = paused; }

    internal void Stop()
    {
        if (task == null) return;
        cancel?.Cancel();
        suspended = false;
        Status = "Cancelled · previous results retained";
        Tick();
    }

    internal void Tick(bool background = false)
    {
        slow = background;
        if (task is not { IsCompleted:true } work) return;
        try
        {
            if (work.IsFaulted)
            {
                _ = work.Exception;
                Status = "Scan incomplete · previous results retained";
                return;
            }
            if (work.IsCanceled || cancel!.IsCancellationRequested) return;
            var result = work.GetAwaiter().GetResult();
            if (result.Rows.Length == 0)
            {
                Status = "No readable stock ULDs · previous results retained";
                return;
            }
            Layouts = result.Rows;
            ContrastBackground = result.Rows.Any(row => !row.Incomplete) ? result.Panel : null;
            Changes = result.Difference;
            limited = result.Limited;
            failures = result.Failures;
            textures = result.Textures;
            Duration = TimeSpan.FromMilliseconds(result.Elapsed);
            LastScan = DateTime.UtcNow;
            Status = failures + limited > 0 ? $"Done · {failures} unreadable, {limited} resource limits" : "Complete · visual review pending";
            UpdateBaseline(result);
        }
        finally
        {
            Release();
        }
    }

    private void UpdateBaseline(Result result)
    {
        // One unsupported layout should neither erase its previous signature
        // nor prevent unrelated, valid additions from being saved. Only a
        // complete pass can establish that a previously known layout vanished.
        IReadOnlyList<DeepLayout> next = result.Rows;
        if (!result.Complete)
        {
            var valid = result.Rows.Where(x => !x.Incomplete).ToList();
            if (valid.Count == 0) return;
            var seen = valid.Select(x => x.Identity).ToHashSet();
            valid.AddRange(baseline.Where(x => !seen.Contains(x.Identity)).Take(MaxLayouts-valid.Count));
            next = valid;
        }
        pendingSave |= saved != target || next.Count != baseline.Count ||
            result.Rows.Any(x => !x.Incomplete && (x.Added || x.Changed));
        baseline = next;
        saved = target;
        if (remember && pendingSave && saved != 0) Save();
    }

    private void Release()
    {
        task = null;
        cancel?.Dispose();
        cancel = null;
        lease?.Dispose();
        lease = null;
    }

    private async Task<Result> Run(IReadOnlyList<DeepLayout> baseline, bool compare, CancellationToken token, uint panel)
    {
        var elapsed = Stopwatch.StartNew();
        var cost = Stopwatch.StartNew();
        var byKey = baseline.ToDictionary(x=>x.Identity);
        var output = new List<DeepLayout>();
        var changes = new List<string>();
        var seen = new HashSet<uint>();
        var cache = new Dictionary<string,DeepTexture>(StringComparer.Ordinal);
        int errors = 0, skipped = 0;
        DeepTexture Resolve(string path)
        {
            token.ThrowIfCancellationRequested();
            if (cache.TryGetValue(path,out var existing)) return existing;
            if (cache.Count >= MaxTextures) { skipped++; return new(0,0,0,true); }
            return cache[path] = source.Texture(path,token);
        }
        token.ThrowIfCancellationRequested();
        var colours = source.Colours(token);
        token.ThrowIfCancellationRequested();
        var items = source.Targets(token).Take(MaxTargets + 1).OrderByDescending(x=>x.Named).ToArray();
        total = Math.Min(items.Length, MaxTargets);
        if (items.Length > total) skipped++;
        for (int i = 0; i < total; i++)
        {
            token.ThrowIfCancellationRequested();
            if (suspended || cost.Elapsed.TotalMilliseconds >= (slow ? 1 : 3) || i > 0 && i % 32 == 0)
            {
                Interlocked.Add(ref ticks,cost.ElapsedTicks);
                do { await Task.Delay(suspended ? 75 : slow ? 55 : 12,token).ConfigureAwait(false); } while (suspended);
                cost.Restart();
            }
            if (output.Count >= MaxLayouts) { skipped++; break; }
            var item = items[i];
            done = i+1;
            if (!seen.Add(item.Key)) continue;
            DeepLayout row;
            try
            {
                var bytes = item.Read();
                token.ThrowIfCancellationRequested();
                if (bytes == null || !DeepReader.IsLayout(bytes))
                {
                    if (item.Named) throw new InvalidDataException();
                    continue;
                }
                row = new DeepReader(Resolve, colours, token, panel).Read(item.Name,item.Path,bytes);
            }
            catch (OperationCanceledException) { throw; }
            catch
            {
                errors++;
                row = new(item.Name,item.Path,0,0,0,0,0,1,[],["Unreadable, unsupported or out-of-bounds ULD. Preserved."]) { Incomplete=true };
            }
            row.Identity = item.Key;
            if (byKey.Remove(item.Key, out var previous))
            {
                var diff = Difference(previous,row);
                if (diff.Length > 0)
                {
                    row = row with { Changed = true };
                    changes.Add($"{row.Name} · {diff}");
                }
            }
            else if (compare)
            {
                row = row with { Added = true };
                changes.Add($"{row.Name} · new layout");
            }
            output.Add(row);
        }
        if (source is DeepSource stock) skipped += stock.Limited;
        // An incomplete traversal cannot establish that a previous ULD vanished.
        bool complete = errors == 0 && items.Length <= MaxTargets && output.Count < MaxLayouts;
        if (complete)
            foreach (var missing in byKey.Values)
                changes.Add($"{missing.Name} · previously indexed layout now unavailable");
        Interlocked.Add(ref ticks,cost.ElapsedTicks);
        return new(output.OrderBy(x=>x.Name,StringComparer.Ordinal).ToArray(),changes.ToArray(),
            skipped,errors,cache.Count,elapsed.ElapsedMilliseconds,complete,panel);
    }

    private static string Difference(DeepLayout old, DeepLayout current)
    {
        if (current.Incomplete) return "needs revalidation";
        var labels = new List<string>();
        if (old.Components != current.Components)
            labels.Add($"components {old.Components} → {current.Components}");
        if (old.ControlHash != current.ControlHash) labels.Add("structure changed");
        if (old.GeometryHash != current.GeometryHash) labels.Add("dimensions or placement changed");
        if (old.AssetHash != current.AssetHash) labels.Add("textures changed");
        if (old.Matched != current.Matched || old.Missing != current.Missing) labels.Add("recheck controls");
        if (old.LayoutHash != current.LayoutHash && labels.Count == 0) labels.Add("layout changed");
        return string.Join(", ", labels);
    }

    internal void Clear()
    {
        Stop();
        Layouts = baseline = [];
        ContrastBackground = null;
        Changes = [];
        LastScan = null;
        Duration = TimeSpan.Zero;
        saved = 0;
        pendingSave = false;
        known.Clear();
        unknown.Clear();
        failures = limited = textures = 0;
        Status = "Cleared";
        if (file.Length == 0) return;
        try { File.Delete(file); Bytes = 0; }
        catch { Status = "Memory cleared · cache unavailable"; }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Stop();
        if (task != null)
        {
            try { task.Wait(250); }
            catch { /* cancellation or unavailable game data */ }
            Release();
        }
        known.Clear();
        unknown.Clear();
        Layouts = baseline = [];
        ContrastBackground = null;
        Changes = [];
    }
}
