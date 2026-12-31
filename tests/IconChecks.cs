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
        MenuResources();
        Console.WriteLine($"Prism icon checks passed for {IconArt.Drawn} original glyphs and synthetic ULD resources");
    }

    private static void MenuResources()
    {
        AtkTextureResource resource = default;
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &asset, Width = 32, Height = 32 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        AtkImageNode face = new() { PartsList = &list };
        var n = (AtkResNode*)&face;
        n->Type = NodeType.Image;
        n->NodeFlags = NodeFlags.Visible;
        n->Width = n->Height = 24;
        foreach (var id in new uint[] { 0, uint.MaxValue, 16, 0xFEFE })
        foreach (var folder in new[] { "", "img01/", "img02/", "img03/", "img04/", "img05/" })
        foreach (int scale in new[] { 1, 2 })
        {
            resource.IconId = id;
            string suffix = scale == 2 ? "_hr1.tex" : ".tex";
            uint strip = IconArt.PathHash("ui/uld/" + folder + "MainCommand_Icon" + suffix);
            uint palette = ~IconArt.PathHash("ui/uld/" + folder + "maincommandcategory_icon" + suffix);
            // Include the 32px cropped high-resolution face.
            foreach (int size in new[] { 16, 28, 32 })
            {
                part.Width = part.Height = (ushort)(size * scale);
                int inset = (32 - size) / 2;
                for (int category = 0; category < 7; ++category)
                {
                    resource.TexPathHash = strip;
                    part.U = (ushort)((32 * (category + 1) + inset) * scale);
                    part.V = (ushort)(inset * scale);
                    Require(IconArt.Match("_MainCommand", &face) == 43 + category, "Red menu bar category");
                    resource.TexPathHash = palette;
                    part.U = (ushort)((32 * (category % 3) + inset) * scale);
                    part.V = (ushort)((32 * (category / 3) + inset) * scale);
                    Require(IconArt.Match("ActionMenu", &face) == 43 + category, "Main Commands category");
                }
            }
            resource.TexPathHash = strip;
            part.U = part.V = 0;
            Require(IconArt.Match("_MainCommand", &face) < 0, "Leading slot stays native even with incidental ID");
            part.U = (ushort)(256 * scale);
            Require(IconArt.Match("_MainCommand", &face) < 0, "Badge excluded before numeric matching");
        }

        AtkComponentIcon icon = default;
        var parent = (AtkComponentBase*)&icon;
        AtkComponentNode owner = default;
        owner.Component = parent;
        parent->OwnerNode = &owner;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Icon };
        parent->UldManager.BaseType = AtkUldManagerBaseType.Component;
        parent->UldManager.Objects = (AtkUldObjectInfo*)&type;
        icon.IconImage = &face;
        part.Width = part.Height = 40;
        part.U = part.V = 0;
        resource.TexPathHash = 0;
        foreach (uint id in new uint[] { 0, uint.MaxValue })
        {
            resource.IconId = id;
            for (uint command = 1; command <= 97; ++command)
            {
                icon.IconId = command;
                Require(IconArt.Match("ActionMenu", &face, parent) == IconArt.Command(command), "Typed action command");
            }
            icon.IconId = 4;
            var border = face;
            icon.FrameIcon = &border;
            Require(IconArt.Match("ActionMenu", &border, parent) < 0, "Skip frame art");
            owner.Component = null;
            Require(IconArt.Match("ActionMenu", &face, parent) < 0, "Stale typed owner");
            owner.Component = parent;
            Require(IconArt.Match("Character", &face, parent) < 0, "No cross-window command");
            icon.IconId = 2301;
            Require(IconArt.Match("ActionMenu", &face, parent) < 0, "Keep combat art");
            icon.IconId = 62143;
            Require(IconArt.Match("CharacterClass", &face, parent) == IconArt.Beastmaster, "Typed class icon");
        }
        resource.IconId = 2301;
        icon.IconId = 4;
        Require(IconArt.Match("ActionMenu", &face, parent) < 0, "Active combat resource outranks stale component");
        resource.IconId = uint.MaxValue;
        icon.IconId = 0;
        foreach (string language in new[] { "", "de/", "fr/", "ja/", "en/" })
        foreach (string suffix in new[] { ".tex", "_hr1.tex" })
        {
            resource.TexPathHash = IconArt.PathHash("ui/icon/000000/" + language + "000004" + suffix);
            Require(IconArt.Match("ActionMenu", &face, parent) == IconArt.Command(4), "Command path with sentinel ID");
            resource.TexPathHash = ~IconArt.PathHash("ui/icon/062000/" + language + "062043" + suffix);
            Require(IconArt.Match("CharacterClass", &face) == IconArt.Beastmaster, "Job path with sentinel ID");
        }
        icon.IconId=62131;
        Require(IconArt.Match("CharacterClass",&face,parent)==IconArt.Beastmaster,
            "Loaded class texture wins over the previous row's cached component ID");
        resource.IconId=2301;
        Require(IconArt.Match("CharacterClass",&face,parent)<0,"Explicit non-job resources remain untouched");
        resource.IconId=uint.MaxValue;
        icon.IconId=0;
        resource.TexPathHash = IconArt.PathHash("ui/icon/000000/hq/000004.tex");
        Require(IconArt.Match("ActionMenu", &face, parent) < 0, "HQ items excluded");
        resource.TexPathHash = IconArt.PathHash("ui/uld/img03/CircleButtons_hr1.tex");
        part.Width = part.Height = 56;
        part.U = 112;
        Require(IconArt.Match("CharacterTitle", &face) == IconArt.TitleSort, "Sentinel shared control path");
        Console.WriteLine("PASS seven menu categories, both resolutions, six schemes, typed commands and localized paths");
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
            if (id is IconArt.Plus or IconArt.Minus)
            {
                int[] x=Enumerable.Range(0,mark.Length).Where(i=>mark[i]!=0).Select(i=>i%IconArt.Size).ToArray();
                Require(x.Min()>=6 && x.Max()<26 && x.Max()-x.Min()>=13 && x.Min()+x.Max()==31,
                    "Stepper glyph is centered and inset on the existing native node");
            }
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
        for (int category = 0; category < 12; category++)
        {
            part.U = (ushort)(category % 3 * 64);
            part.V = (ushort)(category / 3 * 64);
            Require(IconArt.Match("ActionMenu", &image) == MenuTiles.Category(category), "Main Commands, Orders and unused slots");
        }
        resource.TexPathHash = 0xd2f02197; // ui/uld/fishingnotebook_hr1.tex
        part.Width = part.Height = 28;
        part.V = 0; part.U = 60;
        Require(IconArt.Match("FishingNote", &image) == 51, "Fishing guide");
        part.U = 88;
        Require(IconArt.Match("FishingNote", &image) == 52, "Fishing records");
        part.U = 116;
        Require(IconArt.Match("FishGuide2", &image) == IconArt.Command(24), "Fishing rod");
        part.U = 60;
        Require(IconArt.Match("FishGuide2", &image) == IconArt.Command(50), "Fish records");
        part.U = 116;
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
        resource.TexPathHash = IconArt.PathHash("ui/uld/CharacterGearSet_hr1.tex");
        part.Width = 32; part.Height = 30;
        part.U = part.V = 0;
        Require(IconArt.Match("Character", &image) == IconArt.GearSetList, "Gear set list");
        part.U = 32;
        Require(IconArt.Match("Character", &image) == IconArt.UpdateGear, "Update gear");
        part.U = 64;
        Require(IconArt.Match("Character", &image) == IconArt.RecommendedGear, "Recommended gear");
        part.U = 0; part.V = 32;
        Require(IconArt.Match("Character", &image) == IconArt.GlamourPlates, "Glamour plates");
        part.U = 32;
        Require(IconArt.Match("Character", &image) < 0, "Unknown lower gear cell preserved");
        resource.TexPathHash = ~IconArt.PathHash("ui/uld/charactergearset.tex");
        part.Width = 54; part.Height = 50;
        part.U = 133; part.V = 5;
        Require(IconArt.Match("CharacterClass", &image) == IconArt.RecommendedGear &&
            IconArt.Match("ActionMenu", &image) < 0, "Inset HR gear cell, scoped to Character");
        part.Width = part.Height = 16;
        Require(IconArt.Match("Character", &image) < 0, "Small gear badge excluded");
        resource.TexPathHash = IconArt.PathHash("ui/uld/ToggleButton_hr1.tex");
        part.Width = part.Height = 20;
        part.U = 130; part.V = 0;
        Require(IconArt.Match("FishGuide2", &image) == IconArt.Command(24), "Fishing toggle");
        part.U = 150; part.V = 20;
        Require(IconArt.Match("FishGuide2", &image) == 50 &&
            IconArt.Match("CharacterClass", &image) == -1, "Spearfishing toggle scoped to fishing");
        part.Width = part.Height = 40;
        part.U = 260; part.V = 40;
        Require(IconArt.Match("FishGuide2", &image) == 50, "Doubled spearfishing toggle");
        part.U = 340;
        Require(IconArt.Match("FishGuide2", &image) == -1, "Unknown shared toggle cells preserved");
        part.Width = part.Height = 18;
        part.U = 64; part.V = 40;
        Require(IconArt.Match("CharacterClass", &image) == 65, "Combat disciplines");
        part.U = 100;
        Require(IconArt.Match("CharacterClass", &image) == IconArt.Command(22), "Trade disciplines");
        part.Width = part.Height = 28;
        part.U = 56; part.V = 0;
        resource.TexPathHash = IconArt.PathHash("ui/uld/CircleButtons.tex");
        foreach (string panel in new[] { "CrossWorldLinkshell", "CWLSMember", "CWLSOrganize", "FreeCompany",
            "FreeCompanyMember", "FreeCompanyActivity", "BlackList", "RetainerList", "RetainerListSort", "PcSearchDetail" })
        {
            part.U = 56;
            Require(IconArt.Match(panel, &image) == IconArt.TitleSort, "Shared sort icon on " + panel);
            part.U = 112;
            Require(IconArt.Match(panel, &image) == 56, "Shared refresh icon on " + panel);
        }
        resource.IconId = 62423;
        Require(IconArt.Match("FreeCompanyMember", &image) == IconArt.Beastmaster &&
            IconArt.Match("PcSearchSelectClass", &image) == IconArt.Beastmaster &&
            IconArt.Match("BlackList", &image) < 0, "Job glyphs scoped to member and search windows");
        resource.IconId = 0;

        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Button };
        AtkComponentButton button = default;
        AtkComponentBase* cm = (AtkComponentBase*)&button;
        AtkComponentNode parent = new() { Component = cm };
        cm->OwnerNode = &parent;
        cm->UldManager.Objects = (AtkUldObjectInfo*)&type;
        button.ButtonBGNode = node;
        recipe = default;
        unit = (AtkUnitBase*)&recipe;
        unit->Flags1A1 = 1;
        "RecipeNote\0"u8.CopyTo(unit->Name);
        resource.TexPathHash = IconArt.PathHash("ui/uld/CircleButtons.tex");
        part.U = 0;
        recipe.RecipeFilterButtonImage = &image;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == IconArt.Cog, "Recipe filter cog");
        recipe.RecipeFilterButtonImage = null;
        recipe.PreviousCategoryButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 59, "Previous crafting category");
        recipe.PreviousCategoryButton = null;
        recipe.NextCategoryButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 58, "Next crafting category");
        recipe.NextCategoryButton = null;
        recipe.PreviousPageButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 59, "Previous crafting page");
        recipe.PreviousPageButton = null;
        recipe.NextPageButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 58, "Next crafting page");
        resource.TexPathHash = IconArt.PathHash("ui/uld/img01/RecipeNoteBook.tex");
        part.U = 0; part.V = 36; part.Width = 36; part.Height = 26;
        image.Flags = ImageNodeFlags.FlipH;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 59, "Client mirrors next-page artwork");
        recipe.NextPageButton = null;
        recipe.PreviousPageButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 58, "Client mirrors previous-page artwork");
        recipe.PreviousPageButton = null;
        recipe.NextCategoryButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 59, "Client mirrors next-category artwork");
        recipe.NextCategoryButton = null;
        recipe.PreviousCategoryButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 58, "Client mirrors previous-category artwork");
        recipe.PreviousCategoryButton = null;
        Require(image.Flags == ImageNodeFlags.FlipH && IconArt.Match("RecipeNote", &image) == 59,
            "Untyped shared recipe cell keeps its original direction and flag");
        image.Flags = ImageNodeFlags.FlipV;
        recipe.NextPageButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 58, "Vertical flip keeps horizontal direction");
        recipe.NextPageButton = null;
        image.Flags = default;
        part.V = 72; part.Width = 72; part.Height = 52;
        Require(IconArt.Match("RecipeNote", &image) == 59, "Doubled shared recipe arrow cell");
        part.V++;
        Require(IconArt.Match("RecipeNote", &image) < 0, "Adjacent recipe art excluded");
        resource.TexPathHash = IconArt.PathHash("ui/uld/RecipeNoteBook_hr1.tex");
        part.U = 36; part.V = 87; part.Width = part.Height = 20;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == 0, "Recipe search");
        part.U = 62; part.V = 103;
        recipe.TrialSynthesisButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) < 0, "Preserve synthesis backing");
        button.ButtonBGNode = null;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == IconArt.TrialCraft, "Trial synthesis emblem");
        recipe.TrialSynthesisButton = null;
        recipe.QuickSynthesisButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == IconArt.Command(72), "Quick synthesis emblem");
        recipe.QuickSynthesisButton = null;
        recipe.SynthesizeButton = &button;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) == IconArt.Command(22), "Synthesis emblem");
        recipe.SynthesizeButton = null;
        Require(IconArt.Match("RecipeNote", &image, cm, unit) < 0, "Unrelated recipe ornament");
        resource.TexPathHash = IconArt.PathHash("ui/uld/ToggleButton.tex");
        part.U = 80; part.V = 76;
        Require(IconArt.Match("RecipeNote", &image) == IconArt.RecipeLevels, "Recipe levels toggle");
        part.U = 140;
        Require(IconArt.Match("RecipeNote", &image) == IconArt.Command(2), "Bag tab");
        part.U = 160;
        Require(IconArt.Match("RecipeNote", &image) == IconArt.Command(65), "Special recipe tab");
        part.U = part.V = 0; part.Width = part.Height = 28;
        foreach (string theme in new[] { "img01", "img02", "img03", "img04", "img05" })
        {
            resource.TexPathHash = IconArt.PathHash($"ui/uld/{theme}/CircleButtons.tex");
            Require(IconArt.Match("Character", &image) == IconArt.Cog, "Standard theme folder " + theme);
            resource.TexPathHash = ~IconArt.PathHash($"ui/uld/{theme}/circlebuttons_hr1.tex");
            Require(IconArt.Match("Character", &image) == IconArt.Cog, "HR theme folder " + theme);
        }
        foreach (string wrong in new[] { "ui/img01/uld/", "ui/uld/img06/", "ui/uld/img1/", "ui/uld/img03/other/" })
        {
            resource.TexPathHash = IconArt.PathHash(wrong + "CircleButtons.tex");
            Require(IconArt.Match("Character", &image) < 0, "Skip unsupported theme folder " + wrong);
        }
        resource.TexPathHash = IconArt.PathHash("ui/uld/CircleButtons.tex");
        foreach (string panel in new[] { "Dawn", "DawnStory", "DawnStoryMemberSelect", "ShopExchangeCurrency", "MerchantShop" })
        {
            Require(IconArt.Match(panel, &image) == IconArt.Cog, "Settings control on " + panel);
            resource.IconId = 62143;
            Require(IconArt.Match(panel, &image) == IconArt.Beastmaster, "Job on " + panel);
            resource.IconId = 0;
        }
        button.ButtonBGNode = node;

        AddonAreaMap map = default;
        map.ZoomInButton = &button;
        unit = (AtkUnitBase*)&map;
        unit->Flags1A1 = 1;
        "AreaMap\0"u8.CopyTo(unit->Name);
        part.U = 28;
        resource.TexPathHash = IconArt.PathHash("ui/uld/NumericStepperB.tex");
        Require(IconArt.Match("AreaMap", &image, cm, unit) == IconArt.Plus, "Typed world map zoom in");
        part.U = 0;
        Require(IconArt.Match("AreaMap", &image, cm, unit) < 0, "Mismatched world map button and stepper face");
        map.ZoomInButton = null;
        map.ZoomOutButton = &button;
        Require(IconArt.Match("AreaMap", &image, cm, unit) == IconArt.Minus, "Typed world map zoom out");
        map.ZoomOutButton = null;
        map.MapUpButton = &button;
        resource.TexPathHash = IconArt.PathHash("ui/uld/AreaMap.tex");
        Require(IconArt.Match("AreaMap", &image, cm, unit) == 60, "Parent map button");
        Require(IconArt.Match("AreaMap", &image, null, unit) < 0, "Map canvas image excluded");
        map.MapUpButton = null;
        Require(IconArt.Match("AreaMap", &image, cm, unit) < 0, "Unknown world map button excluded");

        AddonNaviMap mini = default;
        mini.ZoomInButton = &button;
        unit = (AtkUnitBase*)&mini;
        unit->Flags1A1 = 1;
        "_NaviMap\0"u8.CopyTo(unit->Name);
        part.U = 766; part.V = 360;
        resource.TexPathHash = IconArt.PathHash("ui/uld/NaviMap_hr1.tex");
        Require(IconArt.Match("_NaviMap", &image, cm, unit) == IconArt.Plus, "Typed minimap zoom in");
        button.ButtonBGNode = null;
        mini.ZoomInButton = null;
        mini.ZoomOutButton = &button;
        Require(IconArt.Match("_NaviMap", &image, cm, unit) < 0, "Unrelated minimap icon excluded");
        part.U = 710;
        Require(IconArt.Match("_NaviMap", &image, cm, unit) == IconArt.Minus, "Typed minimap zoom out");
        part.U = 355; part.V = 180; part.Width = part.Height = 14;
        Require(IconArt.Match("_NaviMap", &image, cm, unit) == IconArt.Minus, "Logical minimap zoom out");
        unit->Name[0] = 0;
        Require(IconArt.Match("_NaviMap", &image, cm, unit) < 0, "Wrong map unit excluded");
    }
}
