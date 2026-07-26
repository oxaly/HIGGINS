using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace AdvisorVoiceModTool.Services;

public sealed record ThemeOption(string Id,string Name,string AccentHex)
{
    public Brush PreviewBrush { get; } = CreateBrush(AccentHex);
    static Brush CreateBrush(string value){var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));brush.Freeze();return brush;}
}

public static class ThemeService
{
    public static IReadOnlyList<ThemeOption> Themes { get; } =
    [
        new("blue","ブルー","#4F8FB8"), new("sky","スカイ","#4298C4"), new("cyan","シアン","#2B9DAA"), new("teal","ティール","#378F7B"),
        new("mint","ミント","#5B9F88"), new("green","グリーン","#5E9560"), new("olive","オリーブ","#87944F"), new("amber","アンバー","#B08A3E"),
        new("orange","オレンジ","#B57343"), new("coral","コーラル","#B8645A"), new("rose","ローズ","#B65E75"), new("pink","ピンク","#A9608C"),
        new("purple","パープル","#8065A8"), new("violet","バイオレット","#6E6DB2"), new("indigo","インディゴ","#586FA8"), new("slate","スレート","#607D8B")
    ];
    public static string CurrentThemeId { get; private set; } = "blue";
    public static bool IsDarkMode { get; private set; }
    static string SettingsFile => PortablePaths.ThemeSettingsFile;

    public static void Initialize()
    {
        var id="blue";var dark=false;
        try { if(File.Exists(SettingsFile)){var settings=JsonSerializer.Deserialize<ThemeSettings>(File.ReadAllText(SettingsFile));id=settings?.ThemeColorId??settings?.ThemeId??id;dark=settings?.IsDarkMode??string.Equals(settings?.ThemeId,"dark",StringComparison.OrdinalIgnoreCase);if(id=="dark")id="blue";} } catch(Exception ex) { LogService.Error(ex); }
        Apply(id,dark,false);
    }
    public static void SelectColor(string id)=>Apply(id,IsDarkMode);
    public static void SelectMode(bool dark)=>Apply(CurrentThemeId,dark);
    public static void Apply(string id,bool dark,bool persist=true)
    {
        var theme=Themes.FirstOrDefault(x=>x.Id==id)??Themes[0];CurrentThemeId=theme.Id;IsDarkMode=dark;
        if(Application.Current is{} app)foreach(var pair in CreatePalette(theme,dark))app.Resources[pair.Key]=pair.Value;
        if(!persist)return;
        try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);File.WriteAllText(SettingsFile,JsonSerializer.Serialize(new ThemeSettings{ThemeColorId=theme.Id,IsDarkMode=dark})); } catch(Exception ex) { LogService.Error(ex); }
    }
    public static IReadOnlyDictionary<string,Brush> CreatePalette(ThemeOption theme,bool dark)
    {
        var accent=(Color)ColorConverter.ConvertFromString(theme.AccentHex);
        Color Mix(Color a,Color b,double bAmount)=>Color.FromRgb((byte)Math.Round(a.R*(1-bAmount)+b.R*bAmount),(byte)Math.Round(a.G*(1-bAmount)+b.G*bAmount),(byte)Math.Round(a.B*(1-bAmount)+b.B*bAmount));
        SolidColorBrush B(Color color){var brush=new SolidColorBrush(color);brush.Freeze();return brush;}
        if(dark)return new Dictionary<string,Brush>{{"AppBackgroundBrush",B(Color.FromRgb(22,27,31))},{"SurfaceBrush",B(Color.FromRgb(31,38,44))},{"SubtleSurfaceBrush",B(Color.FromRgb(39,48,56))},{"DisabledSurfaceBrush",B(Mix(Mix(Color.FromRgb(39,48,56),accent,.12),Color.FromRgb(105,110,115),.38))},{"HoverBrush",B(Mix(Color.FromRgb(39,48,56),accent,.22))},{"SelectedBrush",B(Mix(Color.FromRgb(39,48,56),accent,.42))},{"BorderBrush",B(Color.FromRgb(59,72,82))},{"TextBrush",B(Color.FromRgb(237,243,247))},{"MutedTextBrush",B(Color.FromRgb(169,183,194))},{"AccentBrush",B(accent)}};
        var white=Colors.White;
        return new Dictionary<string,Brush>{{"AppBackgroundBrush",B(Mix(accent,white,.92))},{"SurfaceBrush",B(Mix(accent,white,.975))},{"SubtleSurfaceBrush",B(Mix(accent,white,.93))},{"DisabledSurfaceBrush",B(Mix(Mix(accent,white,.91),Color.FromRgb(174,180,185),.42))},{"HoverBrush",B(Mix(accent,white,.84))},{"SelectedBrush",B(Mix(accent,white,.72))},{"BorderBrush",B(Mix(accent,white,.78))},{"TextBrush",B(Color.FromRgb(38,50,60))},{"MutedTextBrush",B(Color.FromRgb(85,99,110))},{"AccentBrush",B(accent)}};
    }
    sealed class ThemeSettings { public string? ThemeColorId { get; set; } public bool? IsDarkMode { get; set; } public string? ThemeId { get; set; } }
}
