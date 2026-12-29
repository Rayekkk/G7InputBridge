using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using G7Bridge.Core;

namespace G7Bridge.Windows;

// Checks the fork's latest GitHub release, downloads its installer, verifies the
// published SHA-256 and starts it. Only api.github.com and GitHub's release download
// hosts are contacted; no user data is sent (a generic User-Agent, as GitHub requires).
internal static class Updater
{
    private static readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=true}){Timeout=TimeSpan.FromSeconds(30)};
    static Updater()
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd("G7InputBridge-Updater");
    }
    internal static Version Current=>UpdateCheck.Normalize(typeof(Updater).Assembly.GetName().Version??new Version(0,0,0));

    // --render-ui only: the next minor version, so a screenshot never offers the version it shows.
    internal static ReleaseInfo PreviewRelease=>new(new(Current.Major,Current.Minor+1,0),"","",UpdateCheck.ReleasesPage,null,UpdateCheck.ReleasesPage,"");

    // null: no published release yet.
    internal static async Task<ReleaseInfo?> LatestAsync(CancellationToken cancel)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,UpdateCheck.LatestReleaseApi);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response=await http.SendAsync(request,cancel);
        if(response.StatusCode==HttpStatusCode.NotFound)return null;
        response.EnsureSuccessStatusCode();
        return UpdateCheck.Parse(await response.Content.ReadAsStringAsync(cancel));
    }

    internal static async Task<string> DownloadAsync(ReleaseInfo release,IProgress<double>? progress,CancellationToken cancel)
    {
        if(release.ChecksumsUrl is null)throw new InvalidDataException("The release has no SHA256SUMS.txt; the installer was not downloaded.");
        string sums=await http.GetStringAsync(release.ChecksumsUrl,cancel);
        string expected=UpdateCheck.ExpectedHash(sums,release.InstallerName)??throw new InvalidDataException("SHA256SUMS.txt does not list "+release.InstallerName+".");
        string folder=Path.Combine(Path.GetTempPath(),"G7InputBridge-update");
        Directory.CreateDirectory(folder);
        string target=Path.Combine(folder,release.InstallerName),partial=target+".part";
        using(var response=await http.GetAsync(release.InstallerUrl,HttpCompletionOption.ResponseHeadersRead,cancel)) {
            response.EnsureSuccessStatusCode();
            long? total=response.Content.Headers.ContentLength;
            await using var input=await response.Content.ReadAsStreamAsync(cancel);
            await using var output=File.Create(partial);
            var buffer=new byte[81920];long done=0;int read;
            using var idle=CancellationTokenSource.CreateLinkedTokenSource(cancel);
            async Task<int> Next()
            {
                idle.CancelAfter(TimeSpan.FromSeconds(60));
                try {return await input.ReadAsync(buffer,idle.Token);}
                catch(OperationCanceledException) when(!cancel.IsCancellationRequested) {throw new IOException("No data received for 60 seconds.");}
            }
            while((read=await Next())>0) {
                await output.WriteAsync(buffer.AsMemory(0,read),cancel);done+=read;
                if(total>0)progress?.Report((double)done/total.Value);
            }
        }
        string actual;
        await using(var file=File.OpenRead(partial))actual=Convert.ToHexString(await SHA256.HashDataAsync(file,cancel)).ToLowerInvariant();
        if(actual!=expected){File.Delete(partial);throw new InvalidDataException("The downloaded installer does not match SHA256SUMS.txt and was deleted.");}
        File.Move(partial,target,true);
        return target;
    }

    internal static void StartInstaller(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
}

// Per-user app preferences next to the other UI settings.
internal sealed class AppPreferences
{
    public bool CheckAtStart {get;set;}=true;
    public DateTimeOffset LastCheck {get;set;}
    // Off by default: the window stays open after the controller connects.
    public bool HideWhenReady {get;set;}
    public bool MinimizeToTray {get;set;}=true;
    // "" follows the Windows display language; otherwise en, pl or nl.
    public string Language {get;set;}="";
    private static string FilePath=>Path.Combine(SettingsStore.DirectoryPath,"preferences.json");
    internal static AppPreferences Load()
    {
        try {return File.Exists(FilePath)?JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(FilePath))??new():new();}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException) {return new();}
    }
    // Always change the stored state, never a copy loaded before a wait: that would undo what the user set meanwhile.
    internal static void Update(Action<AppPreferences> change){var p=Load();change(p);p.Save();}
    private void Save()
    {
        try {Directory.CreateDirectory(SettingsStore.DirectoryPath);File.WriteAllText(FilePath,JsonSerializer.Serialize(this));}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
    }
}
