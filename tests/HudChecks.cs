using SentinelPrism;
using SentinelCore.UI;
using System.Text.Json;
using System.Numerics;

internal static class HudChecks
{
    internal static void Run()
    {
        int checks = 0;
        void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException("HUD appearance · " + message);
            checks++;
        }

        var ids = NativeCatalog.Groups.Where(g => g.Hud).Select(g => g.Id).ToHashSet();
        Require(ids.Count == 14 && ids.SetEquals(HudStudio.Ids), "Every native group has a shared editor");
        var legacy = new Settings { EnabledGroups = ["party", "parameters", "casts", "menus"] };
        var before = JsonSerializer.Serialize(legacy);
        var original = legacy.Style(legacy.Base, false);
        var withHud = HudAppearance.Apply(original, id =>
            HudStudio.Resolve(new(), id == "parameters", true, legacy.Groups.Contains(id)));
        Require(!withHud.Groups.Contains("parameters") && withHud.Groups.Contains("casts") &&
            withHud.Groups.Contains("party") && withHud.Groups.Contains("menus") && !withHud.Groups.Contains("limit"),
            "Only an active replacement claims a group");
        var withoutHud = HudAppearance.Apply(original, id =>
            HudStudio.Resolve(new(), false, true, legacy.Groups.Contains(id)));
        Require(withoutHud.Groups.SequenceEqual(original.Groups), "Prism independently retains legacy choices");
        var off = HudAppearance.Apply(original, id => HudStudio.Resolve(new() { Enabled = true }, false, false, true));
        Require(off.Groups.SequenceEqual(["menus"]), "No native HUD styling before build approval");
        foreach (var id in ids)
        {
            var requested = new HudLook { Enabled = true, Mode = HudMode.Prism, Opacity = .35f,
                Background = 0xff0000ffu, Border = 0xffff0000u };
            var themed = HudAppearance.Apply(original, other => HudStudio.Resolve(
                other == id ? requested : new HudLook { Mode = HudMode.Native }, true, true, false));
            var local = themed.ForGroup(id);
            Require(themed.Groups.Length == 2 && themed.Groups.Contains(id) &&
                local.Tint == Vector3.UnitX && local.Accent == Vector3.UnitZ && local.Opacity == .35f,
                "Explicit Prism override " + id);
            Require(themed.ForGroup("menus").Tint == original.Tint &&
                ReferenceEquals(local, themed.ForGroup(id)), "Isolated and cached " + id);
            Require(!local.Enabled && local.Panels == original.Panels, "Cannot activate Prism " + id);
        }
        foreach (var f in Finish.Themes)
        {
            var palette = HudAppearance.Theme(f);
            var inherited = HudAppearance.Apply(original, id => HudStudio.Resolve(
                new() { Enabled = true, FollowTheme = true }, false, true, false, palette)).ForGroup("party");
            Require(inherited.Tint == Finish.Rgb(f.Tint) && inherited.Accent == Finish.Rgb(f.Accent) &&
                inherited.Opacity == f.Opacity / 100f, "Round-trip " + f.Theme);
        }
        var fallback = HudAppearance.Apply(original, id => HudStudio.Resolve(
            new() { Mode = HudMode.Combined, Enabled = true }, false, true, false));
        Require(fallback.Groups.Contains("parameters"), "Missing HUD falls back to Prism");
        var replacement = HudAppearance.Apply(original, id => HudStudio.Resolve(
            new() { Mode = HudMode.Combined, Enabled = true }, true, true, false, HudAppearance.Theme(legacy.Base)));
        Require(replacement.Groups.SequenceEqual(["menus"]), "Combined never tints the native element twice");
        Require(JsonSerializer.Serialize(legacy) == before, "Ownership changes do not migrate or rewrite legacy settings");

        using var feature = new Feature(legacy, () => throw new InvalidOperationException("Unexpected save"));
        using var reply = JsonDocument.Parse(feature.Control("status"));
        var groups = reply.RootElement.GetProperty("Groups").EnumerateArray().Where(x => x.GetProperty("Hud").GetBoolean()).ToList();
        Require(groups.Count == ids.Count && groups.All(x => !x.GetProperty("Reserved").GetBoolean()),
            "Legacy Hub consumers no longer disable controls");
        Console.WriteLine($"Prism shared HUD appearance · {checks} checks passed");
    }
}
