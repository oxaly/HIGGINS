using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AdvisorVoiceModTool.Models;
using CsvHelper;
using CsvHelper.Configuration;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Scriban;

namespace AdvisorVoiceModTool.Services;
public static class PortablePaths
{
    public static string DataDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "UserData");
    public static string LogDirectory { get; } = Path.Combine(DataDirectory, "Logs");
    public static string LanguageSettingsFile { get; } = Path.Combine(DataDirectory, "language.txt");
    public static string ThemeSettingsFile { get; } = Path.Combine(DataDirectory, "settings.json");
    public static string UntitledDirectory { get; } = Path.Combine(DataDirectory, "Untitled");
}
public static class LogService
{
    static string? file; public static string LogDirectory => PortablePaths.LogDirectory;
    public static void Initialize() { Directory.CreateDirectory(LogDirectory); file = Path.Combine(LogDirectory, $"app-{DateTime.Now:yyyyMMdd}.log"); Info("Application started"); }
    public static void Info(string message) => Write("INFO", message); public static void Error(Exception ex) => Write("ERROR", ex.ToString());
    static void Write(string level, string message) { try { File.AppendAllText(file ?? Path.Combine(LogDirectory, "app.log"), $"{DateTime.Now:O} [{level}] {message}{Environment.NewLine}", Encoding.UTF8); } catch { } }
}
public sealed class ProjectService
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public async Task<(AdvisorProject Project,string ProjectFile)> CreateNewAsync(string projectDirectory,string projectName,string bundledCatalogPath)
    {
        if(!File.Exists(bundledCatalogPath)) throw new FileNotFoundException(LocalizationService.Text("BundledCatalogMissing"),bundledCatalogPath);
        Directory.CreateDirectory(projectDirectory);
        Directory.CreateDirectory(Path.Combine(projectDirectory,"source_audio"));
        Directory.CreateDirectory(Path.Combine(projectDirectory,"source_image"));
        Directory.CreateDirectory(Path.Combine(projectDirectory,"project_cache"));
        var projectFile=Path.Combine(projectDirectory,projectName+".advisorproject");
        if(File.Exists(projectFile)) throw new IOException(LocalizationService.Format("ProjectAlreadyExists",projectFile));
        var catalogFile=UniqueFile(Path.Combine(projectDirectory,"tracks.csv"));
        File.Copy(bundledCatalogPath,catalogFile,false);
        var categoryFile=TrackCsvService.ResolveCategoryCatalogPath(bundledCatalogPath);
        if(categoryFile is not null)File.Copy(categoryFile,Path.Combine(projectDirectory,"categories.json"),true);
        foreach(var language in new[]{"ja","en"}){var localizationSource=LocalizationService.ResolveCatalogLocalizationPath(bundledCatalogPath,language);if(localizationSource is not null){var localizationDirectory=Path.Combine(projectDirectory,"Localisation",LocalizationService.LanguageFolder(language));Directory.CreateDirectory(localizationDirectory);File.Copy(localizationSource,Path.Combine(localizationDirectory,"tracks.json"),true);}}
        var project=new AdvisorProject{ProjectName=projectName,ModDisplayName=projectName,TrackCatalogPath=Path.GetRelativePath(projectDirectory,catalogFile).Replace('\\','/'),OutputPath=projectDirectory};
        try { await SaveAsync(projectFile,project); }
        catch { if(File.Exists(catalogFile))File.Delete(catalogFile); throw; }
        return (project,projectFile);
    }
    static string UniqueFile(string desired){if(!File.Exists(desired))return desired;var dir=Path.GetDirectoryName(desired)!;var stem=Path.GetFileNameWithoutExtension(desired);var ext=Path.GetExtension(desired);for(var i=1;;i++){var candidate=Path.Combine(dir,$"{stem}_{i:000}{ext}");if(!File.Exists(candidate))return candidate;}}
    public async Task SaveAsync(string projectFile, AdvisorProject project) { Directory.CreateDirectory(Path.GetDirectoryName(projectFile)!); await File.WriteAllTextAsync(projectFile, JsonSerializer.Serialize(project, Options), new UTF8Encoding(false)); }
    public async Task<AdvisorProject> LoadAsync(string file) { try { return JsonSerializer.Deserialize<AdvisorProject>(await File.ReadAllTextAsync(file, Encoding.UTF8), Options) ?? throw new InvalidDataException(LocalizationService.Text("ProjectEmpty")); } catch (JsonException ex) { throw new InvalidDataException(LocalizationService.Format("ProjectJsonCorrupt",ex.LineNumber??0,ex.BytePositionInLine??0), ex); } }
    public static string Resolve(string projectFile, string path) => Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Path.GetDirectoryName(projectFile)!, path));
    public static string Relative(string projectFile, string path) => Path.GetRelativePath(Path.GetDirectoryName(projectFile)!, path).Replace('\\', '/');
}
public sealed class TrackCsvService
{
    static readonly string[] RequiredHeaders = ["category_key","track_id","track_key","asset_name","output_filename_base","required","max_variants"];
    public IReadOnlyList<TrackDefinition> Load(string path,string? language=null)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true, BadDataFound = a => throw new InvalidDataException(LocalizationService.Format("CsvBadData",a.Context?.Parser?.Row??0)), MissingFieldFound = null, HeaderValidated = null, TrimOptions = TrimOptions.Trim };
        using var reader = new StreamReader(path, Encoding.UTF8, true); using var csv = new CsvReader(reader, config);
        try { if (!csv.Read() || !csv.ReadHeader()) throw new InvalidDataException(LocalizationService.Text("CsvNoHeader")); var header=csv.HeaderRecord??[];var missing = RequiredHeaders.Except(header, StringComparer.OrdinalIgnoreCase).ToArray(); if (missing.Length > 0) throw new InvalidDataException(LocalizationService.Format("CsvMissingColumns",string.Join(", ",missing)));
            var text=LocalizationService.LoadCatalogLocalization(path,language??LocalizationService.CurrentLanguage);
            var english=LocalizationService.LoadCatalogLocalization(path,"en");
            var categoryPath=ResolveCategoryCatalogPath(path)??throw new FileNotFoundException(LocalizationService.Format("CategoryCatalogMissing",path));
            var categoryCatalog=JsonSerializer.Deserialize<TrackCategoryCatalog>(File.ReadAllText(categoryPath),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??new();
            var categories=categoryCatalog.Categories.ToDictionary(x=>x.Key);
            var list = new List<TrackDefinition>(); while (csv.Read()) { var row=csv.Context?.Parser?.Row ?? 0; try {
                var categoryKey=csv.GetField<int>("category_key");var trackKey=csv.GetField<int>("track_key");
                if(!categories.TryGetValue(categoryKey,out var category))throw new InvalidDataException(LocalizationService.Format("CategoryKeyMissing",categoryKey));
                text.Categories.TryGetValue(categoryKey,out var categoryName);text.Tracks.TryGetValue(trackKey,out var trackText);english.Tracks.TryGetValue(trackKey,out var englishText);
                var trackOrder=header.Contains("track_order",StringComparer.OrdinalIgnoreCase)&&int.TryParse(csv.GetField("track_order"),out var order)?order:0;
                list.Add(new() { CategoryId=category.Id, CategoryKey=categoryKey, CategoryName=categoryName??category.Id, CategoryOrder=category.Order, TrackId=csv.GetField("track_id")!, TrackKey=trackKey, TrackOrder=trackOrder, Title=trackText?.Title??csv.GetField("track_id")!, EnglishTitle=englishText?.Title??csv.GetField("track_id")!, Description=trackText?.Description??"", AssetName=csv.GetField("asset_name")!, OutputFilenameBase=csv.GetField("output_filename_base")!, Required=csv.GetField<bool>("required"), MaxVariants=csv.GetField<int>("max_variants") });
            } catch(Exception ex) { throw new InvalidDataException(LocalizationService.Format("CsvRowError",row,ex.Message), ex); } }
            var duplicate=list.GroupBy(x=>x.TrackId,StringComparer.Ordinal).FirstOrDefault(g=>g.Count()>1); if(duplicate!=null) throw new InvalidDataException(LocalizationService.Format("DuplicateTrackId",duplicate.Key)); var invalid=list.FirstOrDefault(x=>x.MaxVariants<1); if(invalid!=null) throw new InvalidDataException(LocalizationService.Format("MaxVariantsInvalid",invalid.TrackId)); return list.OrderBy(x=>x.CategoryOrder).ThenBy(x=>x.TrackOrder).ThenBy(x=>x.EnglishTitle,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.TrackId,StringComparer.OrdinalIgnoreCase).ToList();
        } catch (HeaderValidationException ex) { throw new InvalidDataException(LocalizationService.Text("CsvHeaderFailed"), ex); }
    }
    public static string? ResolveCategoryCatalogPath(string catalogPath)
    {
        var directory=Path.GetDirectoryName(Path.GetFullPath(catalogPath))!;
        return new[]{Path.Combine(directory,"categories.json"),Path.Combine(AppContext.BaseDirectory,"Catalogs","categories.json")}.FirstOrDefault(File.Exists);
    }
}
public sealed class AudioMetadataService { public AudioMetadata Read(string path) { var fi=new FileInfo(path); if(!fi.Exists) throw new FileNotFoundException(LocalizationService.Text("WavMissing"),path); if(fi.Length==0) throw new InvalidDataException(LocalizationService.Text("WavEmpty")); try { using var r=new WaveFileReader(path); return new(){Duration=r.TotalTime,SampleRate=r.WaveFormat.SampleRate,BitsPerSample=r.WaveFormat.BitsPerSample,Channels=r.WaveFormat.Channels,Encoding=r.WaveFormat.Encoding.ToString()}; } catch(Exception ex){throw new InvalidDataException(LocalizationService.Text("WavParseFailed"),ex);} } }
public sealed class AudioImportService
{
    readonly AudioMetadataService metadata=new();
    public AudioVariant Import(string projectFile,string input)
    {
        var extension=Path.GetExtension(input).ToLowerInvariant();
        if(extension is not (".wav" or ".mp3"))throw new InvalidDataException(LocalizationService.Text("WavOnly"));
        var sourceFile=new FileInfo(input);
        if(!sourceFile.Exists)throw new FileNotFoundException(LocalizationService.Text("AudioSourceMissing"),input);
        if(sourceFile.Length==0)throw new InvalidDataException(LocalizationService.Text("AudioSourceEmpty"));
        var dir=Path.Combine(Path.GetDirectoryName(projectFile)!,"source_audio");Directory.CreateDirectory(dir);
        var stem=Regex.Replace(Path.GetFileNameWithoutExtension(input),"[^a-zA-Z0-9_-]","_");if(string.IsNullOrWhiteSpace(stem))stem="audio";
        var dest=Path.Combine(dir,stem+".wav");for(var i=1;File.Exists(dest);i++)dest=Path.Combine(dir,$"{stem}_{i:000}.wav");
        try
        {
            using var source=new AudioFileReader(input);
            ISampleProvider converted=source.WaveFormat.Channels==1?source:new MonoDownmixSampleProvider(source);
            if(converted.WaveFormat.SampleRate!=AudioRecommendations.SampleRate)converted=new WdlResamplingSampleProvider(converted,AudioRecommendations.SampleRate);
            WaveFileWriter.CreateWaveFile16(dest,converted);
            var meta=metadata.Read(dest);
            return new(){SourcePath=ProjectService.Relative(projectFile,dest),OriginalFileName=Path.GetFileName(input),Metadata=meta};
        }
        catch(Exception ex)
        {
            if(File.Exists(dest))File.Delete(dest);
            if(ex is InvalidDataException)throw;
            throw new InvalidDataException(LocalizationService.Format("AudioConversionFailed",Path.GetFileName(input),ex.Message),ex);
        }
    }
    sealed class MonoDownmixSampleProvider(ISampleProvider source):ISampleProvider
    {
        readonly int channels=source.WaveFormat.Channels;
        float[] sourceBuffer=[];
        public WaveFormat WaveFormat { get; }=WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate,1);
        public int Read(float[] buffer,int offset,int count)
        {
            var required=count*channels;if(sourceBuffer.Length<required)sourceBuffer=new float[required];
            var samplesRead=source.Read(sourceBuffer,0,required);var frames=samplesRead/channels;
            for(var frame=0;frame<frames;frame++){float sum=0;for(var channel=0;channel<channels;channel++)sum+=sourceBuffer[frame*channels+channel];buffer[offset+frame]=sum/channels;}
            return frames;
        }
    }
}
public sealed class AudioPreviewService : IDisposable { IWavePlayer? player; AudioFileReader? reader; public void Play(string path){Stop();reader=new(path);player=new WaveOutEvent();player.Init(reader);player.Play();} public void Stop(){player?.Stop();player?.Dispose();reader?.Dispose();player=null;reader=null;} public void Dispose()=>Stop(); }
public sealed class ValidationService
{
    static readonly Regex ModIdRegex=new("^[a-z0-9_]+$",RegexOptions.CultureInvariant);
    readonly AudioMetadataService metadata=new(); public static bool IsValidModId(string id)=>!string.IsNullOrWhiteSpace(id)&&ModIdRegex.IsMatch(id);
    public ValidationResult Validate(AdvisorProject p,string? projectFile,IReadOnlyList<TrackDefinition> tracks)
    { var r=new ValidationResult(); void E(string m,string? id=null)=>r.Issues.Add(new(){Severity=ValidationSeverity.Error,Message=m,TrackId=id}); void W(string m,string? id=null)=>r.Issues.Add(new(){Severity=ValidationSeverity.Warning,Message=m,TrackId=id});
      if(string.IsNullOrWhiteSpace(projectFile)) E(LocalizationService.Text("ProjectNotSaved")); if(!IsValidModId(p.ModId)) E(LocalizationService.Text("InvalidModId")); if(string.IsNullOrWhiteSpace(p.ModDisplayName)) E(LocalizationService.Text("EmptyModDisplayName"));
      if(string.IsNullOrWhiteSpace(p.ThumbnailSourcePath))E(LocalizationService.Text("ThumbnailNotSet"));else if(projectFile!=null){var thumbnail=ProjectService.Resolve(projectFile,p.ThumbnailSourcePath);if(!File.Exists(thumbnail))E(LocalizationService.Text("ThumbnailMissing"));else{if(!string.Equals(Path.GetExtension(thumbnail),".png",StringComparison.OrdinalIgnoreCase))E(LocalizationService.Text("ThumbnailPngOnly"));if(new FileInfo(thumbnail).Length>1024*1024)E(LocalizationService.Text("ThumbnailTooLarge"));}}if(string.IsNullOrWhiteSpace(p.IconSourcePath))E(LocalizationService.Text("IconNotSet"));else if(projectFile!=null&&!File.Exists(ProjectService.Resolve(projectFile,p.IconSourcePath)))E(LocalizationService.Text("IconMissing"));
      var templateService=new TemplateService();foreach(var name in new[]{"advisor.asset.sbn","advisor_voice_type.txt.sbn","localization.yml.sbn","descriptor.mod.sbn","launcher.mod.sbn"})if(!templateService.Exists(name))E(LocalizationService.Format("TemplateMissing",name));
      var known=tracks.Select(x=>x.TrackId).ToHashSet(); foreach(var stale in p.Assignments.Keys.Where(x=>!known.Contains(x))) W(LocalizationService.Format("StaleAssignment",stale),stale);
      var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var unassignedCount=0;foreach(var t in tracks){p.Assignments.TryGetValue(t.TrackId,out var a);a??=[];if(!t.IsExtended&&a.Count==0)unassignedCount++;var limit=VariantAssignmentSettings.MaximumFor(t);if(a.Count>limit)E(LocalizationService.Format("VariantLimitExceeded",t.Title,a.Count,limit),t.TrackId);for(int i=0;i<a.Count;i++){var n=$"{t.OutputFilenameBase}_{i+1:00}.wav";if(!names.Add(n))E(LocalizationService.Format("DuplicateOutputName",n),t.TrackId);if(projectFile!=null){var path=ProjectService.Resolve(projectFile,a[i].SourcePath);try{var m=metadata.Read(path);a[i].Metadata=m;if(m.SampleRate!=AudioRecommendations.SampleRate)W(LocalizationService.Format("SampleRateWarning",a[i].OriginalFileName),t.TrackId);if(m.BitsPerSample!=AudioRecommendations.BitsPerSample)W(LocalizationService.Format("BitDepthWarning",a[i].OriginalFileName),t.TrackId);if(m.Channels!=AudioRecommendations.Channels)W(LocalizationService.Format("ChannelWarning",a[i].OriginalFileName),t.TrackId);}catch(Exception ex){E($"{a[i].OriginalFileName}: {ex.Message}",t.TrackId);}}}}if(unassignedCount>0)W(LocalizationService.Format("RecommendedUnassigned",unassignedCount));
      return r; }
}

