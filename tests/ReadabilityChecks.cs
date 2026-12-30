using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface=SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void Readability()
    {
        ContrastChecks();
        AtkTextureResource resource = new(){TexPathHash=IconArt.PathHash("ui/uld/WindowA_BgNormal_Corner.tex")};
        AtkUldAsset asset=default;
        asset.AtkTexture.TextureType=TextureType.Resource;
        asset.AtkTexture.Resource=&resource;
        AtkUldPart part=new(){UldAsset=&asset,Width=32,Height=64};
        AtkUldPartsList list=new(){Parts=&part,PartCount=1};
        NativeAtlas.Plate* plates=stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i=0; i<(int)Surface.Count; i++) plates[i]=new(){List=list,Slice=8};
        CheckBookAndPanels(&list,plates);
        int first=checks;
        var frame=Grid(&list,2);
        AtkTextNode title=default;
        title.TextColor.RGBA=0xff1a1824;
        var text=(AtkResNode*)&title;
        text->Type=NodeType.Text;
        text->NodeFlags=NodeFlags.Visible;
        text->Width=192;
        text->Height=20;
        text->Color.A=188;
        text->Alpha_2=174;
        var original=title;
        AtkResNode root=new(){Type=NodeType.Res,NodeFlags=NodeFlags.Visible,Width=360,Height=300};
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        AtkResNode** nodes=stackalloc AtkResNode*[2];
        nodes[0]=(AtkResNode*)&frame;
        nodes[1]=text;
        Manager(&unit.UldManager,nodes,2);
        NativeDraw draw=new();
        foreach(string name in new[]{"CharacterClass","MiragePrismMiragePlate","AchievementInfo","ConfigCharacter",
            "HudLayoutCurrentWindow","SelectYesno","RecommendEquip","AirShipExplorationDetail"})
        {
            draw.Begin(&unit,Group(name),Style,plates,1,name);
            Check(title.TextColor.G>=240 && text->Alpha_2==174 && text->Color.A==188 &&
                frame.PartsList==&plates[(int)Surface.Window].List,"Dark caption contrast "+name);
            draw.Restore();
            Check(Same(&title,&original) && frame.PartsList==&list,"Caption restored "+name);
        }
        title.TextColor.RGBA=0xff1414f0;
        var warning=title;
        draw.Begin(&unit,Group("AchievementInfo"),Style,plates,2,"AchievementInfo");
        Check(Same(&title,&warning),"Preserve warning and rarity colours");
        draw.Restore();
        Console.WriteLine($"Prism native caption regression checks · {checks-first} passed");
    }
}
