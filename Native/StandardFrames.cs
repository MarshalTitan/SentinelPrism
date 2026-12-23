using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // Separate lookup from the broader rules for individually reviewed windows.
    // Do not reuse the generic largest-rectangle heuristic on other layouts.
    private enum StandardPart { None, Normal, Light, Focus, Inset }
    private static readonly Dictionary<uint,StandardPart> StandardParts = StandardSheets();

    private static Dictionary<uint,StandardPart> StandardSheets()
    {
        Dictionary<uint,StandardPart> parts = new();
        foreach (string scheme in new[] { "", "img01/", "img02/", "img03/", "img04/", "img05/" })
        {
            void Register(string stem, StandardPart part)
            {
                foreach (string key in new[] { stem, stem.ToLowerInvariant() })
                foreach (string suffix in new[] { ".tex", "_hr1.tex" })
                {
                    uint crc = IconArt.PathHash("ui/uld/" + scheme + key + suffix);
                    parts[crc] = parts[~crc] = part;
                }
            }
            foreach (string side in new[] { "_Corner", "_H", "_V", "_HV" })
            {
                foreach (string face in new[] { "WindowA_BgNormal", "WindowF_BgNormal", "WindowH_Bg", "WindowPvP_BgNormal" })
                    Register(face + side, scheme is "img01/" or "img04/" ? StandardPart.Light : StandardPart.Normal);
                Register("WindowA_BgSelected" + side, StandardPart.Focus);
                Register("WindowPvP_BgSelected" + side, StandardPart.Focus);
            }
            Register("WindowA_Gradation", StandardPart.Inset);
        }
        return parts;
    }

    private static StandardPart StandardIdentity(AtkResNode* n)
    {
        var texture = Resource(n);
        return texture != null && texture->IconId is 0 or uint.MaxValue
            ? StandardParts.GetValueOrDefault(texture->TexPathHash) : StandardPart.None;
    }

    private void StandardFrames(NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (plates == null || unit->RootNode->Width < 96 || unit->RootNode->Height < 48) return;
        int budget = 2048;
        var m = &unit->UldManager;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n) || !IsComponent(n) || !Full(n, unit->RootNode)) continue;
            var cm = ((AtkComponentNode*)n)->Component;
            if (!Ready(cm, (AtkComponentNode*)n) ||
                ((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType != ComponentType.Window) continue;
            if (StandardFrame(i, &cm->UldManager, n, style, plates, ref budget)) return;
        }
        StandardFrame(-1, m, unit->RootNode, style, plates, ref budget);
    }

    private bool StandardFrame(int parent, AtkUldManager* m, AtkResNode* owner, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        int face = -1;
        StandardPart kind = StandardPart.None;
        for (int i=0; i<m->NodeListCount; i++)
        {
            if (budget-- <= 0) return false;
            var n = m->NodeList[i];
            if (!Backing(n, 96, 48) || !Full(n, owner)) continue;
            var identity = StandardIdentity(n);
            if (identity is not (StandardPart.Normal or StandardPart.Light)) continue;
            if (face != -1) return false; // ambiguous ownership
            face = i;
            kind = identity;
        }
        if (face < 0 || budget < m->NodeListCount) return false;
        int before = Replaced;
        PaintGrid(parent, face, kind == StandardPart.Light ? Surface.Paper : Surface.Window, style, plates, 0);
        if (Replaced == before) return false;
        Framed = true;
        var primary = m->NodeList[face];
        for (int i=0; i<m->NodeListCount && budget-- > 0; i++)
        {
            var layer = m->NodeList[i];
            if (i == face || !Visible(layer) || layer->ParentNode != primary->ParentNode) continue;
            var role = StandardIdentity(layer);
            if (role == StandardPart.Inset && Inset(layer, primary))
            {
                int prior = Hidden;
                Hide(parent, i, style, plates);
                Insets += Hidden - prior;
            }
            else if (role == StandardPart.Focus && Backing(layer,96,48) && Full(layer,primary))
                PaintGrid(parent, i, Surface.MapEdge, style, plates, 0);
        }
        return true;
    }
}
