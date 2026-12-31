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
        Console.WriteLine($"Prism class switch · {checks-start} checks passed");
    }
}
