using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void MapsAndWindows()
    {
        int start = checks;
        AtkTextureResource resource = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &stock, Width = 64, Height = 64 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 10 };
        AtkUnitBase unit = default;
        AtkResNode root = new() { Type = NodeType.Res, Width = 420, Height = 498, NodeFlags = NodeFlags.Visible };
        unit.RootNode = &root;
        var canvas = Grid(&list, 4, 420, 498);
        var originalCanvas = canvas;
        var art = OuterImage(&list, 42, 400, 482);
        var originalArt = art;
        AtkResNode** nodes = stackalloc AtkResNode*[3];
        nodes[0] = (AtkResNode*)&canvas;
        nodes[1] = (AtkResNode*)&art;
        Manager(&unit.UldManager,nodes,2);
        var draw = new NativeDraw();
        foreach (string name in new[] { "TelepotTown", "FishingNote", "_NaviMap", "AreaMap", "TofuEdit", "TofuPreview" })
        {
            draw.Begin(&unit,Group(name),Style,plates,10,name);
            Check(draw.Canvas && draw.Count == 0 && Same(&art,&originalArt) && Same(&canvas,&originalCanvas),
                "No generic fog on " + name);
            draw.Restore();
        }
        resource.TexPathHash = IconArt.PathHash("ui/uld/AreaMap_hr1.tex");
        draw.Begin(&unit,Group("AreaMap"),Style,plates,11,"AreaMap");
        Check(canvas.PartsList == &plates[(int)Surface.MapEdge].List && Same(&art,&originalArt),
            "Decorate only confirmed map trim");
        draw.Restore();
        Check(Same(&canvas,&originalCanvas), "Map trim restored");
        var edge = GlassAtlas.Render(Style,80,80,Surface.MapEdge);
        for (int y=5; y<75; y++)
        for (int x=5; x<75; x++)
            if (x is >= 20 and < 60 || y is >= 20 and < 60)
                if (edge[(y*80+x)*4+3] != 0) throw new Exception("Map edge covers central pixels");

        resource.TexPathHash = 0;
        foreach (string name in new[] { "FreeCompanyProfile", "FreeCompanyActivity", "FreeCompanyMember",
            "PcSearchDetail", "PcSearchSelectLocation", "InputSearchComment", "BlackList", "CWLSMember",
            "CountDownSettingDialog", "Marker", "TofuList", "RetainerListSort", "RetainerSellList", "LovmPaletteEdit",
            "ShopExchangeCurrency", "ShopExchangeCurrencyDialog", "MerchantShop", "TeleportSetting", "ContentsInfoDetail",
            "ContentsReplaySetting", "Dawn", "DawnStory", "DawnStoryMemberSelect" })
        {
            draw.Begin(&unit, Group(name), Style, plates, 20, name);
            Surface expected = name == "TofuList" ? Surface.Paper : Surface.Window;
            Check(canvas.PartsList == &plates[(int)expected].List && Same(&art,&originalArt), name + " window backing");
            draw.Restore();
            Check(Same(&canvas,&originalCanvas), name + " rollback");
        }
        Console.WriteLine($"Prism maps and secondary windows: {checks-start} passed");
    }
}
