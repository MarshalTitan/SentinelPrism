using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private void MapTrim(int parent, int index, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (!Visible(n) || n->Color.A == 0) return;
        float offset = parent >= 0 ? unit->UldManager.NodeList[parent]->X : 0;
        if (name == "TelepotTown" && n->Type == NodeType.NineGrid && plates != null &&
            unit->RootNode->Width >= 480 && n->Width >= 160 && n->Height >= 120 && n->X + offset >= -4 &&
            n->X + offset + n->Width <= unit->RootNode->Width * .53f && Sheet(n) is Asset.Shell or Asset.List)
        {
            PaintGrid(parent,index,Surface.Window,style,plates,0);
            return;
        }
        if (name == "AreaMap" && plates != null && n->Type == NodeType.NineGrid)
        {
            var sheet = Sheet(n);
            if (n->Width >= 160 && n->Height >= 140 && Full(n, unit->RootNode) &&
                sheet is Asset.Map or Asset.Shell)
                PaintGrid(parent,index,Surface.MapEdge,style,plates,0);
            else if (sheet == Asset.Map && n->Width >= 160 && n->Height is >= 14 and <= 40)
                PaintGrid(parent,index,Surface.Button,style,plates,0);
            return;
        }
        if (name != "_NaviMap" || parent >= 0 || n->Type != NodeType.Image ||
            n->Width is < 100 or > 320 || n->Height != n->Width || !unit->IsReady ||
            sizeof(AddonNaviMap) != 0x3A90 || !unit->Name[..9].SequenceEqual("_NaviMap\0"u8)) return;
        var map = (AddonNaviMap*)unit;
        if (n == (AtkResNode*)map->MapImage || n == (AtkResNode*)map->Mask ||
            n == (AtkResNode*)map->Sun || n == (AtkResNode*)map->WeatherIcon ||
            n == map->PlayerCone || Sheet(n) != Asset.Compass) return;
        // Keep all original transparent pixels and graduations on the dial.
        PaintGrid(-1,index,Surface.Window,style,null,0,tint:TintOnly.MapTrim);
    }
}
