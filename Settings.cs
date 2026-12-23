using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SentinelCore.UI;

namespace SentinelPrism;

public sealed partial class Settings : SentinelPreferences
{
    public bool Enabled { get; set; }
    public string ApprovedBuild { get; set; } = "";
    public bool Sync { get; set; }
    public bool PackOnly { get; set; }
    public bool Combat { get; set; } = true;
    public bool Crowded { get; set; } = true;
    public int CrowdLimit { get; set; } = 40;
    public int Interval { get; set; } = 200;
    public bool Buttons { get; set; } = true;
    public bool CrystalJobIcons { get; set; } = true;
    public bool CrystalIcons { get; set; } = true;
    public bool Tabs { get; set; } = true;
    public bool Rails { get; set; } = true;
    public bool Checks { get; set; } = true;
    public bool Panels { get; set; } = true;
    // A prepopulated mutable collection gets merged by some configuration readers.
    // A replacement array preserves a deliberate empty set and every opt-out on reload.
    internal HashSet<string> Groups { get; private set; } = new(NativeCatalog.Groups.Take(8).Select(g => g.Id));
    public string[] EnabledGroups
    {
        get => Groups.ToArray();
        set => Groups = new HashSet<string>(value ?? [], StringComparer.Ordinal);
    }
    public Finish Base { get; set; } = new();
    public Dictionary<string, Finish> Presets { get; set; } = new();
    public Dictionary<string, string> Links { get; set; } = new();

    internal void Repair()
    {
        ApprovedBuild ??= "";
        RepairAutomation();
        if (string.IsNullOrWhiteSpace(ApprovedBuild)) Enabled = false;
        Interval = Math.Clamp(Interval, 100, 2000);
        CrowdLimit = Math.Clamp(CrowdLimit, 10, 150);
        Groups ??= [];
        Groups.IntersectWith(NativeCatalog.Groups.Select(g => g.Id));
        if (Base?.Valid != true) Base = new();
        Presets = (Presets ?? []).Where(p => GoodLabel(p.Key) && p.Value?.Valid == true)
            .Take(48).ToDictionary();
        Links = (Links ?? []).Where(p => p.Key.Length <= 100 && p.Value != null && Presets.ContainsKey(p.Value))
            .Take(512).ToDictionary();
    }
    internal static bool GoodLabel(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= 32
        && text.All(c => char.IsLetterOrDigit(c) || " -+_'.".Contains(c));
    internal static string Character(ulong id) => id == 0 ? "" :
        "character/" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"SentinelPrism/{id:X16}")));

    internal string Resolve(string character, string activity, string profile)
    {
        if (character.Length == 0) return "";
        if (profile.Length > 0 && Links.TryGetValue(profile, out var p)) return p;
        if (Links.TryGetValue("activity/" + activity, out var a)) return a;
        return Links.GetValueOrDefault(character, "");
    }
    internal void Delete(string name)
    {
        Presets.Remove(name);
        foreach (var k in Links.Where(p => p.Value == name).Select(p => p.Key).ToArray()) Links.Remove(k);
    }

    internal void MenuControls()
    {
        Groups.UnionWith(["character", "menus"]);
        Tabs = true;
        CrystalIcons = true;
    }

    internal void AddWindowSet()
    {
        Groups.UnionWith(["character", "inventory", "equipment", "menus", "configuration", "collection",
            "activity", "duties", "craft", "gather", "travel", "progress", "social", "context", "item", "blu", "confirm", "retainer", "market", "shop", "supply", "letters", "workshop", "auxiliary", "layout", "glamour", "repairs"]);
    }

    internal static bool Reserved(string id) =>
        id is "parameters" or "casts" or "target" or "focus" or "experience" or "party" or "alliance" or "limit" or "tracker";
    internal NativeStyle Style(Finish f, bool hud, bool economize) => f.Style() with
    {
        Enabled = Enabled, PackOnly = PackOnly, Buttons = Buttons, Tabs = Tabs, Icons = CrystalIcons, JobIcons = CrystalJobIcons, Panels = Panels, Rails = Rails, Checks = Checks,
        Groups = NativeCatalog.Groups.Where(g => Groups.Contains(g.Id) && !(hud && Reserved(g.Id))).Select(g=>g.Id).ToArray(),
        IntervalMs = economize ? Math.Max(750, Interval) : Interval,
        ReducedMotion = economize || f.ReducedMotion, Quality = f.Quality
    };
}

