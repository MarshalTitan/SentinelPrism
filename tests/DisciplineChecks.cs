using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    // Reuse the same native switch across selection changes. No text buffers
    // are needed to identify the two legends, even on a localized client.
    private static void DisciplineChecks()
    {
        int start = checks;
        AtkTextureResource resource = new() { TexPathHash = IconArt.PathHash("ui/uld/ToggleButton_hr1.tex") };
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &asset, Width = 26, Height = 24, U = 173, V = 4 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 10 };

        AddonCharacterClass character = default;
        var unit = (AtkUnitBase*)&character;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1 = 1;
        AtkResNode root = new() { Type = NodeType.Res, Width = 304, Height = 430, NodeFlags = NodeFlags.Visible };
        unit->RootNode = &root;
        AtkComponentButton button = default;
        character.TabsNode = &button;
        AtkComponentNode owner = default, wrapper = default;
        AtkComponentBase container = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Button };
        AtkUldComponentInfo nested = default;
        var track = Grid(&list, 30, 292, 22);
        var thumb = OuterImage(&list, 31, 146, 22);
        var labels = stackalloc AtkTextNode[4];
        var before = stackalloc AtkTextNode[4];
        var widget = stackalloc AtkResNode*[4];
        var pieces = stackalloc AtkResNode*[4];
        var inner = stackalloc AtkResNode*[1];
        widget[0] = (AtkResNode*)&owner;
        widget[1] = (AtkResNode*)(labels+2);
        widget[2] = (AtkResNode*)(labels+3);
        pieces[0] = (AtkResNode*)&track;
        pieces[1] = (AtkResNode*)&thumb;
        pieces[2] = (AtkResNode*)labels;
        inner[0] = (AtkResNode*)(labels+1);
        for (int i = 0; i < 4; i++)
        {
            labels[i] = default;
            var n = (AtkResNode*)(labels+i);
            n->NodeId = (uint)(40+i);
            n->Type = NodeType.Text;
            n->NodeFlags = NodeFlags.Visible;
            n->Width = 106;
            n->Height = 18;
            n->Color.RGBA = 0xffdadada;
            n->Alpha_2 = 205;
            n->MultiplyBlue_2 = 24;
            n->AddRed = -18;
            n->ParentNode = i < 2 ? widget[0] : &root;
            n->X = 18;
            n->Y = i < 2 ? 2 : 100+i*20;
            labels[i].TextColor.RGBA = 0xff4a210e; // dark blue, outside the general neutral filter
        }
        labels[3].TextColor.RGBA = 0xff2b33e8; // colored requirement in a job row
        pieces[2]->Color.A = pieces[2]->Alpha_2 = 96;
        button.ButtonBGNode = pieces[0];
        var draw = new NativeDraw();
        var group = Group("CharacterClass");
        foreach (string layout in new[] { "direct", "sibling", "TextNineGrid", "IconText" })
        {
            bool sibling = layout == "sibling";
            bool wrapped = layout is "TextNineGrid" or "IconText";
            widget[3] = inner[0];
            pieces[3] = wrapped ? (AtkResNode*)&wrapper : inner[0];
            Component(&owner, (AtkComponentBase*)&button, &type, pieces, (ushort)(sibling ? 3 : 4), 10);
            Manager(&unit->UldManager, widget, (ushort)(sibling ? 4 : 3));
            widget[0]->ParentNode = &root;
            widget[0]->X = 6;
            widget[0]->Y = 8;
            inner[0]->ParentNode = sibling ? &root : wrapped ? pieces[3] : widget[0];
            inner[0]->X = sibling ? 170 : wrapped ? 0 : 164;
            inner[0]->Y = sibling ? 10 : wrapped ? 0 : 2;
            if (wrapped)
            {
                nested.ComponentType = layout == "TextNineGrid" ? ComponentType.TextNineGrid : ComponentType.IconText;
                Component(&wrapper, &container, &nested, inner, 1, 11);
                pieces[3]->ParentNode = widget[0];
                pieces[3]->X = 164;
                pieces[3]->Y = 2;
            }
            for (int i = 0; i < 4; i++) before[i] = labels[i];
            foreach (int side in new[] { 0, 1 })
            foreach (bool hover in new[] { false, true })
            {
                character.TabIndex = side;
                pieces[1]->X = side*146;
                unit->CursorTarget = hover ? widget[0] : null;
                var oldOwner = owner;
                var oldTrack = track;
                var oldThumb = thumb;
                draw.Begin(unit, group, Style, plates, 100+side, "CharacterClass");
                for (int i = 0; i < 2; i++)
                {
                    var c = labels[i].TextColor;
                    Check(c.R >= 230 && c.G >= 230 && c.B >= 230 && (labels[i].TextFlags & TextFlags.Edge) != 0,
                        "Readable class legend · " + layout);
                }
                Check(pieces[2]->Color.A > 96 && pieces[2]->Alpha_2 > 96 && inner[0]->Alpha_2 == 205,
                    "Recover faint class legends while retaining readable opacity");
                Check(Same(labels+2,before+2) && Same(labels+3,before+3), "Leave both job rows alone");
                Check(Same(&owner,&oldOwner) && character.TabIndex == side && pieces[1]->X == side*146 &&
                    unit->CursorTarget == (hover ? widget[0] : null), "Preserve selection, hover and hit target");
                draw.Restore();
                for (int i = 0; i < 4; i++) Check(Same(labels+i,before+i), "Restore class legend and row bytes");
                Check(Same(&track,&oldTrack) && Same(&thumb,&oldThumb) && !draw.Detached && draw.Conflicts == 0,
                    "Restore class switch artwork · " + layout);
            }
            unit->CursorTarget = null;
            foreach (var optOut in new[] { Style with { Tabs=false }, Style with { ReadableText=false }, Style with { PackOnly=true } })
            {
                draw.Begin(unit, group, optOut, plates, 110, "CharacterClass");
                Check(Same(labels,before) && Same(labels+1,before+1), "Respect class legend opt-outs");
                draw.Restore();
            }
            widget[0]->NodeFlags &= ~NodeFlags.Enabled;
            draw.Begin(unit, group, Style, plates, 111, "CharacterClass");
            Check(Same(labels,before) && Same(labels+1,before+1), "Preserve disabled class switch");
            draw.Restore();
            widget[0]->NodeFlags |= NodeFlags.Enabled;
            labels[0].TextColor.A = 0;
            inner[0]->Color.A = 0;
            var hiddenLeft = labels[0];
            var hiddenRight = labels[1];
            draw.Begin(unit, group, Style, plates, 112, "CharacterClass");
            Check(Same(labels,&hiddenLeft) && Same(labels+1,&hiddenRight), "Never reveal hidden legends");
            draw.Restore();
            labels[0] = before[0];
            labels[1] = before[1];
        }
        LastDrawnFrame(&list,plates);
        AlternateSelectors(&list,plates);
        LayeredSwitch(&list,plates);
        Console.WriteLine($"Prism class switch · {checks-start} checks passed");
    }

    // Exercise the *other* writers in the same draw. The frame enables
    // general caption correction and the separate primary tab enables
    // RowCaption. Neither may touch an incomplete secondary selector.
    private static void AlternateSelectors(AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        AddonCharacterClass character=default;
        var unit=(AtkUnitBase*)&character;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1=1;
        AtkResNode root=new() { Type=NodeType.Res,Width=590,Height=440,NodeFlags=NodeFlags.Visible };
        unit->RootNode=&root;
        var frame=Grid(list,1,590,440);
        var primary=Grid(list,2,142,20);
        var track=Grid(list,3,292,22);
        var thumb=OuterImage(list,4,146,22);
        var layer=Grid(list,5,292,22);
        var unrelated=Grid(list,6,292,22);
        AtkComponentNode header=default, panel=default, owner=default;
        AtkComponentTab first=default;
        AtkComponentBase container=default;
        AtkComponentRadioButton control=default;
        AtkUldComponentInfo tab=new() {ComponentType=ComponentType.Tab};
        AtkUldComponentInfo wrapper=new() {ComponentType=ComponentType.Base};
        AtkUldComponentInfo role=default;
        AtkTextNode left=default, right=default;
        var l=(AtkResNode*)&left;
        l->NodeId=10;
        l->NodeFlags=NodeFlags.Visible;
        l->Type=NodeType.Text;
        l->Width=108;
        l->Height=18;
        l->Color.RGBA=0xfffefefe;
        l->Alpha_2=221;
        l->X=16;
        l->Y=2;
        left.TextColor.RGBA=0xff180f11;
        right=left;
        var r=(AtkResNode*)&right;
        r->NodeId=11;
        r->X=162;
        r->ParentNode=&root;

        AtkResNode** nodes=stackalloc AtkResNode*[8];
        AtkResNode** pieces=stackalloc AtkResNode*[4];
        AtkResNode** single=stackalloc AtkResNode*[1];
        AtkResNode** main=stackalloc AtkResNode*[1];
        nodes[0]=(AtkResNode*)&frame;
        nodes[1]=(AtkResNode*)&layer;
        nodes[2]=r;
        nodes[3]=(AtkResNode*)&header;
        nodes[4]=(AtkResNode*)&unrelated;
        nodes[4]->Y=196;
        main[0]=(AtkResNode*)&primary;
        Component(&header,(AtkComponentBase*)&first,&tab,main,1,15);
        nodes[3]->Y=32;
        ((AtkComponentButton*)&first)->Flags=1u<<18;
        single[0]=(AtkResNode*)&owner;
        pieces[0]=(AtkResNode*)&track;
        pieces[1]=(AtkResNode*)&thumb;
        pieces[2]=l;
        pieces[3]=r;
        var draw=new NativeDraw();
        var page=Group("CharacterClass");
        var oldFrame=frame;
        var oldPrimary=primary;
        var oldUnrelated=unrelated;
        var oldTrack=track;

        // No component, stock path hash, or TabsNode required to protect
        // a bare grid in the secondary band. A row lower down stays themed.
        uint hash=list->Parts->UldAsset->AtkTexture.Resource->TexPathHash;
        list->Parts->UldAsset->AtkTexture.Resource->TexPathHash=0;
        Manager(&unit->UldManager,nodes,5);
        foreach (string name in new[] { "CharacterClass", "Character" })
        {
            nodes[1]->Y=name=="Character" ? 60 : 4;
            r->Y=nodes[1]->Y+2;
            var oldLayer=layer;
            var oldRight=right;
            draw.Begin(unit,Group(name),Style,plates,200,name);
            Check(Same(&layer,&oldLayer) && Same(&right,&oldRight) && draw.DisciplineStatus.Contains("no verified control"),
                "Raw class strip and adjacent label remain native · "+name);
            Check(primary.PartsList==&plates[(int)Surface.Selected].List && unrelated.PartsList==&plates[(int)Surface.Row].List &&
                frame.PartsList==&plates[(int)Surface.Window].List, "Preserve primary tabs, unrelated rows and window · "+name);
            draw.Restore();
            Check(Same(&primary,&oldPrimary) && Same(&unrelated,&oldUnrelated) && Same(&frame,&oldFrame),
                "Restore other surfaces · "+name);
        }
        list->Parts->UldAsset->AtkTexture.Resource->TexPathHash=hash;
        nodes[1]->Y=6;
        r->Y=8;
        var originalLayer=layer;
        foreach (var kind in new[] { ComponentType.Button, ComponentType.RadioButton, ComponentType.Tab })
        foreach (bool nested in new[] { false,true })
        {
            role.ComponentType=kind;
            Component(&owner,(AtkComponentBase*)&control,&role,pieces,(ushort)(nested ? 4 : 3),18);
            single[0]->ParentNode=&root;
            single[0]->Y=6;
            ((AtkComponentButton*)&control)->ButtonBGNode=pieces[0];
            Component(&panel,&container,&wrapper,single,1,19);
            nodes[5]=nested ? (AtkResNode*)&panel : single[0];
            Manager(&unit->UldManager,nodes,6);
            // For nested buttons keep the second legend in the control.
            // For unwrapped ones it is a sibling on the widget instead.
            nodes[2]=nested ? null : r;
            r->Y=nested ? 2 : 8;
            foreach (string failure in new[] { "none","single","no thumb","same side","disabled","upload","tabs off","contrast off" })
            {
                character.TabsNode=null;
                var style=failure=="tabs off" ? Style with { Tabs=false } :
                    failure=="contrast off" ? Style with { ReadableText=false } : Style;
                r->X=failure=="same side" ? 18 : 162;
                l->Color.A=failure is "none" or "single" ? (byte)0 : (byte)255;
                r->Color.A=failure=="none" ? (byte)0 : (byte)255;
                pieces[1]->Color.A=failure=="no thumb" ? (byte)0 : (byte)245;
                single[0]->NodeFlags=NodeFlags.Visible | (failure=="disabled" ? 0 : NodeFlags.Enabled);
                if (failure=="upload") plates[(int)Surface.DisciplineCombat].List.PartCount=0;
                var oldLeft=left;
                var oldRight=right;
                var oldThumb=thumb;
                draw.Begin(unit,page,style,plates,201,"CharacterClass");
                Check(Same(&track,&oldTrack) && Same(&thumb,&oldThumb) && Same(&layer,&originalLayer) &&
                    Same(&left,&oldLeft) && Same(&right,&oldRight) && draw.AdjustedInk==0,
                    $"Entire switch fallback · {kind} nested {nested} · {failure}");
                draw.Restore();
                Check(!draw.Detached && draw.Conflicts==0 && Same(&frame,&oldFrame) && Same(&primary,&oldPrimary),
                    "Fallback also restores sibling controls");
                if (failure=="upload") plates[(int)Surface.DisciplineCombat].List.PartCount=1;
            }
            // Full-width aligned text nodes can be identified by the pair
            // of stock Addon IDs, with no dependency on localized strings.
            l->X=r->X=0;
            l->Width=r->Width=292;
            left.TextId=1080;
            right.TextId=1081;
            foreach (bool bound in new[] { false,true })
            {
                character.TabsNode=bound ? (AtkComponentButton*)&control : null;
                var oldLeft=left;
                var oldRight=right;
                var oldThumb=thumb;
                draw.Begin(unit,page,Style,plates,202,"CharacterClass");
                Check(draw.AdjustedInk==2 && left.TextColor.R==255 && right.TextColor.R==255 &&
                    (left.TextFlags&TextFlags.Edge)!=0 && (right.TextFlags&TextFlags.Edge)!=0 &&
                    thumb.PartsList==list && pieces[1]->AddBlue>pieces[1]->AddRed &&
                    track.PartsList==&plates[(int)Surface.DisciplineCombat].List &&
                    Same(&layer,&originalLayer) && draw.DisciplineStatus.StartsWith("Prism"),
                    $"Two IDs, one verified selection · {kind} nested {nested} bound {bound}");
                draw.Restore();
                Check(!draw.Detached && draw.Conflicts==0 && Same(&left,&oldLeft) && Same(&right,&oldRight) &&
                    Same(&track,&oldTrack) && Same(&thumb,&oldThumb), "Exact selector restoration");
            }
            l->X=16;
            l->Width=r->Width=108;
            left.TextId=right.TextId=0;
        }
    }

    // A single backing under two aligned captions and a transparent ornamental
    // foreground. Slots are deliberately out of painter order.
    private static void LayeredSwitch(AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        AddonCharacterClass page=default;
        var unit=(AtkUnitBase*)&page;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1=1;
        AtkResNode root=new(){Type=NodeType.Res,NodeFlags=NodeFlags.Visible,Width=300,Height=430};
        unit->RootNode=&root;
        AtkComponentButton control=default;
        page.TabsNode=&control;
        AtkComponentNode owner=default;
        AtkUldComponentInfo type=new(){ComponentType=ComponentType.Button};
        var background=Grid(list,1,292,22);
        var rim=Grid(list,2,292,22);
        AtkTextNode left=default;
        var a=(AtkResNode*)&left;
        a->Type=NodeType.Text;
        a->NodeFlags=NodeFlags.Visible;
        a->NodeId=3;
        a->Width=292;
        a->Height=20;
        a->Color.RGBA=0xff252525;
        a->Alpha_2=128;
        left.TextColor.RGBA=0xff111102;
        var right=left;
        var b=(AtkResNode*)&right;
        b->NodeId=4;
        AtkResNode** pieces=stackalloc AtkResNode*[4];
        pieces[0]=(AtkResNode*)&rim;
        pieces[1]=a;
        pieces[2]=b;
        pieces[3]=(AtkResNode*)&background;
        control.ButtonBGNode=pieces[3];
        Component(&owner,(AtkComponentBase*)&control,&type,pieces,4,5);
        for (int j=0;j<4;++j) pieces[j]->ParentNode=(AtkResNode*)&owner;
        pieces[0]->NextSiblingNode=b;
        b->NextSiblingNode=a;
        a->NextSiblingNode=pieces[3];
        var holder=(AtkResNode*)&owner;
        Manager(&unit->UldManager,&holder,1);
        var draw=new NativeDraw();
        var group=Group("CharacterClass");
        var oldBg=background;
        var oldRim=rim;
        var oldLeft=left;
        var oldRight=right;
        var oldOwner=owner;
        foreach (int side in new[]{0,1})
        foreach (bool linkedOnly in new[]{false,true})
        foreach (float opacity in new[]{.35f,.85f,1f})
        {
            var style=Style with {Opacity=opacity};
            holder=linkedOnly ? &root : (AtkResNode*)&owner;
            page.TabIndex=side;
            var pair=side==0 ? Surface.DisciplineCombat : Surface.DisciplineTrade;
            draw.Begin(unit,group,style,plates,300,"CharacterClass");
            Check(background.PartsList==&plates[(int)pair].List && rim.PartsList==&plates[(int)Surface.DisciplineRim].List,
                "Single glass plate follows TabIndex under a foreground rim");
            Check(draw.AdjustedInk==2 && left.TextColor.RGBA==0xffffffff && right.TextColor.RGBA==0xffffffff &&
                (left.TextFlags&TextFlags.Edge)!=0 && (right.TextFlags&TextFlags.Edge)!=0 &&
                a->Color.RGBA==0xffffffff && b->Color.RGBA==0xffffffff && a->Alpha_2>=220 && b->Alpha_2>=220,
                "Two aligned full-width legends without IDs are white");
            Check(Same(&owner,&oldOwner) && page.TabIndex==side,"Page and click target are unchanged");
            draw.Restore();
            Check(Same(&background,&oldBg) && Same(&rim,&oldRim) && Same(&left,&oldLeft) &&
                Same(&right,&oldRight) && !draw.Detached && draw.Conflicts==0,"Layered rollback");
            var pixels=GlassAtlas.Render(style,292,22,pair);
            var frame=GlassAtlas.Render(style,64,22,Surface.DisciplineRim);
            var selected=GlassAtlas.Render(style,146,22,Surface.Selected);
            var idle=GlassAtlas.Render(style,146,22,Surface.Inactive);
            bool same=true,clear=true;
            for(int y=0;y<22;y++)
            {
                if (y<2 || y>=20)
                {
                    same &= pixels.AsSpan((y*292+side*146)*4,146*4).SequenceEqual(selected.AsSpan(y*146*4,146*4));
                    same &= pixels.AsSpan((y*292+(1-side)*146)*4,146*4).SequenceEqual(idle.AsSpan(y*146*4,146*4));
                }
                else
                    for(int x=0;x<292;x++) clear &= pixels[(y*292+x)*4+3]==0;
                if(y>0 && y<21) for(int x=1;x<63;x++) clear &= frame[(y*64+x)*4+3]==0;
            }
            Check(same,"Both halves use the primary tab highlights");
            Check(clear,"The foreground frame cannot obscure either legend");
        }
        draw.Begin(unit,group,Style with { ReadableText=false },plates,305,"CharacterClass");
        Check(background.PartsList==&plates[(int)Surface.DisciplineTrade].List && Same(&left,&oldLeft) &&
            Same(&right,&oldRight), "Disabling automatic ink leaves tab styling enabled");
        draw.Restore();
    }

    // A full-width ButtonBGNode and a separate moving segment can both be
    // present without sibling links. Test the pixels when the frame draws
    // *after* the text and selection, not merely the text colour in memory.
    private static void LastDrawnFrame(AtkUldPartsList* list,NativeAtlas.Plate* plates)
    {
        int start=checks;
        AddonCharacterClass page=default;
        var unit=(AtkUnitBase*)&page;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1=1;
        AtkResNode root=new(){Type=NodeType.Res,NodeFlags=NodeFlags.Visible,Width=300,Height=430};
        unit->RootNode=&root;
        AtkComponentNode owner=default;
        AtkComponentButton button=default;
        AtkUldComponentInfo type=new(){ComponentType=ComponentType.Button};
        var frame=Grid(list,1,292,22);
        var slide=OuterImage(list,2,146,22);
        var left=new AtkTextNode();
        var a=(AtkResNode*)&left;
        a->NodeId=3;
        a->NodeFlags=NodeFlags.Visible;
        a->Type=NodeType.Text;
        a->Color.RGBA=0xffeeeeee;
        a->Alpha_2=255;
        a->Width=112;
        a->Height=18;
        a->X=20;
        a->Y=2;
        left.TextColor.RGBA=0xff191815;
        var right=left;
        var b=(AtkResNode*)&right;
        b->X=166;
        b->NodeId=4;
        AtkResNode** pieces=stackalloc AtkResNode*[4];
        pieces[0]=(AtkResNode*)&frame;
        pieces[1]=(AtkResNode*)&slide;
        pieces[2]=a;
        pieces[3]=b;
        button.ButtonBGNode=pieces[0];
        Component(&owner,(AtkComponentBase*)&button,&type,pieces,4,5);
        var parent=(AtkResNode*)&owner;
        Manager(&unit->UldManager,&parent,1);
        var draw=new NativeDraw();
        var group=Group("CharacterClass");
        static int Over(byte[] rgba,int offset,int channel,int under)
        {
            int alpha=rgba[offset+3];
            return (rgba[offset+channel]*alpha+under*(255-alpha)+127)/255;
        }
        foreach(int side in new[]{0,1})
        foreach(bool typed in new[]{false,true})
        foreach(float opacity in new[]{.35f,.85f,1f})
        foreach(bool focused in new[]{false,true})
        {
            page.TabIndex=side;
            page.TabsNode=typed ? &button : null;
            pieces[1]->X=146*side;
            unit->CursorTarget=focused ? parent : null;
            var style=Style with {Opacity=opacity};
            var oldFrame=frame;
            var oldSlide=slide;
            var oldLeft=left;
            var oldRight=right;
            draw.Begin(unit,group,style,plates,400,"CharacterClass");
            int index=0;
            while(index<(int)Surface.Count && frame.PartsList!=&plates[index].List) index++;
            Check(index==(int)(side==0 ? Surface.DisciplineCombat : Surface.DisciplineTrade),
                "Use the correct page trim even with a separate slide and unknown sibling order");
            var rgba=GlassAtlas.Render(style,292,22,(Surface)index);
            var oldOpaque=GlassAtlas.Render(style,292,22,Surface.Inactive);
            Check(Over(oldOpaque,(11*292+64)*4,0,255)<100,"Regression fixture catches the old opaque track");
            Check(left.TextColor.RGBA==0xffffffff && right.TextColor.RGBA==0xffffffff,
                "Both labels supply white ink");
            bool clear=true;
            for(int y=3;y<19;y++)
            for(int x=0;x<292;x++)
            for(int channel=0;channel<3;channel++)
            {
                int k=(y*292+x)*4;
                // White text, its dark outline and the blue selection must all survive.
                clear &= Over(rgba,k,channel,255)==255 && Over(rgba,k,channel,12)==12 &&
                    Over(rgba,k,channel,160)==160;
            }
            Check(clear,"Last-drawn glass frame leaves letters, emblems and selection unchanged");
            var prior=(AtkResNode*)&oldSlide;
            Check(slide.PartsList==oldSlide.PartsList && slide.PartId==oldSlide.PartId &&
                pieces[1]->Alpha_2==prior->Alpha_2 && pieces[1]->Color.A==prior->Color.A &&
                pieces[1]->AddBlue>pieces[1]->AddRed && pieces[1]->AddBlue_2>pieces[1]->AddRed_2 &&
                pieces[1]->X==146*side, "Accent the moving selection without filling its transparent pixels");
            draw.Restore();
            Check(Same(&frame,&oldFrame) && Same(&slide,&oldSlide) && Same(&left,&oldLeft) &&
                Same(&right,&oldRight) && !draw.Detached && draw.Conflicts==0,"Restore the original switch");
        }
        Console.WriteLine($"Prism frame-last regression · {checks-start} checks passed");
    }
}
