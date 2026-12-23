using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using SentinelCore.UI;
using static SentinelCore.UI.Obsidian;

namespace SentinelPrism;

internal sealed partial class Feature
{
    private readonly IDalamudTextureWrap?[] samples = new IDalamudTextureWrap?[(int)GlassAtlas.Surface.Count];
    private IDalamudTextureWrap? previewIcons;
    private Finish? sampled;
    private long refresh;
    private void ReleasePreview()
    {
        for (int i=0;i<samples.Length;i++) { samples[i]?.Dispose(); samples[i]=null; }
        previewIcons?.Dispose();
        previewIcons=null;
        sampled=null;
    }

    private void GalleryCard(ObsidianCanvas c,ref Rows r,Finish f)
    {
        var tile = c.At(0,r.Y,c.Width,211);
        r.Y+=230;
        if(!ImGui.IsRectVisible(tile.Origin,tile.Point(tile.Width,tile.Height))) return;
        if (textures!=null && f!=sampled && Environment.TickCount64>=refresh)
        {
            ReleasePreview();
            refresh = Environment.TickCount64 + 175;
            try
            {
                var style=f.Style();
                for(int i=0;i<samples.Length;i++)
                {
                    var surface=(GlassAtlas.Surface)i;
                    if (surface is GlassAtlas.Surface.Button or GlassAtlas.Surface.Paper or GlassAtlas.Surface.Row || (int)surface >= (int)GlassAtlas.Surface.Clear) continue;
                    int w=surface switch { GlassAtlas.Surface.Window=>280, GlassAtlas.Surface.Panel=>176, _=>120 };
                    int h=surface switch { GlassAtlas.Surface.Window=>136, GlassAtlas.Surface.Panel=>72,
                        GlassAtlas.Surface.Tooltip=>60, _=>36 };
                    samples[i]=textures.CreateFromRaw(RawImageSpecification.Rgba32(w,h),
                        GlassAtlas.Render(style,w,h,surface),"Prism preview");
                }
                previewIcons=textures.CreateFromRaw(RawImageSpecification.Rgba32(IconArt.Width,IconArt.Height),
                    IconArt.Render(style),"Prism icon samples");
            }
            catch { ReleasePreview(); note="Using flat preview. Check texture support."; }
            sampled=f;
        }
        var dl=tile.Draw;
        float w0=tile.Width;
        static uint PaintRaw(uint rgb,float a=1) => ImGui.GetColorU32(new Vector4(Finish.Rgb(rgb),a));
        void Plate(GlassAtlas.Surface s,float x,float y,float w,float h)
        {
            var left=tile.Point(x,y);
            var right=tile.Point(x+w,y+h);
            float rad=tile.Scale*Math.Min(16,h/2)*f.Rounding/100f;
            if(samples[(int)s] is {} layer)
                dl.AddImageRounded(layer.Handle,left,right,Vector2.Zero,Vector2.One,uint.MaxValue,rad);
            else
            {
                dl.AddRectFilled(left,right,PaintRaw(s switch {
                    GlassAtlas.Surface.Selected=>f.Accent, GlassAtlas.Surface.Tooltip=>0x111727,_=>f.Tint },f.Opacity/100f),rad);
                dl.AddRect(left,right,PaintRaw(0xffffff,f.Border/100f),rad);
            }
        }
        dl.AddRectFilled(tile.Origin,tile.Point(w0,211),PaintRaw(bright?0xcde7f8u:0x0f1736u),tile.Scale*18);
        dl.AddCircleFilled(tile.Point(w0*.74f,107),90*tile.Scale,PaintRaw(0xcb80e9,.47f),48);
        dl.AddCircleFilled(tile.Point(w0*.26f,95),76*tile.Scale,PaintRaw(0x55c0ff,.52f),48);
        Plate(GlassAtlas.Surface.Window,11,10,w0-22,191);
        tile.Text(f.Theme,31,37,23,w0*.63f,Ink,true);
        tile.Text("SAMPLE",w0*.67f,37,14,w0*.33f-30,Ink,true,1);
        float leftWidth=w0*.51f;
        Plate(GlassAtlas.Surface.Panel,27,61,leftWidth-25,119);
        float tab=(leftWidth-49)/2;
        Plate(GlassAtlas.Surface.Selected,36,70,tab,33);
        tile.Text("Items",36,86,16,tab,Ink,true,.5f);
        Plate(GlassAtlas.Surface.Inactive,40+tab,70,tab,33);
        tile.Text("Key Items",40+tab,86,16,tab,Ink,false,.5f);
        float slot=Math.Min(44,(leftWidth-64)/5f);
        for (int i=0;i<5;i++)
        {
            float x=38+i*(slot+4);
            dl.AddRectFilled(tile.Point(x,116),tile.Point(x+slot,116+slot),PaintRaw(0x0a0c28,.48f),7*tile.Scale);
            if (settings.CrystalIcons && (i > 0 || settings.CrystalJobIcons) && previewIcons is {} sheet)
            {
                int id=i switch { 0=>19, 1=>8, 2=>18, 3=>51, _=>43 };
                Vector2 uv=new((id%IconArt.Columns)/(float)IconArt.Columns,(id/IconArt.Columns)/(float)IconArt.Rows);
                dl.AddImageRounded(sheet.Handle,tile.Point(x,116),tile.Point(x+slot,116+slot),uv,
                    uv+new Vector2(1f/IconArt.Columns,1f/IconArt.Rows),uint.MaxValue,5*tile.Scale);
            }
            else if(i<3)tile.Icon(i==0?ObsidianIcon.Star:i==1?ObsidianIcon.Bag:ObsidianIcon.Shield,x+slot/2,116+slot/2,slot*.62f,Ink);
        }
        float X=leftWidth+17,W=w0-X-26;
        Plate(GlassAtlas.Surface.Tooltip,X,61,W,62);
        tile.Text("Crystal shard",X+15,79,17,W-30,Ink,true);
        tile.Text("Crafting material",X+15,103,15,W-30,Silver);
        dl.AddRectFilled(tile.Point(X+3,136),tile.Point(X+W-3,143),PaintRaw(0x081531,.67f),4*tile.Scale);
        dl.AddRectFilled(tile.Point(X+3,136),tile.Point(X+W*.71f,143),PaintRaw(f.Accent),4*tile.Scale);
        Plate(GlassAtlas.Surface.Selected,X,153,W,32);
        tile.Text("Confirm",X,169,17,W,Ink,true,.5f);
    }