// Only these cosmetic values can cross the clipboard. Never deserialize a Settings object from it.
public sealed record Finish
{
    public int Schema { get; init; } = 1;
    public string Theme { get; init; } = "Liquid Crystal";
    public uint Tint { get; init; } = 0x5266cd;
    public uint Accent { get; init; } = 0x0898ff;
    public int Quality { get; init; } = 1;
    public int Opacity { get; init; } = 84;
    public int Frost { get; init; } = 63;
    public int Contrast { get; init; } = 50;
    public int Border { get; init; } = 83;
    public int Reflection { get; init; } = 68;
    public int Shadow { get; init; } = 47;
    public int Rounding { get; init; } = 87;
    public int Hover { get; init; } = 55;
    public int Saturation { get; init; } = 78;
    public int Speed { get; init; } = 100;
    public bool ReducedMotion { get; init; }

    internal static readonly Finish[] Themes = [
        new(),
        new() { Theme = "Obsidian", Tint = 0x22282d, Accent = 0x23cc99, Rounding = 52, Reflection = 32 },
        new() { Theme = "Imperial", Tint = 0x27263c, Accent = 0xdca855, Rounding = 33, Shadow = 81 },
        new() { Theme = "Sakura", Tint = 0xad6999, Accent = 0xff92bf, Frost = 75 },
        new() { Theme = "Eclipse", Tint = 0x14141a, Accent = 0xb1c3d1, Opacity = 97, Reflection = 26 },
        new() { Theme = "Ember", Tint = 0x522235, Accent = 0xff6b36, Shadow = 72 },
        new() { Theme = "Arctic", Tint = 0x83b4d7, Accent = 0x0879e4, Contrast = 85, Frost = 91 }
    ];
    internal static readonly string[] Qualities = ["Performance", "Balanced", "High", "Ultra"];
    internal static Finish? Find(string? name) => Array.Find(Themes, x => x.Theme == name);
    internal static Vector3 Rgb(uint c) => new((c >> 16) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    internal static uint Pack(Vector3 c) => (uint)MathF.Round(c.X * 255) << 16 | (uint)MathF.Round(c.Y * 255) << 8 | (uint)MathF.Round(c.Z * 255);
    internal NativeStyle Style() => new()
    {
        Tint = Rgb(Tint), Accent = Rgb(Accent), Quality = Quality, Opacity = Opacity / 100f,
        Frost = Frost / 100f, Contrast = Contrast / 100f, Border = Border / 100f,
        Reflection = Reflection / 100f, Shadow = Shadow / 100f, Rounding = Rounding / 100f,
        Hover = Hover / 100f, Saturation = Saturation / 100f, Speed = Speed / 100f, ReducedMotion = ReducedMotion
    };

    private static readonly ThemeSpec LiquidShell = ThemeSpec.LiquidCrystal;
    internal Finish WithPalette(ThemeSpec t)
    {
        // The shell uses lighter text accents than the native atlas. Match the
        // stock colours by value so a renamed preset still pairs correctly.
        bool originalTint = t.Kind == LiquidShell.Kind && t.Card == LiquidShell.Card &&
            t.Secondary == LiquidShell.Secondary;
        bool originalAccent = (originalTint || t.Name == LiquidShell.Name && t.Kind == LiquidShell.Kind)
            && t.Accent == LiquidShell.Accent;
        return this with
        {
            Theme = t.Id switch { "imperial" => "Imperial", "obsidian" => "Obsidian", _ => "Liquid Crystal" },
            Tint = originalTint ? Themes[0].Tint : Pack(Vector3.Lerp(Rgb(t.Card), Rgb(t.Secondary), t.Id == "crystal" ? .53f : .15f)),
            Accent = originalAccent ? Themes[0].Accent : t.Accent,
            ReducedMotion = ReducedMotion || !t.Motion
        };
    }
    private static readonly JsonSerializerOptions Format = new()
    {
        MaxDepth = 3, AllowDuplicateProperties = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private static bool Pct(int i) => i is >= 0 and <= 100;
    internal bool Valid => Schema == 1 && Find(Theme) != null && (Tint | Accent) <= 0xffffff &&
        Quality is >= 0 and <= 3 && Opacity is >= 40 and <= 100 && Speed is >= 25 and <= 300 &&
        Pct(Frost) && Pct(Contrast) && Pct(Shadow) && Pct(Border) && Pct(Reflection) && Pct(Rounding) && Pct(Hover) && Pct(Saturation);
    internal string Export() => Valid ? JsonSerializer.Serialize(this, Format) : "";
    internal static Finish? Import(string? text)
    {
        if (text is not { Length: > 0 and <= 2048 }) return null;
        try
        {
            using var doc = JsonDocument.Parse(text, new() { MaxDepth = 3 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Schema",out _) ||
                !root.TryGetProperty("Tint",out _) || !root.TryGetProperty("Theme",out _)) return null;
            return JsonSerializer.Deserialize<Finish>(text,Format) is {Valid:true} f ? f : null;
        }
        catch (JsonException) { return null; }
    }
}
