using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelCore.UI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // Eligibility comes from the catalog and a real plate substitution in this
    // draw. Never consult a message string, sender, link payload or input buffer.
    private bool Mail => GroupId=="letters" &&
        name is "LetterViewer" or "LetterEditor" or "LetterList" or "LetterAddress" or "LetterHistory" or "LetterBox";
    private bool mailInk;
    internal int ContrastRisks { get; private set; }
    internal int AdjustedInk { get; private set; }

    // Convert a display RGB value to the ByteColor channel order, keeping the
    // conversion at the native boundary. The contrast calculations use RGB.
    internal static uint ByteInk(uint rgb) =>
        (rgb & 0xff00) | ((rgb & 0xff) << 16) | ((rgb >> 16) & 0xff);

    internal static uint CompositeInk(uint foreground, uint background, int alpha)
    {
        alpha=Math.Clamp(alpha,0,255);
        int inv=255-alpha;
        uint Channel(int shift) => (uint)((((foreground>>shift)&255)*alpha+
            ((background>>shift)&255)*inv+127)/255);
        return (Channel(16)<<16)|(Channel(8)<<8)|Channel(0);
    }

    // Check both node modulations. Alpha_2 is the renderer's combined value,
    // so multiplying the local alpha a second time would exaggerate dimming.
    private static int InkAlpha(AtkResNode* n)
    {
        var a=n->Alpha_2==0 ? n->Color.A : Math.Min(n->Color.A,n->Alpha_2);
        return a*((AtkTextNode*)n)->TextColor.A/255;
    }

    private static uint NativeInk(AtkResNode* n)
    {
        var c=((AtkTextNode*)n)->TextColor;
        var tint=n->Color;
        static uint Channel(int ink,int mod,int mul,int add)
        {
            // Some renderers compute the second multiplier later. Preserve
            // zero-initialized data for the subsequent layout check.
            return (uint)Math.Clamp(ink*mod/255*(mul==0 ? 100 : mul)/100+add,0,255);
        }
        return Channel(c.R,tint.R,n->MultiplyRed_2,n->AddRed_2)<<16 |
               Channel(c.G,tint.G,n->MultiplyGreen_2,n->AddGreen_2)<<8 |
               Channel(c.B,tint.B,n->MultiplyBlue_2,n->AddBlue_2);
    }

    internal static uint Legible(uint preferred,uint background,int alpha)
    {
        double Score(uint ink) => ThemeSpec.Contrast(CompositeInk(ink,background,alpha),background);
        if (Score(preferred)>=4.5) return preferred;
        double light=Score(0xffffff);
        if (light>=4.5) return 0xffffff;
        if (Score(0x0b1119)>=4.5) return 0x0b1119;
        return Score(0)>light ? 0u : 0xffffffu;
    }

    private void LetterCaption(int index,AtkResNode* n,MenuPath* route,NativeStyle style)
    {
        if (!mailInk || !PlainLabel(n,mail:true) || n->Width<7 || n->Color.A<64) return;
        var text=(AtkTextNode*)n;
        if (text->TextColor.A<64) return;
        bool input=false, disabled=false, button=false, row=false, selected=false;
        if (route!=null)
        {
            for (int j=0;j<route->Depth;j++)
            {
                var link=route->Steps[j];
                var owner=(AtkResNode*)link.Owner;
                switch (link.Type)
                {
                    case ComponentType.ScrollBar: case ComponentType.Slider: return;
                    case ComponentType.CheckBox: case ComponentType.Button:
                    case ComponentType.RadioButton: case ComponentType.Tab:
                        if (link.Type is ComponentType.Tab or ComponentType.RadioButton ? !style.Tabs : !style.Buttons) return;
                        button=true;
                        disabled|=(owner->NodeFlags & NodeFlags.Enabled)==0;
                        break;
                    case ComponentType.TextInput:
                    case ComponentType.NumericInput:
                        input=true;
                        break;
                    case ComponentType.ListItemRenderer:
                        row=true;
                        if (j>0 && route->Steps[j-1].Type is ComponentType.List or ComponentType.TreeList)
                        {
                            var list=(AtkComponentList*)route->Steps[j-1].Component;
                            selected=list->SelectedItemIndex>=0 &&
                                list->SelectedItemIndex==((AtkComponentListItemRenderer*)link.Component)->ListItemIndex;
                        }
                        break;
                }
            }
        }

        bool highlight=text->SelectStart!=0 && text->SelectStart!=uint.MaxValue &&
            text->SelectEnd!=0 && text->SelectEnd!=uint.MaxValue;
        bool body=!button && !row && (input || n->Height>=36 ||
            (name=="LetterViewer" && n->Width>=unit->RootNode->Width*.62f && n->Y>45));
        // The watermark is image art. Never touch it or change the alpha of
        // parent nodes, hidden captions, fading rows or disabled buttons.
        if (!style.Panels && (body || input || row)) return;
        uint background=highlight && text->BackgroundColor.A>0 ? 0x245e50u :
            input || button ? 0x182337u : row ? FaceColour(style,Surface.Row) :
            FaceColour(style,body ? Surface.Panel : Surface.Window);
        uint preferred=disabled ? 0x89939fu : strong || selected || highlight ? 0xffffffu :
            body ? 0xf2f5f7u : n->Width<88 || text->FontSize is >0 and <=11 ? 0xc4cdd6u : 0xffffffu;
        int alpha=InkAlpha(n);
        uint rgb=disabled ? (brightWindow ? 0x474d55u : preferred) : Legible(preferred,background,alpha);
        bool pale=rgb is 0 or 0x0b1119 || disabled && brightWindow;
        if (!disabled && ThemeSpec.Contrast(CompositeInk(rgb,background,alpha),background)<4.5)
            ContrastRisks++;
        int before=Count;
        HeadingInk(-1,-1,index,n,route,pale:pale,contrastEdge:true,
            mail:true,custom:ByteInk(rgb),highlight:highlight && text->BackgroundColor.A>0);
        if (Count>before) AdjustedInk++;
    }
}
