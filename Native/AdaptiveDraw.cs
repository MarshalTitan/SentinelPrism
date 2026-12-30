using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal static unsafe partial class IconArt
{
    internal static int SharedGlyph(uint key,int x,int y,int w,int h) =>
        Sheets.TryGetValue(key,out var sheet) && sheet == Sheet.Circle ? Circle(x,y,w,h) : -1;
}

internal sealed unsafe partial class NativeDraw
{
    private Recognition? recognition;
    private bool shared;
    private int fixedCount;
    internal int ShapeHash, Verified, Compatible, Potential, Uncertain;
    internal bool Review, Withheld;
    internal int AutomaticCount => shared ? Math.Max(0, Count-fixedCount) : 0;

    private static readonly Dictionary<uint,string> SharedSheets = MakeSheets();
    private static Dictionary<uint,string> MakeSheets()
    {
        Dictionary<uint,string> ids = [];
        void Add(string role, params string[] sheets)
        {
            foreach (var sheet in sheets) IconArt.RegisterSheet(ids,sheet,role);
        }
        Add("stepper","NumericStepperA","NumericStepperB","NumericStepper");
        Add("check","CheckBoxA","CheckBoxB","RadioButtonA","Checkbox");
        Add("rail","ScrollBarA","ScrollBarB","SliderA","SliderB","Slider","ScrollBar");
        Add("input","TextInputA","TextInputB","NumericInputA","NumericInputB");
        Add("gauge","GaugeBarA","GaugeBarB","GaugeBar");
        Add("separator","LineA","LineB","Separator");
        return ids;
    }

    // All geometry is native logical geometry. Recognition is keyed on the
    // unmodified source part, its typed owner, target shape and requested role.
    internal static Confidence Classify(in Fit f)
    {
        if (f.Sheet == 0 || f.Width is 0 or > 4096 || f.Height is 0 or > 4096 ||
            f.U + f.Width > 8192 || f.V + f.Height > 8192 ||
            f.W is 0 or > 8192 || f.H is 0 or > 8192 ||
            f.Type != (int)NodeType.Image && f.Type != (int)NodeType.NineGrid) return Confidence.Uncertain;
        var kind = (Surface)f.Face;
        var role = (ComponentType)f.Role;
        var skin = Known.GetValueOrDefault(f.Sheet);
        string? sheet = SharedSheets.GetValueOrDefault(f.Sheet);
        bool image = f.Type == (int)NodeType.Image;
        if (f.Width + f.U > 2048 || f.Height + f.V > 2048) return Confidence.Uncertain;
        if (f.Symbol >= 0)
        {
            if (!image || f.W is < 8 or > 64 || f.H is < 8 or > 64 || Math.Abs(f.W-f.H)>4) return Confidence.Uncertain;
            if (IconArt.SharedGlyph(f.Sheet,f.U,f.V,f.Width,f.Height) == f.Symbol ||
                sheet == "stepper" && role == ComponentType.NumericInput && f.Symbol is IconArt.StepUp or IconArt.StepDown &&
                f.Width == f.Height && f.Width is >= 8 and <= 64) return Confidence.Verified;
            return Confidence.Unknown;
        }
        if (kind is Surface.Window or Surface.Paper or Surface.MapEdge or Surface.Clear)
        {
            if (f.Role != -1 && role != ComponentType.Window) return Confidence.Uncertain;
            if (kind == Surface.Clear)
                return StandardParts.GetValueOrDefault(f.Sheet) == StandardPart.Inset ? Confidence.Verified : Confidence.Protected;
            return StandardParts.ContainsKey(f.Sheet) && !image && f.W >= 96 && f.H >= 48 &&
                f.ParentW >= 64 && f.ParentH >= 30 && f.W >= .9*f.ParentW && f.H >= .9*f.ParentH &&
                f.W <= 1.1*f.ParentW && f.H <= 1.1*f.ParentH ? Confidence.Verified : Confidence.Uncertain;
        }
        if (sheet == "separator" && f.H <= 4 && f.W >= 32 && f.Height <= 12) return Confidence.Verified;
        if (f.Role < 0)
            return !image && skin == Asset.List && f.W >= 80 && f.H >= 32 ? Confidence.Compatible : Confidence.Unknown;
        if (f.W > f.ParentW+12 || f.H > f.ParentH+12 || f.ParentW == 0 || f.ParentH == 0) return Confidence.Uncertain;
        if (role == ComponentType.Button && skin == Asset.Button && f.W >= 28 && f.H is >= 10 and <= 64 &&
            f.W >= 1.5*f.H && f.Width is >= 8 and <= 512 && f.Height is >= 8 and <= 128 &&
            (!image || f.Width>=f.Height*1.5))
            return !image && f.H is >= 16 and <= 40 ? Confidence.Verified : Confidence.Compatible;
        if (role == ComponentType.DropDownList && !image && DropDownSkins.ContainsKey(f.Sheet)) return Confidence.Verified;
        if (role is ComponentType.Tab or ComponentType.RadioButton && !image && skin is Asset.Tab or Asset.Split)
            return Confidence.Verified;
        if (role == ComponentType.CheckBox && sheet == "check" && f.W <= 64 && f.H <= 64) return Confidence.Verified;
        if (role is ComponentType.Slider or ComponentType.ScrollBar && !image && sheet == "rail") return Confidence.Verified;
        if (role == ComponentType.GaugeBar && !image && sheet == "gauge") return Confidence.Verified;
        if (role is ComponentType.TextInput or ComponentType.NumericInput && !image && sheet is "input" or "stepper")
            return Confidence.Verified;
        if (!image && skin == Asset.List && role is ComponentType.List or ComponentType.TreeList or ComponentType.ListItemRenderer)
            return Confidence.Compatible;
        return skin == Asset.Unknown && sheet == null ? Confidence.Unknown : Confidence.Uncertain;
    }

