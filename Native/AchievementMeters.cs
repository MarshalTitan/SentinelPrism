using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // The achievement log uses narrow strips for progress and for its reward
    // badge. Painting both layers as paper obliterates the progress boundary.
    // Do this before row styling. The game owns all widths, clipping and values.
    private void AchievementMeters(NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (plates == null || !style.Panels || sizeof(AtkComponentGaugeBar) != 0x1A8 ||
            plates[(int)Surface.AchievementTrack].List.PartCount != 1 ||
            plates[(int)Surface.AchievementFill].List.PartCount != 1) return;
        int budget = 3072;
        MenuPath trail = default;
        MeterLevel(&unit->UldManager, &trail, style, plates, ref budget);
    }

    private void MeterLevel(AtkUldManager* m, MenuPath* trail, NativeStyle style, NativeAtlas.Plate* plates, ref int budget)
    {
        int depth = trail->Depth;
        var hop = depth > 0 ? trail->Steps[depth - 1] : default;
        bool gauge = depth > 0 && hop.Type == ComponentType.GaugeBar;
        var bar = gauge ? (AtkComponentGaugeBar*)hop.Component : null;
        for (int i = 0; i < m->NodeListCount && budget-- > 0 && Count < undo.Length; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n)) continue;
            if (!gauge && IsComponent(n))
            {
                MeterChild((AtkComponentNode*)n, Link.Slot, i, trail, style, plates, ref budget);
                continue;
            }
            if (!MeterLayer(n)) continue;
            if (gauge)
            {
                // Only named parts of the primary meter. Leave the border,
                // transitions, displayed value, icons and secondary fill alone.
                if (n == (AtkResNode*)bar->BackdropImageNode && n->Type == NodeType.Image && n->Width >= 32)
                    PaintGrid(-1,i,Surface.AchievementTrack,style,plates,0,path:trail,leaf:n);
                else if (n == (AtkResNode*)bar->PrimaryFill.MainFillNode && n->Type == NodeType.NineGrid)
                    PaintGrid(-1,i,Surface.AchievementFill,style,plates,0,path:trail,leaf:n);
            }
            else if (name == "Achievement" && n->Width >= 96 && n->Width >= n->Height*5)
                LayerPair(m, i, n, trail, style, plates, ref budget);
        }
        if (depth == 0 || hop.Type is not (ComponentType.List or ComponentType.TreeList)) return;
        var list=(AtkComponentList*)hop.Component;
        int start = Math.Clamp(list->FirstVisibleItemIndex,0,65536);
        int end = Math.Min(Math.Min(list->ListLength,list->AllocatedItemRendererListLength),start+32);
        for (int row=start; row<end && budget-- > 0; row++)
            MeterChild((AtkComponentNode*)Renderer(hop.Component,-2-row),Link.Row,-2-row,trail,style,plates,ref budget);
    }

    private void MeterChild(AtkComponentNode* owner, Link via, int key, MenuPath* trail, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        if (trail->Depth >= MenuDepth || !Visible((AtkResNode*)owner) || !IsComponent((AtkResNode*)owner) ||
            !Ready(owner->Component,owner)) return;
        var cm = owner->Component;
        var m = &cm->UldManager;
        var role = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        if (role is not (ComponentType.Window or ComponentType.Base or ComponentType.List or ComponentType.TreeList
            or ComponentType.ListItemRenderer or ComponentType.GaugeBar)) return;
        for (int i=0; i<trail->Depth; i++) if (trail->Steps[i].Component == cm) return;
        int depth = trail->Depth++;
        trail->Steps[depth] = new Hop { Owner=owner, Component=cm, Type=role, Key=key, Via=via };
        MeterLevel(m,trail,style,plates,ref budget);
        trail->Depth--;
        trail->Steps[depth] = default;
    }

    private static bool MeterLayer(AtkResNode* n)
    {
        if (!Visible(n) || n->Color.A==0 || n->Height is < 3 or > 28 || n->Width is 0 or > 1600 ||
            n->Type is not (NodeType.Image or NodeType.NineGrid) ||
            n->Type==NodeType.NineGrid && ((AtkNineGridNode*)n)->BlendMode!=0) return false;
        var res=Resource(n);
        return res!=null && res->IconId is 0 or uint.MaxValue;
    }

    // Flat, non-component rows need two aligned sibling layers in a stock
    // gauge or log sheet. Never infer completion from a label, array index,
    // standalone badge or similarly shaped button. Ambiguous art stays native.
    private void LayerPair(AtkUldManager* m, int slot, AtkResNode* track, MenuPath* path, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        var source = Resource(track)->TexPathHash;
        if (Known.GetValueOrDefault(source)!=Asset.Paper && SharedSheets.GetValueOrDefault(source)!="gauge") return;
        int fill=-1;
        for (int j=0; j<m->NodeListCount; j++)
        {
            if (--budget<=0) return;
            var n=m->NodeList[j];
            if (j==slot || !Visible(n) || n->ParentNode!=track->ParentNode || n->Type!=NodeType.NineGrid ||
                Math.Abs(n->Y-track->Y)>3 || Math.Abs(n->X-track->X)>3 || Math.Abs(n->Height-track->Height)>5 ||
                !MeterLayer(n)) continue;
            if (fill>=0 || n->Width>=track->Width || Resource(n)->TexPathHash!=source) return;
            fill=j;
        }
        if (fill<0 || Count+2>undo.Length) return;
        PaintGrid(-1,slot,Surface.AchievementTrack,style,plates,0,path:path,leaf:track);
        PaintGrid(-1,fill,Surface.AchievementFill,style,plates,0,path:path,leaf:m->NodeList[fill]);
    }
}
