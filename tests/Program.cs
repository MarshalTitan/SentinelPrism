using SentinelPrism;
using SentinelCore.Ipc;
using SentinelCore.UI;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

DeepChecks.Run();
AdaptiveChecks.Run();
ControlChecks.Run();
int checks=0;
void Require(bool condition,string reason)
{
    if(!condition) throw new Exception(reason);
    checks++;
}
var dalamud = typeof(Dalamud.Plugin.IDalamudPluginInterface).Assembly;
var header = dalamud.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(x => x.Key == "GitHashClientStructs")?.Value;
Console.WriteLine($"API assembly {dalamud.GetName().Version}, ClientStructs metadata {header}");
Require(NativePrism.KnownHeaders(dalamud.GetName().Version!, header),"Actual pinned runtime must pass the header check");
var s=new Settings();
var migration=JsonSerializer.Deserialize<Settings>("""{"EnabledGroups":["item","chat"],"Enabled":false}""")!;
migration.Repair();
Require(migration.CrystalIcons && migration.Groups.SetEquals(["item","chat"]),"Previous version groups preserved");
migration.AddWindowSet();
migration.AddWindowSet();
Require(!migration.Enabled && migration.Groups.Count == 28 && migration.Groups.IsSupersetOf(["item","blu","confirm","market","retainer","shop","supply"]) && migration.Groups.Contains("social") && migration.Groups.Contains("context") && migration.Groups.Contains("chat") &&
    migration.Groups.Contains("progress") && migration.Groups.Contains("gather"), "Window set is additive and cannot activate Prism");
migration.CrystalJobIcons=false;
Require(JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(migration))!.Style(migration.Base,false,false) is
    { JobIcons:false, Icons:true }, "Job icon opt-out is independent");
migration.CrystalIcons=false;
Require(!JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(migration))!.Style(migration.Base,false,false).Icons,
    "Icon opt-out persists");
var recovered = new Settings { EnabledGroups = ["chat"], CrystalIcons=false, Tabs=false, CrystalJobIcons=false, PackOnly=true };
recovered.MenuControls();
recovered.MenuControls();
Require(recovered.CrystalIcons && recovered.Tabs && recovered.PackOnly && !recovered.CrystalJobIcons &&
    !recovered.Enabled && recovered.Groups.SetEquals(["chat","character","menus"]), "Isolated menu repair");