    internal bool SavePreset(string label, Finish value)
    {
        label=label.Trim();
        if (!Settings.GoodLabel(label) || !value.Valid || settings.Presets.Count>=48 || !settings.Presets.TryAdd(label,value))
        {
            note="Enter a unique name of 1–32 letters, digits or simple punctuation. Limit 48.";
            return false;
        }
        picked=label;
        newLabel=delete="";
        Changed("Saved " + label);
        return true;
    }
    private void Assign(ref Rows r,string key,string display)
    {
        if (key.Length==0) return;
        var before=settings.Links.GetValueOrDefault(key,"");
        if (r.Button("assign"+key,display+"  ·  "+(before==""?"Link":before),0,2,before!=""?Mint:Ink,"Link the selected preset"))
        {
            if (settings.Links.Count < 512 || settings.Links.ContainsKey(key))
            {
                settings.Links[key]=picked;
                manual=null;
                SelectCharacter(current,activity);
                Changed("Linked "+display+" to "+picked);
            }
            else note="Remove a link before assigning another.";
        }
        if(r.Button("unlink"+key,"Clear link",1,2))
        {
            settings.Links.Remove(key);
            SelectCharacter(current,activity);
            Changed();
        }
    }
    private void Profiles(ObsidianCanvas c,ref Rows r)
    {
        r.Value("Active finish",linked.Length==0?"Default · "+Effective.Theme:linked+(manual==null?"":" · adjusted"));
        r.Field("presetname",ref newLabel,"New preset name",33);
        if (r.Button("save","Save current",0,3,Mint)) SavePreset(newLabel,Effective);
        if (r.Button("export","Copy finish",1,3))
        {
            try { ImGui.SetClipboardText(Effective.Export()); note="Copied cosmetic values only."; }
            catch { note="Clipboard unavailable."; }
        }
        if (r.Button("import","Import preview",2,3))
        {
            try { imported=Finish.Import(ImGui.GetClipboardText()); }
            catch { imported=null; }
            note=imported==null?"Invalid or incompatible preset.":"Review the finish below. Enter a new name to save it.";
        }
        if(imported is {} candidate)
        {
            GalleryCard(c,ref r,candidate);
            if(r.Button("importsave","Save imported finish",0,2,Mint) && SavePreset(newLabel,candidate)) imported=null;
            if(r.Button("discard","Discard",1,2)) imported=null;
        }
        if (settings.Presets.Count==0) { r.Paragraph("Save a finish to link it to this character, a Sentinel Profile or an activity."); return; }
        if (!settings.Presets.ContainsKey(picked)) picked=settings.Presets.Keys.First();
        c.Cursor(4,r.Y);
        ImGui.SetNextItemWidth(c.Width*.72f*c.Scale);
        if(ImGui.BeginCombo("Saved finish",picked))
        {
            try { foreach(string p in settings.Presets.Keys) if(ImGui.Selectable(p,picked==p)){picked=p;delete="";} }
            finally{ImGui.EndCombo();}
        }
        r.Y+=Math.Max(46,ImGui.GetItemRectSize().Y/c.Scale+10);
        var f=settings.Presets[picked];
        if (r.Button("apply","Apply",0,3,Mint)) Edit(f,true);
        if (r.Button("copy","Duplicate",1,3)) SavePreset(newLabel,f);
        if (r.Button("remove",delete==picked?"Confirm delete":"Delete",2,3,Gold))
        {
            if (delete!=picked) delete=picked;
            else { settings.Delete(picked); picked=delete=""; SelectCharacter(current,activity); Changed(); return; }
        }
        r.Line("Automatic selection",Mint,true);
        r.Paragraph("Choose a saved finish above, then link it below. The last applied Sentinel Profile has priority over activity, character and default. Links never turn Prism on.");
        if(profileKey.Length>0) Assign(ref r,profileKey,profileName);
        else r.Line("No applied Sentinel Profile detected.",Muted);
        if (current!=0) Assign(ref r,character,"This character");
        foreach (var a in activities) Assign(ref r,"activity/"+a,a+(activity==a?" · now":""));
        if(manual!=null && r.Button("resume","Return to linked preset")) { manual=null; Changed(); }
    }
}
