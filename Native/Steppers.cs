using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // Price, amount, level and countdown share this control. Resolve each
    // sign through its live typed button, never the node order or the value.
    private void Steppers(int parent, AtkComponentBase* component, NativeStyle style,
        NativeAtlas.Plate* plates, long now, ref int budget)
    {
        if (Canvas || !style.Buttons || sizeof(AtkComponentNumericInput) != 0x338 ||
            (((AtkResNode*)component->OwnerNode)->NodeFlags & NodeFlags.Enabled) == 0) return;
        var input = (AtkComponentNumericInput*)component;
        var add = input->PlusButtonComponent;
        var subtract = input->MinusButtonComponent;
        if (add == subtract) return;
        var m = &component->UldManager;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; ++j)
        {
            var n = m->NodeList[j];
            if (!Visible(n) || !IsComponent(n) || (n->NodeFlags & NodeFlags.Enabled) == 0) continue;
            var child = (AtkComponentNode*)n;
            var button = (AtkComponentButton*)child->Component;
            if (button == null || button != add && button != subtract || !Ready(child->Component, child)) continue;
            var pieces = &child->Component->UldManager;
            if (((AtkUldComponentInfo*)pieces->Objects)->ComponentType != ComponentType.Button) continue;

            // A stock texture button contains the sign in a single image.
            // Other layouts can supply a text label over a separate grid.
            // Never cover a label, focus decoration or unrelated icon.
            bool focus = n == unit->CursorTarget || n == unit->FocusNode || n == unit->ComponentFocusNode;
            int image = -1, grid = -1, count = 0;
            for (int k = 0; k < pieces->NodeListCount && budget-- > 0; ++k)
            {
                var piece = pieces->NodeList[k];
                if (!Visible(piece)) continue;
                if (piece == unit->CursorTarget || piece == unit->FocusNode) focus = true;
                if (piece->Color.A == 0 || piece->Type is not (NodeType.NineGrid or NodeType.Image) ||
                    piece->Width is < 8 or > 64 || piece->Height is < 8 or > 64) continue;
                var source = Resource(piece);
                if (piece->Type == NodeType.NineGrid)
                {
                    if (piece == button->ButtonBGNode && source != null && source->IconId is 0 or uint.MaxValue)
                        grid = k;
                    continue;
                }
                count++;
                if (source != null && source->IconId is 0 or uint.MaxValue &&
                    Math.Abs(piece->Width - piece->Height) <= 4 &&
                    (n->Width == 0 || piece->Width >= n->Width * .65f) &&
                    (n->Height == 0 || piece->Height >= n->Height * .65f)) image = k;
            }
            if (budget < 0) return;
            float glow = motion.Sample(unit->Id, ((AtkResNode*)component->OwnerNode)->NodeId * 31 + n->NodeId,
                now, focus, style);
            int before = Count;
            if (grid >= 0)
                PaintGrid(parent, grid, Surface.Stepper, style, plates, glow, j);
            if (count == 1 && image >= 0 && button->ButtonTextNode == null && iconSheet != null && style.Icons)
            {
                int cell = button == add ? IconArt.StepUp : IconArt.StepDown;
                if ((uint)cell < IconArt.Drawn && (uint)cell < IconArt.Count)
                {
                    if (iconSheet[cell].List.PartCount == 0) requestedIcons.Add(cell);
                    else PaintGrid(parent, image, Surface.Button, style, null, glow, j, symbol:cell);
                }
            }
            if (Count != before) ButtonsDrawn++;
        }
    }
}
