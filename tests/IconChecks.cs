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
            Require(IconArt.ClassJob(family + 43) == IconArt.Beastmaster, "Beastmaster uses its own slot");
            Require(IconArt.ClassJob(family) < 0 && IconArt.ClassJob(family + 44) < 0, "Unassigned icon IDs");
        }
        uint[] glowing = [
            62301,62302,62303,62304,62305,62306,62307,62502,62503,62504,62505,62506,62507,62508,62509,
            62510,62511,62512,62401,62402,62403,62404,62405,62406,62407,62308,62408,62409,62309,62410,
            62411,62412,62413,62414,62415,62416,62417,62418,62419,62420,62421,62422
        ];
        for (int i = 0; i < glowing.Length; i++) Require(IconArt.ClassJob(glowing[i]) == i + 1, "Illuminated variant");
        Require(IconArt.ClassJob(62423) == IconArt.Beastmaster && IconArt.IsJob(IconArt.Beastmaster) &&
            !IconArt.IsJob(43) && IconArt.ClassJob(62424) < 0, "Illuminated Beastmaster, not the Character menu");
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
        Require(IconArt.Match("Character", &image) == IconArt.Beastmaster, "High resolution Beastmaster path");
        resource.TexPathHash = IconArt.PathHash("ui/icon/062000/062844.tex");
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
        for (int category = 0; category < 7; category++)
        {
            part.U = (ushort)(category % 3 * 64);
            part.V = (ushort)(category / 3 * 64);
            Require(IconArt.Match("ActionMenu", &image) == 43 + category, "Main Commands sidebar category");
        }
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

        part.U = part.V = 0;
        part.Width = part.Height = 40;
        var commands = new HashSet<int>();
        for (uint id = 1; id <= 97; ++id)
        {
            resource.IconId = id;
            int symbol = IconArt.Match("ActionMenu", &image);
            if (id is 12 or 14 or 15 or 34 or 40)
            {
                Require(symbol == -1, "Unassigned command ID");
                continue;
            }
            Require(symbol >= 0 && symbol < IconArt.Drawn && !IconArt.IsJob(symbol) && commands.Add(symbol),
                $"Unique, non-job command icon {id}");
            Require(IconArt.Match("Character", &image) == -1 && IconArt.Match("MountNoteBook", &image) == -1,
                "No numeric command matching on content panels");
            resource.IconId = 0;
            resource.TexPathHash = IconArt.PathHash(FormattableString.Invariant($"ui/icon/000000/{id:D6}_hr1.tex"));
            Require(IconArt.Match("ActionMenu", &image) == symbol, "High resolution command by exact path");
        }
        Require(commands.Count == 92 && IconArt.Command(96) > 128 && IconArt.Command(96) != IconArt.Beastmaster,
            "Bestiary and Beastmaster are distinct");
        resource.IconId = 98;
        Require(IconArt.Match("ActionMenu", &image) == -1, "Unknown command overrides known path");
        resource.IconId = 2301;
        Require(IconArt.Match("ActionMenu", &image) == -1, "Combat actions are not menu controls");
        resource.IconId = 0;
        resource.TexPathHash = IconArt.PathHash("ui/uld/CircleButtons.tex");
        part.Width = part.Height = 28;
        part.U = 56;
        Require(IconArt.Match("CharacterTitle", &image) == IconArt.TitleSort &&
            IconArt.Match("ContentsFinder", &image) == IconArt.TitleSort, "Shared sort button");
        part.Width = part.Height = 56;
        part.U = 112;
        Require(IconArt.Match("CharacterTitleSelect", &image) == IconArt.TitleSort, "Doubled sort coordinates");
        part.U++;
        Require(IconArt.Match("CharacterTitleSelect", &image) < 0, "No partial cell matches");
        part.U = 0; part.V = 168;
        Require(IconArt.Match("Character", &image) < 0, "Leave the active state overlay intact");
        part.Width = part.Height = 24;
        part.U = 72; part.V = 112;
        Require(IconArt.Match("Character", &image) == 63, "Headgear control");
        part.U = 24; part.V = 136;
        Require(IconArt.Match("Character", &image) == 62, "Preview eye");
        resource.TexPathHash = IconArt.PathHash("ui/uld/Character.tex");
        Require(IconArt.Match("Character", &image) < 0, "Do not repaint arbitrary equipment artwork");
    }
}
