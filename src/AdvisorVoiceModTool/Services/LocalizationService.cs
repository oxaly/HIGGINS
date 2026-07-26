using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using AdvisorVoiceModTool.Models;

namespace AdvisorVoiceModTool.Services;

public sealed class CatalogLocalization
{
    public Dictionary<int,string> Categories { get; set; } = [];
    public Dictionary<int,TrackText> Tracks { get; set; } = [];
}

public sealed class TrackText
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class UiLocalizationFile
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public Dictionary<string,string> Strings { get; set; } = [];
}
public sealed record UiLanguageInfo(string Id,string DisplayName)
{
    public string MenuLabel=>$"{DisplayName} ({(string.Equals(Id,"ja",StringComparison.OrdinalIgnoreCase)?"jp":Id)})";
}

public static class LocalizationService
{
    static readonly Dictionary<string,Dictionary<string,string>> Ui = new(StringComparer.OrdinalIgnoreCase);
    static readonly List<UiLanguageInfo> Languages = [];
    static LocalizationService()=>LoadUiLocalizations();

    public static string CurrentLanguage { get; private set; } = "ja";
    public static IReadOnlyList<UiLanguageInfo> AvailableLanguages => Languages;
    public static event EventHandler? LanguageChanged;
    static string SettingsFile => PortablePaths.LanguageSettingsFile;

    public static void Initialize()
    {
        LoadUiLocalizations();
        try { if(File.Exists(SettingsFile))CurrentLanguage=Normalize(File.ReadAllText(SettingsFile).Trim()); }
        catch(Exception ex) { LogService.Error(ex); }
        ApplyResources();
    }

    public static void SelectLanguage(string language,bool persist=true)
    {
        CurrentLanguage=Normalize(language);
        ApplyResources();
        if(persist)try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);File.WriteAllText(SettingsFile,CurrentLanguage); }
        catch(Exception ex) { LogService.Error(ex); }
        LanguageChanged?.Invoke(null,EventArgs.Empty);
    }

    public static string Text(string key)
    {
        if(Ui.TryGetValue(CurrentLanguage,out var current)&&current.TryGetValue(key,out var value))return value;
        return Ui.TryGetValue("en",out var english)&&english.TryGetValue(key,out value)?value:key;
    }
    public static string Format(string key,params object[] args) => string.Format(CultureInfo.CurrentCulture,Text(key),args);
    public static IReadOnlyList<string> MissingTranslationKeys() => Ui.Values.SelectMany(x=>x.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Where(key=>Ui.Any(language=>!language.Value.ContainsKey(key))).OrderBy(x=>x).ToList();

    public static CatalogLocalization LoadCatalogLocalization(string language) => LoadCatalogLocalization(null,language);

    public static CatalogLocalization LoadCatalogLocalization(string? catalogPath,string language)
    {
        var path=ResolveCatalogLocalizationPath(catalogPath,language)
            ??ResolveCatalogLocalizationPath(catalogPath,"en")
            ??throw new FileNotFoundException(Format("TrackLocalizationMissing",catalogPath??""));
        return JsonSerializer.Deserialize<CatalogLocalization>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??new();
    }

    public static string? ResolveCatalogLocalizationPath(string? catalogPath,string language)
    {
        var folder=LanguageFolder(language);
        var candidates=new List<string>();
        if(!string.IsNullOrWhiteSpace(catalogPath))
        {
            var directory=Path.GetDirectoryName(Path.GetFullPath(catalogPath))!;
            candidates.Add(Path.Combine(directory,"Localisation",folder,"tracks.json"));
        }
        candidates.Add(Path.Combine(AppContext.BaseDirectory,"Localisation",folder,"tracks.json"));
        return candidates.FirstOrDefault(File.Exists);
    }

    static void LoadUiLocalizations()
    {
        Ui.Clear();Languages.Clear();
        var directory=Path.Combine(AppContext.BaseDirectory,"Localisation");
        foreach(var path in Directory.Exists(directory)?Directory.GetFiles(directory,"ui.json",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase):Enumerable.Empty<string>())
        {
            try
            {
                var file=JsonSerializer.Deserialize<UiLocalizationFile>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true});
                if(file is null||string.IsNullOrWhiteSpace(file.Id)||string.IsNullOrWhiteSpace(file.DisplayName)||file.Strings.Count==0)continue;
                Ui[file.Id]=new(file.Strings,StringComparer.OrdinalIgnoreCase);
                Languages.RemoveAll(x=>string.Equals(x.Id,file.Id,StringComparison.OrdinalIgnoreCase));
                Languages.Add(new(file.Id,file.DisplayName));
            }
            catch(Exception ex){LogService.Error(new InvalidDataException($"Invalid UI localization file: {path}",ex));}
        }
        if(!Ui.ContainsKey("en"))throw new InvalidDataException("Localisation/en/ui.json is required.");
        Languages.Sort((a,b)=>StringComparer.OrdinalIgnoreCase.Compare(a.Id,b.Id));
    }
    static string Normalize(string language)
    {
        if(string.Equals(language,"english",StringComparison.OrdinalIgnoreCase))language="en";
        if(string.Equals(language,"japanese",StringComparison.OrdinalIgnoreCase))language="ja";
        if(Ui.ContainsKey(language))return Ui.Keys.First(x=>string.Equals(x,language,StringComparison.OrdinalIgnoreCase));
        var prefix=language.Split('-', '_')[0];
        return Ui.Keys.FirstOrDefault(x=>string.Equals(x,prefix,StringComparison.OrdinalIgnoreCase))??"en";
    }
    public static string LanguageFolder(string language)=>Normalize(language)=="ja"?"jp":Normalize(language);
    static void ApplyResources()
    {
        if(Application.Current is not{} app)return;
        foreach(var key in Ui["en"].Keys)app.Resources["L_"+key]=Text(key);
    }
}

