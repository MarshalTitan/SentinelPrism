using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;

internal static unsafe class IconChecks
{
    private static void Require(bool ok, string why)
    {
        if (!ok) throw new InvalidOperationException(why);
    }

    internal static void Run()
    {
        Artwork();
        ClassJobs();
        NativeSources();
        Console.WriteLine($"Prism icon checks passed for {IconArt.Drawn} original glyphs and synthetic ULD resources");
    }

    private static void Artwork()
    {
        var style = new NativeStyle();
        byte[] sheet = IconArt.Render(style);
        Require(IconArt.Drawn <= IconArt.Count && sheet.Length == IconArt.Width * IconArt.Height * 4, "Icon atlas dimensions");
        Require(sheet.AsSpan().SequenceEqual(IconArt.Render(style)), "Stable artwork");
        Require(!sheet.AsSpan().SequenceEqual(IconArt.Render(style with { Accent = new(1, .2f, .1f) })), "Appearance linked to icons");
        var unique = new HashSet<string>();
        var tile = new byte[IconArt.Size * IconArt.Size * 4];
        for (int id = 0; id < IconArt.Drawn; id++)
        {
            int left = id % IconArt.Columns * IconArt.Size;
            int top = id / IconArt.Columns * IconArt.Size;
            Require(sheet[(top * IconArt.Width + left) * 4 + 3] == 0, "Clear outer corners");
            IconArt.CopyCell(sheet, id, tile);
            for(int row=0;row<IconArt.Size;row++)
                Require(tile.AsSpan(row*IconArt.Size*4,IconArt.Size*4).SequenceEqual(
                    sheet.AsSpan(((top+row)*IconArt.Width+left)*4,IconArt.Size*4)), "One complete isolated glyph per texture");
            var mark = new byte[IconArt.Size * IconArt.Size];
            for (int y = 3; y < IconArt.Size - 3; y++)
            for (int x = 3; x < IconArt.Size - 3; x++)
            {
                int p = ((top + y) * IconArt.Width + left + x) * 4;
                if (sheet[p] > 215 && sheet[p + 1] > 215 && sheet[p + 2] > 215 && sheet[p + 3] > 245)
                    mark[y * IconArt.Size + x] = 1;
            }
            Require(mark.Count(x => x != 0) >= 30, $"Missing symbol {id}");
            Require(unique.Add(Convert.ToBase64String(mark)), $"Duplicate symbol {id}");
        }
    }

    private static void ClassJobs()
    {
        foreach (uint family in new uint[] { 62000, 62100, 62800 })
        {
            for (int i = 1; i <= 42; i++) Require(IconArt.ClassJob(family + (uint)i) == i, "Job icon identity");
            Require(IconArt.ClassJob(family) < 0 && IconArt.ClassJob(family + 43) < 0, "Unassigned icon IDs");
        }
        uint[] glowing = [
            62301,62302,62303,62304,62305,62306,62307,62502,62503,62504,62505,62506,62507,62508,62509,
            62510,62511,62512,62401,62402,62403,62404,62405,62406,62407,62308,62408,62409,62309,62410,
            62411,62412,62413,62414,62415,62416,62417,62418,62419,62420,62421,62422
        ];
        for (int i = 0; i < glowing.Length; i++) Require(IconArt.ClassJob(glowing[i]) == i + 1, "Illuminated variant");
        Require(IconArt.ClassJob(62501) < 0 && IconArt.ClassJob(62310) < 0 && IconArt.ClassJob(0) < 0, "Gaps preserved");
    }

