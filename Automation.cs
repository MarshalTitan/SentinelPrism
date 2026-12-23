namespace SentinelPrism;

public sealed partial class Settings
{
    public bool PreLogin { get; set; } = false;
    public bool GlobalBeforeLogin { get; set; } = true;
    public bool CharacterAppearance { get; set; } = true;
    public bool RememberLast { get; set; } = false;
    public bool RestoreGlobal { get; set; } = true;
    public bool BackgroundEconomy { get; set; } = true;
    public bool Preload { get; set; } = true;
    public bool Discovery { get; set; } = true;
    public bool Automatic { get; set; } = true;
    public bool NewWindows { get; set; } = true;
    public bool Controls { get; set; } = true;
    public bool Textures { get; set; } = true;
    public bool Variations { get; set; } = true;
    public bool Partial { get; set; } = true;
    public bool AfterUpdate { get; set; } = false;
    public bool Remember { get; set; } = true;
    public bool Notify { get; set; } = false;
    public bool ReportUnsupported { get; set; } = true;
    public int Mode { get; set; } = 1;
    public Finish? LastFinish { get; set; }
    public int FamilyRevision { get; set; }
    public string ReviewBuild { get; set; } = "";
    public string[] Excluded { get; set; } = [];
    public string[] DisabledRules { get; set; } = [];
    public string[] ApprovedWindows { get; set; } = [];

    internal void RepairAutomation()
    {
        if (FamilyRevision < 1)
        {
            if (Groups?.Contains("frames") == true) Groups.UnionWith(["workshop", "letters", "auxiliary"]);
            if (Groups?.Contains("configuration") == true) Groups.Add("layout");
            FamilyRevision = 1;
        }
        if (Mode is < 0 or > 2) Mode = 2;
        if (!RememberLast || LastFinish?.Valid != true) LastFinish = null;
        Excluded = (Excluded ?? []).Where(Recognition.Safe).Distinct().Take(512).ToArray();
        ApprovedWindows = (ApprovedWindows ?? []).Where(Recognition.Safe).Distinct().Take(512).ToArray();
        DisabledRules = (DisabledRules ?? []).Intersect(Recognition.Rules).ToArray();
    }

    internal void Review(string build)
    {
        if (ReviewBuild == build) return;
        ReviewBuild = build;
        ApprovedWindows = [];
    }

    internal bool Allows(string id, bool variant) =>
        Automatic && (!variant || Mode != 0 && Variations) && !DisabledRules.Contains(id) &&
        (id is "frame" or "panel" or "separator" ? Textures : Controls);
}
