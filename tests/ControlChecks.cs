using SentinelPrism;
using System.Text.Json;

internal static class ControlChecks
{
    internal static void Run()
    {
        int checks = 0;
        void Check(bool ok,string label)
        {
            if(!ok) throw new InvalidOperationException("Control · "+label);
            checks++;
        }
        var s=new Settings {EnabledGroups=["frames","configuration","chat"]};
        s.Repair();
        Check(s.Groups.IsSupersetOf(["workshop","letters","auxiliary","layout","chat","frames"]),"family migration");
        s.Groups.Remove("letters");s.Repair();
        Check(!s.Groups.Contains("letters"),"post-migration opt-out");
        s.Presets["Test local"]=Finish.Themes[1];
        s.Links[Settings.Character(123)]="Test local";
        using var f=new Feature(s,()=>{});
        string original=f.Control("capture");
        Check(s.ReadableText && !s.StrongText && s.Style(s.Base,false).ReadableText,"contrast migration");
        Check(f.Control("""set:{"ReadableText":false,"StrongText":true}""")!="" && !s.ReadableText && s.StrongText,
            "Hub contrast preferences");
        var old=System.Text.Json.Nodes.JsonNode.Parse(original)!.AsObject();
        old.Remove("ReadableText"); old.Remove("StrongText");
        Check(f.Control("restore:"+old.ToJsonString())!="" && !s.ReadableText && s.StrongText,"older profile preserves preferences");
        Check(f.Control("restore:"+original)!="" && s.ReadableText && !s.StrongText,"contrast restore");
        Check(f.Control("""set:{"StrongText":2}""")=="" && !s.StrongText,"invalid contrast type");
        Check(!original.Contains("Test local") && !original.Contains("Enabled\"") && !original.Contains("Approved") &&
            !original.Contains("character/") && !original.Contains("Links"),"portable capture boundaries");
        Check(f.Control("set:{\"Automatic\":false,\"Mode\":2,\"Finish\":{\"Tint\":1234,\"Speed\":300}}")!="" &&
            !s.Automatic && s.Mode==2 && s.Base.Tint==1234 && s.Base.Speed==300,"atomic partial patch");
        string valid=f.Control("capture");
        foreach(string invalid in new[]{"{\"Enabled\":true}","{\"Mode\":3}","{\"PreLogin\":true,\"Mode\":-1}",
            "{\"Finish\":{\"Tint\":16777216}}","{\"Groups\":[\"no-such-group\"]}","{\"Groups\":null}",
            "{\"Automatic\":1}","{\"Finish\":{\"Speed\":24}}","{\"Mode\":1,\"Mode\":2}","{\"Interval\":0}",
            "{\"Finish\":{\"Theme\":\"invalid\"}}","{\"Mode\":2,\"ReportUnsupported\":null}","{}","null","{","[]"})
            Check(f.Control("set:"+invalid)=="" && f.Control("capture")==valid,"malformed option");
        Check(f.Control("restore:"+original)!="" && f.Control("capture")==original && !s.Enabled,"safe restore");
        Check(f.Control("restore:{\"Groups\":[]}")=="" && f.Control("export:../../test")=="" &&
            f.Control("approve:FutureWindow")=="" && f.Control("exclude:../escape")=="","reject bad controls");
        Check(f.Control("restorewindow:Character")!="" && s.Excluded.Contains("Character") &&
            f.Control("include:Character")!="" && !s.Excluded.Any(),"restore and re-enable");
        foreach(string rule in Recognition.Rules)
            Check(f.Control("block:"+rule)!="" && !s.Allows(rule,false) && f.Control("allow:"+rule)!="" &&
                s.Allows(rule,false),"rule round trip");
        f.SelectCharacter(123);
        Check(JsonDocument.Parse(f.Control("capture")).RootElement.GetProperty("Finish").GetProperty("Theme").GetString()=="Obsidian","character");
        f.Control("set:{\"PreLogin\":true,\"CharacterAppearance\":false}");
        f.SelectCharacter(123);
        Check(f.Control("capture").Contains("Liquid Crystal"),"global override");
        f.Control("set:{\"CharacterAppearance\":true,\"RestoreGlobal\":false}");
        f.SelectCharacter(123); f.SelectCharacter(0);
        Check(f.Control("capture").Contains("Obsidian"),"logout retains last selection");
        f.Control("set:{\"RestoreGlobal\":true}");
        f.SelectCharacter(123); f.SelectCharacter(0);
        Check(f.Control("capture").Contains("Liquid Crystal"),"logout restores global");
        f.Control("set:{\"RememberLast\":true,\"GlobalBeforeLogin\":false}");
        s.LastFinish=Finish.Themes[4];
        Check(f.Control("capture").Contains("Eclipse"),"last appearance at login");
        f.SelectCharacter(123);
        Check(f.Control("unlink")!="" && !s.Links.Any() && f.Control("link:Test local")!="" && s.Links.Count==1,"link");
        foreach(string kind in new[]{"all","missing","new","conflicts","changes","performance","review","auto","contrast"})
        {
            var r=f.Control("report:"+kind);
            Check(r.Length is >10 and <=60000 && !r.Contains("Test local") && !r.Contains("character/"),"report privacy");
        }
        Check(f.Control("emergencyauto")!="" && !s.Automatic && s.Groups.Contains("frames"),"stop only automatic path");
        f.Command("hud"); Check(s.Page==3,"shared HUD editor routing");
        f.Command("coverage"); Check(s.Page==13,"coverage routing");
        f.Command("contrast"); Check(s.Page==13 && f.Control("contrast")!="","contrast report and Hub routing");
        f.Command("auto"); Check(s.Page==14,"automatic routing");
        Console.WriteLine($"Prism Control.v1 · {checks} checks passed");
    }
}
