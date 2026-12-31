using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool readable, strong, brightWindow, translucent;
    private bool Bindings => name=="ConfigKeybind";

    // Estimate the native plate centre from the material, never from a screen
    // capture. Selected, inactive and glossy faces have a dark centre clamp.
    internal static bool BrightWindow(NativeStyle style)
    {
        if (style.Opacity < .84f) return false;
        var tint = Vector3.Lerp(GlassAtlas.Color(style.Tint), GlassAtlas.Color(style.Accent), .04f);
        var centre = tint*(1-.49f*GlassAtlas.Clamp(style.Contrast));
        return Vector3.Dot(centre,new(.213f,.715f,.072f)) >= .57f;
    }

    private void PrepareInk(NativeStyle style)
    {
        ContrastRisks=AdjustedInk=0;
        mailInk=false;
        readable=style.ReadableText && sizeof(AtkTextNode)==0x180;
        strong=style.StrongText;
        brightWindow=readable && BrightWindow(style);
        translucent=style.Opacity<.84f;
    }

    // Neutral captions only. Ignore coloured values even when the surrounding
    // control is themed. No localized strings, bindings or input buffers are read.
    private static bool PlainLabel(AtkResNode* n, bool objective = false,bool mail = false)
    {
        if (!Visible(n) || n->Type!=NodeType.Text || n->Color.A==0 ||
            n->Width is 0 or >4096 || n->Height < 6 || n->Height > (mail ? 8192 : objective ? 384 : 128)) return false;
        var c=((AtkTextNode*)n)->TextColor;
        if(c.A==0) return false;
        // Some status, rarity and requirement labels have white glyphs and
        // a coloured node tint. Check both before replacing either channel.
        static int Spread(byte r,byte g,byte b) => Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b));
        static bool Ochre(byte r,byte g,byte b) =>
            r<=184 && r>=g && g>=b && r-g<=52 && g-b<=106;
        var tint=n->Color;
        if (Spread(tint.R,tint.G,tint.B)>42 && !(objective && Ochre(tint.R,tint.G,tint.B))) return false;
        int spread=Spread(c.R,c.G,c.B);
        if (mail)
        {
            // Dark ink and muted sepia used by the parchment style. Keep
            // warning red, rarity, gil highlights and native link colours.
            return spread<=42 || (c.R<154 && Ochre(c.R,c.G,c.B) && spread<=105);
        }
        if (objective) return spread<=42 || Ochre(c.R,c.G,c.B);
        return spread<=42 || c.R>=c.G && c.G>=c.B && c.R-c.G<=40 && c.G-c.B<=60 && spread<=80;
    }

    // Some text is already rasterized and uses the node tint. Other controls
    // read the foreground directly at draw. Keep both forms in one undo entry.
    private struct InkChange
    {
        private uint text,edge,modulation,paintedText,paintedEdge,paintedModulation;
        private TextFlags flags,paintedFlags;
        private bool marked;
        private uint selection,paintedSelection;
        internal void Apply(AtkResNode* node,bool lightSurface,bool outline,bool intense,uint? custom,bool highlight,byte alphaFloor)
        {
            var caption=(AtkTextNode*)node;
            text=caption->TextColor.RGBA;
            edge=caption->EdgeColor.RGBA;
            modulation=node->Color.RGBA;
            flags=caption->TextFlags;
            uint target=lightSurface ? 0x0019110bu : intense ? 0x00ffffffu : 0x00fff7efu;
            paintedText=(text & 0xff000000u) | (custom??target);
            if (alphaFloor>0 && caption->TextColor.A<alphaFloor)
                paintedText=(paintedText & 0x00ffffffu) | ((uint)alphaFloor<<24);
            marked=highlight;
            if (marked)
            {
                selection=caption->BackgroundColor.RGBA;
                paintedSelection=(selection&0xff000000u)|ByteInk(0x245e50);
                caption->BackgroundColor.RGBA=paintedSelection;
            }
            paintedModulation=modulation | 0x00ffffffu;
            paintedFlags=outline ? flags|TextFlags.Edge : flags;
            paintedEdge=outline ? (lightSurface ? 0xfffcfaf7u : 0xff100b08u) : edge;
            caption->TextColor.RGBA=paintedText;
            node->Color.RGBA=paintedModulation;
            caption->EdgeColor.RGBA=paintedEdge;
            caption->TextFlags=paintedFlags;
        }

        internal readonly bool Restore(AtkResNode* node)
        {
            var caption=(AtkTextNode*)node;
            bool ok=true;
            if (marked)
            {
                if (caption->BackgroundColor.RGBA==paintedSelection) caption->BackgroundColor.RGBA=selection;
                else ok=false;
            }
            if(caption->TextColor.RGBA==paintedText) caption->TextColor.RGBA=text; else ok=false;
            if(caption->EdgeColor.RGBA==paintedEdge) caption->EdgeColor.RGBA=edge; else ok=false;
            if(caption->TextFlags==paintedFlags) caption->TextFlags=flags; else ok=false;
            if((node->Color.RGBA & 0xffffffu)==(paintedModulation & 0xffffffu))
                node->Color.RGBA=(modulation & 0xffffffu)|(node->Color.RGBA & 0xff000000u);
            else ok=false;
            return ok;
        }
    }

    // Walk only the controls with a face that actually passed Prism's layout
    // and ownership checks. This includes approved automatic discoveries.
    private void ControlLabels(NativeStyle style)
    {
        if (!readable || unit==null || Canvas || Withheld || Review || style.PackOnly) return;
        int bound=Count, budget=1800;
        for(int k=0;k<bound && budget>0 && Count<undo.Length;k++)
        {
            ref var face=ref undo[k];
            if (face.Borrowed==null || face.Symbol || face.Cleared || face.Type==NodeType.Text) continue;
            var cm=face.NestedButton!=null ? face.NestedButton : face.Component;
            if(face.Menu.Depth>0) cm=face.Menu.Steps[face.Menu.Depth-1].Component;
            if(cm==null || cm->OwnerNode==null || !Ready(cm,cm->OwnerNode)) continue;
            var m=&cm->UldManager;
            var role=((AtkUldComponentInfo*)m->Objects)->ComponentType;
            if(role is not (ComponentType.Button or ComponentType.Tab or ComponentType.RadioButton or
                ComponentType.TextInput or ComponentType.NumericInput or ComponentType.DropDownList or ComponentType.CheckBox)) continue;
            var owner=(AtkResNode*)cm->OwnerNode;
            if ((owner->NodeFlags & NodeFlags.Enabled)==0) continue;
            var route=face.Menu;
            for(int i=0;i<m->NodeListCount && budget-- >0;i++)
            {
                var n=m->NodeList[i];
                if (!PlainLabel(n)) continue;
                bool pale=face.Kind==Surface.Paper;
                HeadingInk(face.OwnerIndex,face.ChildIndex,i,n,route.Depth==0 ? null : &route,pale);
            }
        }
    }

    // Key assignments live in recycled renderer rows, including nested button
    // children. Empty slots and modifier chords have the same ownership chain.
    private void RowCaption(MenuPath* path,int slot,AtkResNode* node,NativeStyle style)
    {
        if (mailInk)
        {
            LetterCaption(slot,node,path,style);
            return;
        }
        if (bookInk)
        {
            ObjectiveLabel(slot,node,style,path);
            return;
        }
        if (!readable || (!Bindings && !SupportDesk && !CompactTip && name!="CharacterClass")) return;
        if(!PlainLabel(node))return;
        var hop=path->Steps[path->Depth-1];
        var role=hop.Type;
        if(role is ComponentType.Button or ComponentType.RadioButton or ComponentType.Tab or ComponentType.CheckBox &&
            (((AtkResNode*)hop.Owner)->NodeFlags & NodeFlags.Enabled)==0) return;
        if (CompactTip)
        {
            if (PopupFrames==0) return;
        }
        else if (name=="CharacterClass")
        {
            if(!style.Tabs || role is not (ComponentType.RadioButton or ComponentType.Button or ComponentType.Tab) ||
                ((AtkResNode*)hop.Owner)->Width<60 || TabsDrawn==0) return;
        }
        else if (role is ComponentType.ListItemRenderer or ComponentType.Base or ComponentType.List or ComponentType.TreeList)
        {
            if (!style.Panels || !(Framed || Replaced>0)) return;
        }
        else if (role is ComponentType.Tab or ComponentType.RadioButton)
        {
            if (!style.Tabs) return;
        }
        else if(role is ComponentType.Button or ComponentType.CheckBox)
        {
            if (!style.Buttons) return;
        }
        else if(role is not (ComponentType.TextInput or ComponentType.DropDownList or ComponentType.NumericInput) || !style.Panels) return;
        HeadingInk(-1,-1,slot,node,path);
    }
}