    private static void NativeSources()
    {
        AtkTextureResource resource = new() { IconId = 62131 };
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &asset, Width = 32, Height = 32 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        AtkImageNode image = new() { PartsList = &list };
        var node = (AtkResNode*)&image;
        node->Type = NodeType.Image;
        node->NodeFlags = NodeFlags.Visible;
        node->Width = node->Height = 24;
        Require(IconArt.Match("CharacterClass", &image) == 31 && IconArt.Match("PvPCharacter", &image) == 31, "Character icon");
        Require(IconArt.Match("PvpProfile", &image) == 31 && IconArt.Match("PvpProfileAction", &image) == 31, "PvP icons");
        Require(IconArt.Match("Inventory", &image) < 0 && IconArt.Match("_ActionBar", &image) < 0, "Non-control images excluded");
        Require(IconArt.Match("FishingNote", &image) < 0 && IconArt.Match("Character", null) < 0, "Unrelated and missing");
        asset.AtkTexture.TextureType = TextureType.KernelTexture;
        Require(IconArt.Match("Character", &image) < 0, "No reapplication or kernel reinterpretation");
        asset.AtkTexture.TextureType = TextureType.Resource;
        image.PartId = 1;
        Require(IconArt.Match("Character", &image) < 0, "Outside part list");
        image.PartId = 0;

        resource.TexPathHash = 0xabf18693; // ui/icon/062000/062031.tex
        resource.IconId = 2301;
        Require(IconArt.Match("Character", &image) < 0, "A known path cannot override a nonzero, unrelated resource ID");
        resource.IconId = 0;
        Require(IconArt.Match("Character", &image) == 31, "Direct standard job texture");
        Require(IconArt.Match("_MainCommand", &image) < 0 && IconArt.Match("FishingNote", &image) < 0, "Restrict path fallback to relevant panels");
        resource.TexPathHash = ~0xb5700d80u; // ui/icon/062000/062512_hr1.tex
        Require(IconArt.Match("FishingNote", &image) == 18, "Direct high-resolution Fisher texture");
        resource.TexPathHash = 0x35757ec5; // ui/icon/062000/062043_hr1.tex
        Require(IconArt.Match("Character", &image) < 0, "Unknown job path");
        resource.TexPathHash = 0;
        AddonRecipeNote recipe = default;
        var unit = (AtkUnitBase*)&recipe;
        unit->Flags1A1 = 1;
        "RecipeNote\0"u8.CopyTo(unit->Name);
        Require(IconArt.Match("RecipeNote", &image, null, unit) < 0, "Leave recipe ingredients unchanged");
        for (int i = 0; i < 9; i++)
        {
            recipe.TabButtonImages[i] = &image;
            Require(IconArt.Match("RecipeNote", &image, null, unit) == (i < 8 ? 8 + i : 0), "Crafting control identity");
            recipe.TabButtonImages[i] = default;
        }
        recipe.RecipeFilterButtonImage = &image;
        Require(IconArt.Match("RecipeNote", &image, null, unit) == 53, "Recipe filter");
        unit->Name[0] = 0;
        Require(IconArt.Match("RecipeNote", &image, null, unit) < 0, "Verify actual unit before extended fields");

        resource.TexPathHash = 0xf734cde7; // ui/uld/MainCommand_Icon_hr1.tex
        Require(IconArt.Match("_MainCommand", &image) < 0, "Leading menu slot untouched");
        for (ushort i = 1; i <= 7; ++i)
        {
            part.U = (ushort)(32 * i);
            Require(IconArt.Match("_MainCommand", &image) == 42 + i, "Menu UV mapping");
        }
        part.U = 256;
        Require(IconArt.Match("_MainCommand", &image) < 0, "Menu status badges untouched");
        resource.TexPathHash = ~0x4f6c50c9u; // ui/uld/maincommandcategory_icon.tex
        part.Width = part.Height = 64;
        part.U = 0; part.V = 128;
        Require(IconArt.Match("_MainCross", &image) == 49, "Doubled category UVs");
        resource.TexPathHash = 0xd2f02197; // ui/uld/fishingnotebook_hr1.tex
        part.Width = part.Height = 28;
        part.V = 0; part.U = 60;
        Require(IconArt.Match("FishingNote", &image) == 51, "Fishing guide");
        part.U = 88;
        Require(IconArt.Match("FishingNote", &image) == 52, "Fishing records");
        part.U = 116;
        Require(IconArt.Match("FishGuide2", &image) == 18, "Fishing rod");
        Require(IconArt.Match("_MainCommand", &image) < 0, "No cross-addon sheet matches");
        resource.TexPathHash++;
        Require(IconArt.Match("FishGuide2", &image) < 0, "Identical UVs on unrelated textures excluded");
    }
}
