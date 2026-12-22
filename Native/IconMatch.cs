using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace SentinelPrism;

internal static unsafe partial class IconArt
{
    private enum Sheet { Main, Category, Fishing }

    // Only identify controls whose original meaning is established by a named
    // field, a ClassJob icon resource or an exact sprite sheet and cell. Never
    // infer meaning from display position, localized labels or child ordering.
    internal static int Match(string addonName, AtkImageNode* image, AtkComponentBase* parent = null, AtkUnitBase* unit = null)
    {
        if (addonName is not ("RecipeNote" or "Character" or "CharacterClass" or "CharacterInspect" or
            "PvPCharacter" or "PvPProfile" or "PvpProfile" or "PvpProfileAction" or "GearSetList" or "ConfigPartyListRoleSort" or
            "_MainCommand" or "_MainCross" or "SystemMenu" or "FishingNote" or "FishGuide2"))
            return -1;
        var node = (AtkResNode*)image;
        if (node == null || node->Type != NodeType.Image || (node->NodeFlags & NodeFlags.Visible) == 0 ||
            node->Width is < 8 or > 96 || node->Height is < 8 or > 96)
            return -1;
        var list = image->PartsList;
        if (list == null || list->PartCount is 0 or > 4096 || list->Parts == null || image->PartId >= list->PartCount)
            return -1;
        var part = &list->Parts[image->PartId];
        var asset = part->UldAsset;
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource) return -1;
        var resource = asset->AtkTexture.Resource;
        if (resource == null) return -1;

        if (addonName == "RecipeNote" && unit != null && unit->IsReady && sizeof(AddonRecipeNote) == 0x3480 &&
            unit->Name[..11].SequenceEqual("RecipeNote\0"u8))
        {
            var recipe = (AddonRecipeNote*)unit;
            var tabs = recipe->TabButtonImages;
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i].Value == image) return i == 8 ? 0 : 8 + i;
            if (recipe->RecipeFilterButtonImage == image) return 53;
        }

        bool menu = addonName is "_MainCommand" or "_MainCross" or "SystemMenu";
        bool fishing = addonName is "FishingNote" or "FishGuide2";
        if (!menu)
        {
            // ULD may load the texture by full path without setting IconId.
            // A nonzero ID is authoritative even if it is not a known job.
            int job = resource->IconId == 0 ? JobPaths.GetValueOrDefault(resource->TexPathHash, -1)
                : ClassJob(resource->IconId);
            if (!fishing || job == 18) return job;
        }
        if (!Sheets.TryGetValue(resource->TexPathHash, out var sheet)) return -1;
        if (fishing != (sheet == Sheet.Fishing)) return -1;
        return Cell(sheet, part->U, part->V, part->Width, part->Height);
    }

    // Default, framed, gearset and illuminated variants. Restrict each range
    // to known rows; gaps and future classes retain their native artwork.
    internal static int ClassJob(uint icon) => icon switch
    {
        >= 62001 and <= 62042 => (int)icon - 62000,
        >= 62101 and <= 62142 => (int)icon - 62100,
        >= 62801 and <= 62842 => (int)icon - 62800,
        >= 62301 and <= 62307 => (int)icon - 62300,
        >= 62502 and <= 62512 => (int)icon - 62494,
        >= 62401 and <= 62407 => (int)icon - 62382,
        62308 => 26, 62408 => 27, 62409 => 28, 62309 => 29,
        >= 62410 and <= 62422 => (int)icon - 62380,
        _ => -1
    };

    private static int Cell(Sheet sheet, int u, int v, int w, int h)
    {
        // ULD logical or doubled high-resolution coordinates. The centres
        // tolerate a 2-pixel inset for the transparent gutters of a cell.
        int scale = Math.Max(w, h) > 32 ? 2 : 1;
        if (Math.Min(w, h) < 16 * scale || Math.Max(w, h) > 32 * scale) return -1;
        int x = (2 * u + w) / scale, y = (2 * v + h) / scale;
        if (sheet == Sheet.Fishing)
        {
            // The guide, records and rod buttons occupy separate 56px cells.
            // Excludes progress checks, completion badges and all fish art.
            if (Math.Abs(y - 28) > 4) return -1;
            if (Math.Abs(x - 148) <= 4) return 51;
            if (Math.Abs(x - 204) <= 4) return 52;
            if (Math.Abs(x - 260) <= 4) return 18;
            return -1;
        }
        int column = x / 64, row = y / 64;
        if (Math.Abs(x % 64 - 32) > 4 || Math.Abs(y % 64 - 32) > 4) return -1;
        // MainCommand has one leading empty cell and a trailing status badge.
        if (sheet == Sheet.Main) return row == 0 && column is >= 1 and <= 7 ? 42 + column : -1;
        int category = 3 * row + column;
        return column < 3 && category < 7 ? 43 + category : -1;
    }

    private static readonly Dictionary<uint, Sheet> Sheets = TextureNames();
    private static readonly Dictionary<uint, int> JobPaths = JobTextureNames();

    private static Dictionary<uint, int> JobTextureNames()
    {
        var result = new Dictionary<uint, int>();
        for (uint icon = 62001; icon <= 62842; icon++)
        {
            int job = ClassJob(icon);
            if (job < 0) continue;
            string path = FormattableString.Invariant($"ui/icon/062000/{icon:D6}");
            uint standard = PathHash(path + ".tex"), high = PathHash(path + "_hr1.tex");
            result[standard] = result[~standard] = job;
            result[high] = result[~high] = job;
        }
        return result;
    }

    private static Dictionary<uint, Sheet> TextureNames()
    {
        var result = new Dictionary<uint, Sheet>();
        RegisterSheet(result, "MainCommand_Icon", Sheet.Main);
        RegisterSheet(result, "MainCommandCategory_Icon", Sheet.Category);
        RegisterSheet(result, "FishingNoteBook", Sheet.Fishing);
        return result;
    }

    internal static void RegisterSheet<T>(Dictionary<uint, T> result, string name, T value)
    {
        foreach (var theme in new[] { "", "light/", "third/", "fourth/" })
        foreach (var folder in new[] { "ui/uld/" + theme, "ui/" + theme + "uld/" })
        foreach (var suffix in new[] { ".tex", "_hr1.tex" })
        foreach (var stem in new[] { name, name.ToLowerInvariant() })
        {
            // Include raw and finalized forms, never a partial path match.
            uint crc = PathHash(folder + stem + suffix);
            result[crc] = result[~crc] = value;
        }
    }

    // AtkTextureResource.TexPathHash uses the full ASCII resource path.
    internal static uint PathHash(string exactPath)
    {
        uint crc = uint.MaxValue;
        foreach (char c in exactPath)
        {
            crc ^= c;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0);
        }
        return ~crc;
    }
}
