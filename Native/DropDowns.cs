using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // Stock dropdowns use a CheckBox for the field and an AtkComponentList
    // for choices. A theme may also place their skins on the parent. Only
    // direct parts with a known backing sheet qualify for that second path.
    private static readonly Dictionary<uint, Surface> DropDownSkins = DropDownSheets();
    private static Dictionary<uint, Surface> DropDownSheets()
    {
        Dictionary<uint, Surface> sheets = [];
        foreach (string sheet in new[] { "DropDownA", "DropDownB", "DropDownList", "DropDownListA" })
            IconArt.RegisterSheet(sheets, sheet, Surface.Button);
        IconArt.RegisterSheet(sheets, "ListA", Surface.Tooltip);
        IconArt.RegisterSheet(sheets, "ListB", Surface.Tooltip);
        return sheets;
    }

    private static bool DropDownAsset(AtkResNode* node, Surface expected)
    {
        // The arrow shares DropDownA. It is an image, never a backing grid.
        var grid = (AtkNineGridNode*)node;
        var list = grid->PartsList;
        if (list == null || list->Parts == null || list->PartCount is 0 or > 4096 || grid->PartId >= list->PartCount)
            return false;
        var asset = list->Parts[grid->PartId].UldAsset;
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource) return false;
        var texture = asset->AtkTexture.Resource;
        return texture != null && texture->IconId is 0 or uint.MaxValue &&
            DropDownSkins.TryGetValue(texture->TexPathHash, out var skin) && skin == expected;
    }

    private void DropDown(int parent, AtkComponentBase* component, NativeStyle style, NativeAtlas.Plate* plates,
        ref int budget)
    {
        var control = (AtkComponentDropDownList*)component;
        var m = &component->UldManager;
        bool popup = control->IsOpen && style.Panels;
        var face = control->IsOpen ? Surface.Selected : Surface.Button;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var node = m->NodeList[i];
            if (!Visible(node)) continue;
            if (Backing(node, 32, 10))
            {
                if (node->Height <= 64 && DropDownAsset(node, Surface.Button))
                    PaintGrid(parent, i, face, style, plates, 0);
                else if (popup && DropDownAsset(node, Surface.Tooltip))
                    PaintGrid(parent, i, Surface.Tooltip, style, plates, 0);
                continue;
            }
            if (!IsComponent(node)) continue;
            var child = ((AtkComponentNode*)node)->Component;
            if (child == null) continue;
            bool field = child == (AtkComponentBase*)control->Checkbox;
            bool choices = popup && child == (AtkComponentBase*)control->List;
            if (field == choices || !Ready(child, (AtkComponentNode*)node)) continue;
            var sub = &child->UldManager;
            var type = ((AtkUldComponentInfo*)sub->Objects)->ComponentType;
            if (type != (field ? ComponentType.CheckBox : ComponentType.List)) continue;
            int backdrop = -1;
            long bestArea = 0;
            for (int j = 0; j < sub->NodeListCount && budget-- > 0; j++)
            {
                var part = sub->NodeList[j];
                if (!Backing(part, 32, 10)) continue;
                if (field)
                {
                    if (part->Height <= 64 && (part == ((AtkComponentButton*)child)->ButtonBGNode ||
                        DropDownAsset(part, Surface.Button)))
                        PaintGrid(parent, j, face, style, plates, 0, i);
                    continue;
                }

                // Preserve scroll controls, individual rows, selection and
                // hover timelines. Only change the popup's large back plate.
                if (part->Width < node->Width * .78f || part->Height < node->Height * .78f) continue;
                long area = (long)part->Width * part->Height;
                if (area > bestArea) { backdrop = j; bestArea = area; }
            }
            if (backdrop >= 0) PaintGrid(parent, backdrop, Surface.Tooltip, style, plates, 0, i);
        }
    }
}
