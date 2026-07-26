using System.Text.Json.Serialization;
using System.ComponentModel;

namespace AdvisorVoiceModTool.Models;

public static class ApplicationInfo
{
    public const string ProductName = "HIGGINS";
    public const string Description = "Stellaris Advisor Voice Mod Builder";
    public const string Version = "1.0";
    public const string VersionName = "RAMA";
    public const string VersionDescription = "Roughly Assembles Modded Advisors";
    public const string Creator = "oxaly";
}
public sealed class AdvisorProject
{
    [JsonPropertyName("projectVersion")] public int ProjectVersion { get; set; } = 1;
    [JsonPropertyName("projectName")] public string ProjectName { get; set; } = "";
    [JsonPropertyName("modId")] public string ModId { get; set; } = "my_advisor";
    [JsonPropertyName("modDisplayName")] public string ModDisplayName { get; set; } = "My Advisor";
    [JsonPropertyName("modVersion")] public string ModVersion { get; set; } = "1.0.0";
    [JsonPropertyName("supportedGameVersion")] public string SupportedGameVersion { get; set; } = "4.*";
    [JsonPropertyName("trackCatalogPath")] public string TrackCatalogPath { get; set; } = "tracks.csv";
    [JsonPropertyName("thumbnailSourcePath")] public string? ThumbnailSourcePath { get; set; }
    [JsonPropertyName("iconSourcePath")] public string? IconSourcePath { get; set; }
    [JsonPropertyName("outputPath")] public string? OutputPath { get; set; }
    [JsonPropertyName("iconSettings")] public IconSettings IconSettings { get; set; } = new();
    [JsonPropertyName("localizations")] public Dictionary<string, LocalizationDefinition> Localizations { get; set; } = LanguageSettings.DefaultLocalizations();
    [JsonPropertyName("primaryLocalizationLanguage")] public string PrimaryLocalizationLanguage { get; set; } = "english";
    [JsonPropertyName("primaryLocalizationEnabled")] public bool PrimaryLocalizationEnabled { get; set; } = true;
    [JsonPropertyName("secondaryLocalizationLanguage")] public string SecondaryLocalizationLanguage { get; set; } = "all";
    [JsonPropertyName("secondaryLocalizationEnabled")] public bool SecondaryLocalizationEnabled { get; set; } = true;
    [JsonPropertyName("assignments")] public Dictionary<string, List<AudioVariant>> Assignments { get; set; } = [];
}
public sealed class LocalizationDefinition { [JsonPropertyName("enabled")] public bool Enabled { get; set; } [JsonPropertyName("displayName")] public string DisplayName { get; set; } = ""; }
public sealed class AudioVariant
{
    [JsonPropertyName("sourcePath")] public string SourcePath { get; set; } = "";
    [JsonPropertyName("originalFileName")] public string OriginalFileName { get; set; } = "";
    [JsonIgnore] public AudioMetadata? Metadata { get; set; }
}
public sealed class AudioMetadata
{
    public TimeSpan Duration { get; set; } public int SampleRate { get; set; } public int BitsPerSample { get; set; } public int Channels { get; set; } public string Encoding { get; set; } = "";
    public string DisplayEncoding => Encoding.ToUpperInvariant() switch { "PCM" => "PCM", "IEEEFLOAT" => "IEEE FLOAT", "ADPCM" => "ADPCM", "MPEGLAYER3" => "MP3", "DOLBYAC3SPDIF" => "DOLBY AC-3 S/PDIF", "EXTENSIBLE" => "EXTENSIBLE", var value => value };
    public string Summary => $"{SampleRate} Hz / {BitsPerSample} bit / {Channels} ch / {DisplayEncoding} / {Duration.TotalSeconds:0.###} {Services.LocalizationService.Text("SecondsUnit")}";
}
public sealed class TrackDefinition
{
    public string CategoryId { get; set; } = ""; public int CategoryKey { get; set; } public string CategoryName { get; set; } = ""; public int CategoryOrder { get; set; }
    public string TrackId { get; set; } = ""; public int TrackKey { get; set; } public int TrackOrder { get; set; } public string Title { get; set; } = ""; public string EnglishTitle { get; set; } = ""; public string Description { get; set; } = "";
    public string AssetName { get; set; } = ""; public string OutputFilenameBase { get; set; } = ""; public bool Required { get; set; }
    // Stellarisの公式assetで確認できる、このトラックへ割り当て可能な最大数。
    public int MaxVariants { get; set; }
    public bool IsExtended=>CategoryId.StartsWith("extended:",StringComparison.OrdinalIgnoreCase); public string TrackTypeLabel=>Services.LocalizationService.Text(IsExtended?"Extended":"Recommended");
}
public sealed class TrackCategoryCatalog { public List<TrackCategoryDefinition> Categories { get; set; } = []; }
public sealed class TrackCategoryDefinition { public int Key { get; set; } public string Id { get; set; } = ""; public int Order { get; set; } }
public sealed class ValidationIssue { public ValidationSeverity Severity { get; init; } public string SeverityLabel=>Services.LocalizationService.Text(Severity==ValidationSeverity.Error?"ValidationError":"ValidationWarning"); public string Message { get; init; } = ""; public string? TrackId { get; init; } }
public enum ValidationSeverity { Warning, Error }
public sealed class ValidationResult { public List<ValidationIssue> Issues { get; } = []; public bool HasErrors => Issues.Any(x => x.Severity == ValidationSeverity.Error); public int WarningCount => Issues.Count(x => x.Severity == ValidationSeverity.Warning); }
public enum SquareMode { Crop, Pad }
public sealed class IconSettings { public int Size { get; set; } = 64; public SquareMode SquareMode { get; set; } = SquareMode.Crop; public string PaddingColor { get; set; } = "#00000000"; public bool GenerateMipmaps { get; set; } = false; public string Compression { get; set; } = "DXT5"; }
public static class AudioRecommendations { public const int SampleRate = 44100; public const int BitsPerSample = 16; public const int Channels = 1; public const bool AllowNonPcm = true; }
public static class VariantAssignmentSettings
{
    public static int MaximumFor(TrackDefinition track) => track.MaxVariants;
    public static bool CanAdd(TrackDefinition track,int currentCount) => currentCount < MaximumFor(track);
}
public static class StellarisSoundSettings
{
    public const string Volume = "0.45";
    public const int MaxAudible = 1;
    public const string MaxAudibleBehaviour = "fail";
    public const string CategoryName = "Voice";
}
public sealed record LanguageInfo(string Id, string DisplayName, string EnglishName, string Folder, string OutputNameLabel)
{
    public string LocalizedLabel=>Services.LocalizationService.Text("OutputLanguage_"+Id);
    public override string ToString() => LocalizedLabel;
}
public sealed record OutputLanguageChoice(string Id,string Label){public override string ToString()=>Label;}
public sealed record OutputLocalization(LanguageInfo Language,string DisplayName);
public static class LanguageSettings
{
    public static readonly LanguageInfo AllLanguage = new("all","All Language","All Language","","All Language");
    public static readonly IReadOnlyList<LanguageInfo> Supported =
    [
        new("english", "English", "English", "english", "English name"),
        new("japanese", "日本語", "Japanese", "japanese", "日本語名"),
        new("braz_por", "Português (BR)", "Brazilian Portuguese", "braz_por", "Nome (PT-BR)"),
        new("french", "Français", "French", "french", "Nom français"),
        new("german", "Deutsch", "German", "german", "Deutscher Name"),
        new("korean", "한국어", "Korean", "korean", "한국어 이름"),
        new("polish", "Polski", "Polish", "polish", "Polska nazwa"),
        new("russian", "Русский", "Russian", "russian", "Русское имя"),
        new("simp_chinese", "简体中文", "Simplified Chinese", "simp_chinese", "简体中文名称"),
        new("spanish", "Español", "Spanish", "spanish", "Nombre en español")
    ];
    public static IReadOnlyList<OutputLocalization> OutputLocalizations(AdvisorProject project)
    {
        var output=new Dictionary<string,OutputLocalization>(StringComparer.OrdinalIgnoreCase);
        var slots=new[]{(project.PrimaryLocalizationLanguage,project.PrimaryLocalizationEnabled),(project.SecondaryLocalizationLanguage,project.SecondaryLocalizationEnabled)};
        foreach(var slot in slots.Where(x=>string.Equals(x.Item1,AllLanguage.Id,StringComparison.OrdinalIgnoreCase)))AddSlot(project,slot.Item1,slot.Item2,output,false);
        foreach(var slot in slots.Where(x=>!string.Equals(x.Item1,AllLanguage.Id,StringComparison.OrdinalIgnoreCase)))AddSlot(project,slot.Item1,slot.Item2,output,true);
        return Supported.Where(x=>output.ContainsKey(x.Id)).Select(x=>output[x.Id]).ToList();
    }
    static void AddSlot(AdvisorProject project,string selectedLanguage,bool enabled,Dictionary<string,OutputLocalization> output,bool overwrite)
    {
        if(!enabled)return;
        var languages=string.Equals(selectedLanguage,AllLanguage.Id,StringComparison.OrdinalIgnoreCase)?Supported:Supported.Where(x=>string.Equals(x.Id,selectedLanguage,StringComparison.OrdinalIgnoreCase));
        var configured=project.Localizations.GetValueOrDefault(selectedLanguage)?.DisplayName;
        var english=project.Localizations.GetValueOrDefault("english")?.DisplayName;
        var name=string.IsNullOrWhiteSpace(configured)?(string.IsNullOrWhiteSpace(english)?"My Advisor":english):configured;
        foreach(var language in languages)if(overwrite)output[language.Id]=new(language,name);else output.TryAdd(language.Id,new(language,name));
    }
    public static Dictionary<string, LocalizationDefinition> DefaultLocalizations() => new() { ["english"] = new() { Enabled = true, DisplayName = "" }, ["all"] = new() { Enabled = true, DisplayName = "" }, ["japanese"] = new() { Enabled = false, DisplayName = "" } };
}
public sealed class TemplateModel
{
    public string ModId { get; set; } = ""; public string ModDisplayName { get; set; } = ""; public string ModVersion { get; set; } = ""; public string SupportedGameVersion { get; set; } = ""; public string SupportedGameVersionWithPrefix => SupportedGameVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? SupportedGameVersion : "v" + SupportedGameVersion;
    public string VoiceTypeId => $"advisor_{ModId}"; public string SoundGroupId => $"advisor_{ModId}"; public string LocalizationKey => $"advisor_voice_{ModId}";
    public string SoundEffectVolume { get; set; } = StellarisSoundSettings.Volume; public int MaxAudible { get; set; } = StellarisSoundSettings.MaxAudible; public string MaxAudibleBehaviour { get; set; } = StellarisSoundSettings.MaxAudibleBehaviour; public string VoiceCategoryName { get; set; } = StellarisSoundSettings.CategoryName;
    public List<TemplateTrack> Tracks { get; set; } = [];
    public List<TemplateTrack> CompositeTracks => Tracks.Where(track => track.RequiresCustomSoundEffect).ToList();
}
public sealed class TemplateTrack
{
    public string TrackId { get; set; } = ""; public string AssetName { get; set; } = ""; public string CustomEffectName { get; set; } = ""; public List<TemplateAudioFile> Files { get; set; } = [];
    public string SoundEffectOverrideName => string.Equals(AssetName,"advisor_notification_alien_empire_communication",StringComparison.OrdinalIgnoreCase) ? AssetName+"_01" : AssetName;
    public int DirectOverrideLimit => string.Equals(AssetName,"advisor_sample_vo",StringComparison.OrdinalIgnoreCase) ? 3 : 1;
    public bool RequiresCustomSoundEffect => Files.Count > DirectOverrideLimit;
    public List<TemplateAudioFile> DirectOverrideFiles => Files.Take(DirectOverrideLimit).ToList();
    public List<TemplateAudioFile> AdditionalFiles => Files.Skip(DirectOverrideLimit).ToList();
}
public sealed class TemplateAudioFile { public string AssetName { get; set; } = ""; public string Path { get; set; } = ""; }
