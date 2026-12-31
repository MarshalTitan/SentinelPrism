using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void SwitchHeadings()
    {
        DisciplineChecks();
        int start = checks;
        AtkTextureResource resource = new() { TexPathHash = IconArt.PathHash("ui/uld/ToggleButton_hr1.tex") };
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart* parts = stackalloc AtkUldPart[2];
        parts[0] = new() { UldAsset = &asset, Width = 26, Height = 24, U = 173, V = 4 };
        parts[1] = new() { UldAsset = &asset, Width = 137, Height = 19, U = 8, V = 96 };
        AtkUldPartsList list = new() { Parts = parts, PartCount = 2 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = new AtkUldPartsList { Parts=parts, PartCount=1 }, Slice = 10 };

        AddonCharacterClass character = default;
        var unit = (AtkUnitBase*)&character;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1 = 1;
        AtkResNode root = new() { Type = NodeType.Res, Width = 302, Height = 440, NodeFlags = NodeFlags.Visible };
        unit->RootNode = &root;
        AtkComponentButton button = default;
        character.TabsNode = &button;
        AtkComponentNode owner = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Button };
        var track = Grid(&list, 30, 292, 22);
        var thumb = OuterImage(&list, 31, 146, 22);
        var baked = OuterImage(&list, 32, 137, 19);
        baked.PartId = 1;
        var oldBaked = baked;
        AtkTextNode text = default;
        text.TextColor.RGBA = 0xff0f0911;
        var caption = (AtkResNode*)&text;
        caption->Type = NodeType.Text;
        caption->NodeId = 33;
        caption->Width = 108;
        caption->Height = 20;
        caption->NodeFlags = NodeFlags.Visible;
        caption->Color.A = 224;
        caption->Alpha_2 = 205;
        caption->MultiplyRed = caption->MultiplyGreen = caption->MultiplyBlue = 17;
        caption->AddRed = -48;
        var original = text;
        var other = text;
        var second = (AtkResNode*)&other;
        second->NodeId = 34;
        second->X = 164;
        second->ParentNode = (AtkResNode*)&owner;
        var oldOther = other;
        var unrelated = text;
        var row = (AtkResNode*)&unrelated;
        row->NodeId = 35;
        row->Y = 180;
        row->ParentNode = &root;
        var beforeRow = unrelated;
        AtkResNode** nodes = stackalloc AtkResNode*[9];
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = second;
        nodes[2] = row;
        nodes[3] = (AtkResNode*)&track;
        nodes[4] = (AtkResNode*)&thumb;
        nodes[5] = (AtkResNode*)&baked;
        nodes[6] = caption;
        Component(&owner, (AtkComponentBase*)&button, &type, nodes+3, 4, 10);
        nodes[0]->ParentNode = &root;
        Manager(&unit->UldManager, nodes, 3);
        var draw = new NativeDraw();
        var group = Group("CharacterClass");
        draw.Begin(unit, group, Style, plates, 10, "CharacterClass");
        Check(thumb.PartsList == &list && nodes[4]->AddBlue > nodes[4]->AddRed && track.PartsList == &plates[(int)Surface.DisciplineCombat].List,
            "The selected and idle faces of the discipline switch remain distinct");
        Check(draw.Headings == 2 && text.TextColor.G==255 && other.TextColor.G==255 && (text.TextFlags&TextFlags.Edge)!=0 &&
            caption->MultiplyRed_2 == 100 && caption->Alpha_2 == 205 && text.TextColor.A == original.TextColor.A,
            "Light ink for component and widget-owned discipline headings");
        Check(Same(&baked, &oldBaked) && Same(&unrelated, &beforeRow), "Preserve combined images and class rows");
        draw.Restore();
        Check(Same(&text, &original) && Same(&other, &oldOther) && !draw.Detached, "Both label colours restored precisely");
        caption->NodeFlags = 0;
        second->Color.A = 0;
        button.ButtonBGNode = nodes[3];
        draw.Begin(unit, group, Style, plates, 10, "CharacterClass");
        Check(draw.Headings == 0 && track.PartsList == &plates[(int)Surface.DisciplineCombat].List &&
            thumb.PartsList == &list && nodes[4]->AddBlue > nodes[4]->AddRed && Same(&baked, &oldBaked) &&
            Same(&unrelated, &beforeRow), "Typed switch keeps glass without revealing hidden text or replacing baked artwork");
        draw.Restore();
        button.ButtonBGNode = null;
        second->Color.A = 224;
        other.TextColor.RGBA = 0xfffbf6ef;
        var oneLabel = other;
        draw.Begin(unit, group, Style, plates, 10, "CharacterClass");
        Check(draw.Headings == 1 && track.PartsList == &plates[(int)Surface.DisciplineCombat].List &&
            thumb.PartsList == &list && nodes[4]->AddBlue > nodes[4]->AddRed && other.TextColor.RGBA==0xffffffff &&
            (other.TextFlags&TextFlags.Edge)!=0, "A single visible native legend keeps the same glass and white ink");
        draw.Restore();
        character.TabsNode = null;
        nodes[0]->Y = 96;
        draw.Begin(unit, group, Style, plates, 10, "CharacterClass");
        Check(draw.Count == 0 && track.PartsList == &list && thumb.PartsList == &list && Same(&other,&oneLabel) &&
            draw.DisciplineStatus.Contains("no separate pair"), "Relocated split switch stays native before TabsNode binds");
        draw.Restore();
        nodes[0]->Y = 0;
        character.TabsNode = &button;
        text = original;
        other = oldOther;
        foreach (var style in new[] { Style with { Tabs = false }, Style with { PackOnly = true }, Style with { Enabled = false } })
        {
            draw.Begin(unit, group, style, plates, 11, "CharacterClass");
            Check(Same(&text, &original) && Same(&other, &oldOther) && draw.Count == 0, "No heading change with tabs off");
            draw.Restore();
        }
        resource.TexPathHash = 0xa0068647;
        draw.Begin(unit, group, Style, plates, 12, "CharacterClass");
        Check(Same(&baked, &oldBaked) && thumb.PartsList == &list, "Typed button alone cannot erase localized image layers");
        draw.Restore();
        resource.TexPathHash = IconArt.PathHash("ui/uld/img03/ToggleButton_hr1.tex");
        nodes[0]->NodeFlags &= ~NodeFlags.Enabled;
        draw.Begin(unit, group, Style, plates, 13, "CharacterClass");
        Check(draw.Headings == 0 && Same(&text, &original), "Keep disabled appearance");
        draw.Restore();
        nodes[0]->NodeFlags |= NodeFlags.Enabled;
        draw.Begin(unit, group, Style, plates, 14, "CharacterClass");
        caption->AddGreen = 69;
        draw.Restore();
        Check(caption->AddGreen == 69 && caption->AddRed == -48 && draw.Conflicts == 1,
            "Respect a later native colour change");
        text = original;

        // The recorder can wrap radio controls in a container. Only the
        // matching tabs receive high-contrast heading colours.
        AtkComponentNode panel = default;
        AtkComponentBase container = default;
        AtkUldComponentInfo baseType = new() { ComponentType = ComponentType.Base };
        AtkComponentRadioButton radio = default;
        type.ComponentType = ComponentType.RadioButton;
        Component(&owner, (AtkComponentBase*)&radio, &type, nodes+3, 4, 10);
        nodes[7] = (AtkResNode*)&panel;
        Component(&panel, &container, &baseType, nodes, 1, 22);
        Manager(&unit->UldManager, nodes+7, 1);
        foreach (var name in new[] { "ContentsReplaySetting", "ContentsFinder", "ShopExchangeCurrency" })
        {
            draw.Begin(unit, Group(name), Style, plates, 20, name);
            Check((text.TextColor.B >= 240) &&
                Same(&baked, &oldBaked), "Nested switch contrast scope " + name);
            draw.Restore();
            Check(Same(&text, &original) && !draw.Detached && draw.Conflicts == 0, "Nested switch rollback " + name);
        }
        Console.WriteLine($"Prism discipline and duty headings: {checks-start} passed");
    }
}