var saves=0;
using var f=new Feature(s,()=>saves++);
NativeAppearance Call(string command) => NativeAppearance.Decode(f.Exchange(command)) ?? throw new Exception("IPC reply "+command);
Require(!s.Enabled && s.Groups.Count==8 && !s.Groups.Any(id=>NativeCatalog.Groups.Single(g=>g.Id==id).Hud),"Opt-in defaults");
Require(HubDirectory.Find("SentinelPrism")?.Command=="/sprism","Hub directory");
Require(!Call("on").Enabled && s.Page==0,"No unknown runtime");
f.CheckBuild("game/a");
Require(!Call("on").Enabled,"No silent consent");
f.Enable(true);
Require(Call("status").Enabled && saves>0,"Enable");
Require(f.Palette()=="5266CD|0898FF|1", "Linked HUD receives only the active colour pair and quality");
var glass = ThemeSpec.LiquidCrystal;
Require(ThemeSpec.TryImport(glass.Export(), out var paired) && paired == glass, "Hub Liquid Crystal round trip");
using (Appearance.Preview(paired))
{
    var original = s.Base;
    Require(Call("sync:1").Sync && f.Palette()=="5266CD|0898FF|1", "Sync retains the native Liquid Crystal palette");
    var adjusted = paired with { Name = "Custom", Accent = 0x12c4dd };
    using (Appearance.Preview(adjusted))
        Require(f.Palette()=="5266CD|12C4DD|1", "Custom accent follows without changing the native tint");
    Require(s.Base==original && f.Palette()=="5266CD|0898FF|1", "Restoring the shell leaves native preferences intact");
    Require(!Call("sync:0").Sync, "Native and plugin appearance remain independent by default");
}
Require(Call("off").Enabled==false && Call("on").Enabled,"Same build");
Require(!Call("restore").Enabled && !Call("on").Enabled && s.ApprovedBuild.Length==0,"Restoration");
f.Enable(true);
f.CheckBuild("game/b");
Require(f.Palette()=="", "Disabled Prism withdraws its HUD palette");
Require(!s.Enabled && !Call("on").Enabled,"Patch fail closed");
Require(f.Exchange("theme:unknown")=="" && f.Exchange("quality:9")=="" && f.Exchange("opacity:-2")=="" && f.Exchange("on;other")=="","Strict requests");
Require(Call("opacity:0").Opacity==40 && Call("opacity:77").Opacity==77,"Opacity guard");
Require(Call("quality:3").Quality==3 && Call("sync:1").Sync,"Hub changes");
Require(Call("theme:Sakura") is { Theme:"Sakura", Sync:false, Quality:3, Opacity:77, Enabled:false },"No activation on theme change");
Require(f.SavePreset("Field 1",s.Base) && !f.SavePreset("Field 1",s.Base) && !f.SavePreset("##",s.Base),"Name protection");
Require(Call("preset:Field 1").Theme=="Sakura","Hub presets");
Require(Call("settings")!=null && s.Page==11 && Call("preview")!=null && s.Page==1 && Call("presets")!=null && s.Page==9,"Hub routing");
f.Command("performance");
Require(s.Page==7,"Command");
Require(f.Command("pack") && s.Page == 12 && f.Pages.Length > 12, "Pack command");
var only = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(new Settings { PackOnly = true }))!;
Require(only.Style(only.Base, false, false).PackOnly && !s.PackOnly, "Pack-only persists and defaults off");
var key=Settings.Character(1);
Require(key!="" && key!=Settings.Character(2) && Settings.Character(0)=="","Character separation");
s.Presets["Gold"]=Finish.Find("Imperial")!;
s.Presets["Cold"]=Finish.Find("Arctic")!;
s.Links[key]="Field 1";
s.Links["activity/Crafting"]="Cold";
var id=Guid.NewGuid();
s.Links["profile/"+id]="Gold";
s.Base=new();
f.SelectCharacter(1);
Require(Call("status").Theme=="Sakura","Character appearance");
f.SelectCharacter(1,"Crafting");
Require(Call("status").Theme=="Arctic","Activity priority");
f.ReadProfile(JsonSerializer.Serialize(new{Schema=1,Applying=false,SelectedProfileId=Guid.NewGuid(),LastAppliedProfileId=id,Profiles=new[]{new{Id=id,Name="Profile"}}}));
f.SelectCharacter(1,"Crafting");
Require(Call("status").Theme=="Imperial","Applied over selected");
f.ReadProfile("bad");
f.SelectCharacter(2);
Require(Call("status").Theme=="Liquid Crystal","Unavailable Profiles fallback");
s.Groups.Add("casts");
Require(!s.Style(s.Base,true,false).Groups.Contains("casts") && s.Style(s.Base,false,false).Groups.Contains("casts"),"HUD handoff");
Require(s.Style(s.Base,false,true) is {ReducedMotion:true, IntervalMs:>=750} && s.Style(s.Base,false,true).Quality==s.Base.Quality,"Background budgets");
s.Rails=s.Checks=false;
Require(s.Style(s.Base,false,false) is { Rails:false, Checks:false },"Native rail and check opt-outs");
Require(!f.SurfaceReport().Contains(key) && !f.SurfaceReport().Contains("Field 1"),"Anonymous local counts");
s.Delete("Gold");
var old=Newtonsoft.Json.JsonConvert.SerializeObject(s);
var restored=Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(old)!;
restored.Repair();
Require(restored.Links.Count==2 && restored.Presets.Count==2 && restored.Groups.SetEquals(s.Groups) && restored.Base==s.Base,"Config roundtrip");
restored.Groups.Clear();
var withoutGroups=Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(Newtonsoft.Json.JsonConvert.SerializeObject(restored))!;
withoutGroups.Repair();
Require(withoutGroups.Groups.Count==0 && !withoutGroups.Checks && !withoutGroups.Rails,"Persist explicit component opt-outs");
restored.Groups.Add("unsafe");restored.Interval=-1;restored.Base=new(){Tint=0xffffffff};restored.Repair();
Require(restored.Interval==100 && restored.Base==new Finish() && !restored.Groups.Contains("unsafe"),"Repair");
foreach(var t in Finish.Themes)
{
    var linked = t.WithPalette(glass with { ReducedMotion = true });
    Require(linked == (t with { Theme = "Liquid Crystal", Tint = 0x5266cd, Accent = 0x0898ff, ReducedMotion = true }),
        "Liquid Crystal sync preserves finish controls and respects reduced motion");
    string json=t.Export();
    Require(t.Valid && Finish.Import(json)==t && !json.Contains("Character") && !json.Contains("Groups") && !json.Contains("Enabled") && !json.Contains("Build"),"Cosmetic roundtrip");
    Require(Finish.Import(json.Replace("{","{\"Enabled\":true,"))==null && Finish.Import(json.Replace("{","{\"Schema\":1,"))==null,"Reject foreign data");
    foreach(var theme in ThemeSpec.BuiltIns) Require(t.WithPalette(theme).Valid,"Shell palette");
}
Require(Finish.Import("{}")==null && Finish.Import(new string('x',4096))==null && Finish.Import(null)==null,"Reject incomplete data");
var groups=NativeCatalog.Groups;
Require(groups.SelectMany(g=>g.Addons).Distinct().Count()==groups.Sum(g=>g.Addons.Length),"Unique registrations");
Console.WriteLine($"PASS {checks} checks for registration, persistence, presets, IPC, safety and plugin handoff");
foreach(int q in Enumerable.Range(0,4))
{
    int side=new[]{48,80,112,144}[q];
    var style=new Finish{Quality=q}.Style();
    var clock=Stopwatch.StartNew();
    long bytes=0;
    for (int trial=0;trial<25;trial++)
        for(int i=0;i<(int)GlassAtlas.Surface.Count;i++)
        {
            var kind=(GlassAtlas.Surface)i;
            bool button=GlassAtlas.IsControl(kind);
            var data=kind == GlassAtlas.Surface.Clear ? GlassAtlas.Render(style,8,8,kind)
                : GlassAtlas.Render(style,button?64:side,button?32:side,kind);
            bytes+=data.Length;
        }
    Console.WriteLine($"Atlas {q} CPU-only {bytes/25} bytes, {clock.Elapsed.TotalMilliseconds/25:F3} ms/build (25 builds, no GPU)");
}
PackChecks.Run();
TexChecks.Run();
WindowTileChecks.Run();
ButtonTileChecks.Run();
MenuTileChecks.Run();
NativeChecks.Run();
SurfaceFixChecks.Run();
DropDownChecks.Run();
OuterChecks.Run();
IconChecks.Run();
SurfaceFixChecks.CrystalControls();
SurfaceFixChecks.TestSteppers();
SurfaceFixChecks.MapsAndWindows();
SurfaceFixChecks.ChatAndQueue();
SurfaceFixChecks.NoticeControls();
SurfaceFixChecks.CommandPaths();
SurfaceFixChecks.Catalog();
SurfaceFixChecks.Readability();
Parallel.For(0,4,i =>
{
    var local = new Settings();
    using var instance = new Feature(local,()=>{});
    instance.SelectCharacter((ulong)i+1);
    instance.CheckBuild("fixture/a");
    instance.Enable(true);
    instance.Exchange("quality:"+i);
    for (int pass=0;pass<16;pass++)
    {
        var style = local.Style(local.Base, false, i!=0);
        var plate=GlassAtlas.Render(style,80,80,false);
        if(!style.Enabled || local.Base.Quality!=i || plate.Length!=80*80*4) throw new Exception("State crossed simulated instances");
    }
    instance.Command("off");
    if (local.Enabled) throw new Exception("Shutdown failed");
});
Console.WriteLine("PASS Four parallel isolated setting + texture simulations, no clients or UI thread");
SurfaceTests.Run();