    private bool Allow(AtkResNode* owner, AtkComponentBase* cm, AtkResNode* n, AtkUldPart part, uint key, Surface kind, int symbol)
    {
        if (recognition == null) return false;
        int role = cm == null ? -1 : (int)((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType;
        var parent = owner == null ? unit->RootNode : owner;
        var fit = new Fit(key,part.U,part.V,part.Width,part.Height,n->Width,n->Height,parent->Width,parent->Height,
            role,(int)n->Type,(int)kind,symbol);
        var result = recognition.Resolve(fit);
        ShapeHash = HashCode.Combine(ShapeHash, n->NodeId, fit);
        if (result == Confidence.Verified) Verified++;
        else if (result == Confidence.Compatible) Compatible++;
        else { if (result != Confidence.Protected) Uncertain++; return false; }
        var rule = kind is Surface.Window or Surface.Paper or Surface.MapEdge or Surface.Clear ? "frame" :
            SharedSheets.GetValueOrDefault(key) == "separator" ? "separator" :
            symbol >= 0 ? (role == (int)ComponentType.NumericInput ? "stepper" : "symbol") :
            role < 0 ? "panel" : (ComponentType)role switch
            {
                ComponentType.Button => "button",
                ComponentType.RadioButton or ComponentType.Tab => "tab",
                ComponentType.CheckBox => "check",
                ComponentType.ScrollBar or ComponentType.Slider => "rail",
                ComponentType.DropDownList => "dropdown",
                ComponentType.NumericInput or ComponentType.TextInput => "input",
                ComponentType.GaugeBar => "gauge",
                _ => "panel"
            };
        Potential++;
        if (!Review && recognition.Options.Allows(rule,result == Confidence.Compatible)) return true;
        Hold(n);
        return false;
    }

    private void Adaptive(NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now)
    {
        if (recognition == null || !recognition.Options.Automatic || plates == null) return;
        fixedCount = Count;
        var prior = (Hidden,Framed,Replaced,Insets);
        shared = true;
        Review = recognition.Options.Mode == 2 && !recognition.Options.ApprovedWindows.Contains(name);
        var manager = &unit->UldManager;
        int budget = 3072;
        if (group.Id != "frames") StandardFrames(style,plates);
        hasSymbols = iconSheet != null;
        for (int i=0; i<manager->NodeListCount && budget-- > 0 && Count < undo.Length; i++)
        {
            var node = manager->NodeList[i];
            if (!Visible(node)) continue;
            ShapeHash = HashCode.Combine(ShapeHash,node->NodeId,(int)node->Type,node->Width,node->Height);
            if (IsComponent(node))
            {
                var owner = (AtkComponentNode*)node;
                var cm = owner->Component;
                if (!Ready(cm,owner)) { Uncertain++; continue; }
                var type = ((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType;
                if (type is ComponentType.Icon or ComponentType.DragDrop or ComponentType.IconText) continue;
                if (type == ComponentType.Window)
                {
                    if (hasSymbols) Inside(i,cm,style,plates,now,ref budget);
                    continue;
                }
                if (type is not (ComponentType.Button or ComponentType.CheckBox or ComponentType.DropDownList or
                    ComponentType.Tab or ComponentType.RadioButton or ComponentType.NumericInput or ComponentType.TextInput or
                    ComponentType.GaugeBar or ComponentType.ScrollBar or ComponentType.Slider or ComponentType.Base or
                    ComponentType.List or ComponentType.ListItemRenderer or ComponentType.TreeList)) { Uncertain++; continue; }
                Component(i,group,style,plates,now,ref budget);
            }
            else if (style.Panels && node->Type == NodeType.NineGrid && Sheet(node) == Asset.List)
                PaintGrid(-1,i,Surface.Panel,style,plates,0);
            else if (style.Panels && node->Type is NodeType.Image or NodeType.NineGrid &&
                Resource(node) != null && SharedSheets.GetValueOrDefault(Resource(node)->TexPathHash)=="separator")
                PaintGrid(-1,i,Surface.Panel,style,null,0,tint:TintOnly.Gauge);
            else if (hasSymbols && node->Type == NodeType.Image) Symbol(-1,i,null,node,style);
        }
        if (budget < 0 || Count == undo.Length) Uncertain++;
        if (!recognition.Options.Partial && (Uncertain > 0 || Conflicts > 0 || Remaining() > 0))
        {
            for (int i=fixedCount; i<Count; i++) Hold(undo[i].Node,undo[i].SourceSheet);
            Rollback(fixedCount);
            Withheld = true;
            (Hidden,Framed,Replaced,Insets) = prior;
            SymbolsDrawn = ButtonsDrawn = TabsDrawn = ActiveTabs = 0;
        }
    }

    // A deliberate opt-out or review hold isn't an unknown texture. Only use
    // these value-only markers for reporting, never as evidence to apply a rule.
    private readonly record struct Held(uint Node, NodeType Type, ushort W, ushort H, uint Sheet);
    private Held[]? held;
    private int heldCount;
    private void Hold(AtkResNode* n, uint? sheet = null)
    {
        if (heldCount >= undo.Length) return;
        if (sheet == null)
        {
            var resource = Resource(n);
            if (resource == null) return;
            sheet = resource->TexPathHash;
        }
        held ??= new Held[undo.Length];
        held[heldCount++] = new(n->NodeId,n->Type,n->Width,n->Height,sheet.Value);
    }

    private struct Audit
    {
        public int Budget, Missing, Preserved;
        public bool Details;
        public Coverage.Sample? Sample;
    }

    // Strict mode must check every eligible surface. The short opt-in
    // coverage report samples only a few large parts and cannot be used
    // as a completeness check. No strings, history or allocations in this path.
    private int Remaining()
    {
        Audit audit = new() { Budget=3072 };
        InspectLayout(&unit->UldManager,0,null,0,ref audit);
        return audit.Missing;
    }

    internal void Inventory(Recognition.Window row, bool details)
    {
        var sample = row.History;
        sample.Parts.Clear();
        Audit audit = new() { Budget=3072, Sample=sample, Details=details };
        if (Canvas) audit.Preserved++;
        else if (unit != null && Visible(unit->RootNode) && Valid(&unit->UldManager) &&
            unit->UldManager.BaseType == AtkUldManagerBaseType.Widget &&
            unit->UldManager.LoadedState == AtkLoadState.Loaded)
            InspectLayout(&unit->UldManager,0,null,0,ref audit);
        row.Unsupported = Math.Max(Uncertain,audit.Missing);
        row.Preserved = audit.Preserved;
    }

    // Resolve only through an explicitly validated owner and at most one
    // nested control, just like the native renderer. Never inspect text nodes,
    // list data, arbitrary ancestors, player icons or external textures.
    private void InspectLayout(AtkUldManager* manager, int depth, ComponentType? parent,
        uint parentId, ref Audit audit)
    {
        for (int i=0; i<manager->NodeListCount; i++)
        {
            if (--audit.Budget < 0) { audit.Missing++; return; }
            var n=manager->NodeList[i];
            if (!Visible(n)) continue;
            if (IsComponent(n))
            {
                var owner = (AtkComponentNode*)n;
                var cm = owner->Component;
                if (!Ready(cm,owner)) { audit.Missing++; continue; }
                var type = ((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType;
                if (type is ComponentType.Icon or ComponentType.DragDrop or ComponentType.IconText)
                { audit.Preserved++; continue; }
                if (depth>=2 || type is not (ComponentType.Button or ComponentType.CheckBox or
                    ComponentType.DropDownList or ComponentType.Tab or ComponentType.RadioButton or
                    ComponentType.NumericInput or ComponentType.TextInput or ComponentType.GaugeBar or
                    ComponentType.ScrollBar or ComponentType.Slider or ComponentType.Base or ComponentType.Window or
                    ComponentType.List or ComponentType.ListItemRenderer or ComponentType.TreeList))
                {
                    audit.Missing++;
                    if (audit.Details && audit.Sample is { Parts.Count: <64 } sample)
                        AddShape(sample,n,$"Component{(int)type}",0,0,0,0,0,0,"stock");
                    continue;
                }
                InspectLayout(&cm->UldManager,depth+1,type,n->NodeId,ref audit);
                if (audit.Budget < 0) return;
            }
            else if (n->Type is NodeType.Image or NodeType.NineGrid && n->Width>0 && n->Height>0)
                InspectSurface(n,parent,parentId,ref audit);
            if (audit.Sample == null && audit.Missing>0) return;
        }
    }

    private void InspectSurface(AtkResNode* n, ComponentType? parent, uint parentId, ref Audit audit)
    {
        static string Scope(ComponentType? t,uint id) => t == null ? "root" : $"{t}{id}";
        for (int i=0;i<Count;i++)
        {
            ref var u = ref undo[i];
            if (u.Node!=n) continue;
            // Keep at least half of the bounded sample available for misses.
            if (audit.Sample is { Parts.Count: <32 } sample)
                AddShape(sample,n,Scope(parent,parentId),u.SourcePart,u.SourceSheet,u.U,u.V,u.W,u.H,
                    u.Symbol ? "symbol" : u.Cleared ? "clear" : u.Borrowed==null ? "tint" : u.Kind.ToString());
            return;
        }
        if (n->Color.A==0) return;
        var texture = Resource(n);
        if (texture!=null && texture->IconId is not (0 or uint.MaxValue)) { audit.Preserved++; return; }
        uint sheet = texture==null ? 0 : texture->TexPathHash;
        if (audit.Sample!=null && held!=null && held.AsSpan(0,heldCount)
            .Contains(new Held(n->NodeId,n->Type,n->Width,n->Height,sheet)))
        { audit.Preserved++; return; }

        // Unidentified nine-grids (including tiny inputs) and stock control
        // faces need review. Standalone image artwork stays protected.
        bool candidate = n->Type==NodeType.NineGrid ||
            parent is ComponentType.Button or ComponentType.CheckBox or ComponentType.Tab or
                ComponentType.RadioButton or ComponentType.DropDownList or ComponentType.Slider or
                ComponentType.ScrollBar or ComponentType.NumericInput or ComponentType.TextInput ||
            SharedSheets.ContainsKey(sheet) || StandardParts.ContainsKey(sheet) ||
            Known.GetValueOrDefault(sheet) is Asset.Shell or Asset.Button or Asset.Split or Asset.Tab or Asset.Gradient;
        if (!candidate) { audit.Preserved++; return; }
        audit.Missing++;
        if (!audit.Details || audit.Sample==null || audit.Sample.Parts.Count>=64) return;
        uint id = n->Type==NodeType.Image ? ((AtkImageNode*)n)->PartId : ((AtkNineGridNode*)n)->PartId;
        AtkUldPart part = default;
        if (texture!=null)
        {
            var list = n->Type==NodeType.Image ? ((AtkImageNode*)n)->PartsList : ((AtkNineGridNode*)n)->PartsList;
            part = list->Parts[id]; // Resource already checked the part and count
        }
        AddShape(audit.Sample,n,Scope(parent,parentId),id,sheet,part.U,part.V,part.Width,part.Height,"stock");
    }
}
