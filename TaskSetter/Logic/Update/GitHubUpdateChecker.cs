using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace TaskSetter.Logic.Update;

/// <summary>
/// IUpdateChecker 구현. GitHub 저장소의 최신 릴리스 태그(v1.2.3. v.1.2.3처럼 점이 더 들어가도 읽는다)를 지금 버전(csproj의 Version)과 비교한다.
/// 초안(Draft)과 Pre-release는 GitHub가 최신 릴리스로 치지 않으므로 알리지 않는다.
/// </summary>
public class GitHubUpdateChecker : IUpdateChecker
{
    private const string DefaultApiUrl = "https://api.github.com/repos/WhiteAppleKo/TaskSetter/releases/latest";
    private const string DownloadPageUrl = "https://github.com/WhiteAppleKo/TaskSetter/releases/latest";

    /// <summary>이 시간 동안 한 바이트도 오지 않으면 끊긴 것으로 본다.</summary>
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    private readonly string _apiUrl;
    private readonly string? _downloadFolder;
    private SetupFile? _setup;

    /// <summary>릴리스에 첨부된 설치 파일. Sha256은 GitHub가 알려 주지 않으면 null.</summary>
    private record SetupFile(string Name, string Url, long Size, string? Sha256);

    public GitHubUpdateChecker()
        : this(DefaultApiUrl, Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0))
    {
    }

    /// <param name="apiUrl">최신 릴리스 정보를 주는 주소(테스트할 때 다른 주소를 쓴다).</param>
    /// <param name="currentVersion">비교할 지금 버전.</param>
    /// <param name="downloadFolder">설치 파일을 받을 폴더. null이면 유저의 다운로드 폴더.</param>
    public GitHubUpdateChecker(string apiUrl, Version currentVersion, string? downloadFolder = null)
    {
        _apiUrl = apiUrl;
        _downloadFolder = downloadFolder;
        CurrentVersion = Normalize(currentVersion);
    }

    public Version CurrentVersion { get; }

    public Version? NewVersion { get; private set; }

    public async Task<bool> CheckAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("TaskSetter"); // 없으면 GitHub가 거부한다.

            using var response = await http.GetAsync(_apiUrl);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                NewVersion = null; // 아직 릴리스가 없다.
                return true;
            }

            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.ValueKind != JsonValueKind.Object
                || !json.RootElement.TryGetProperty("tag_name", out var tag)
                || tag.ValueKind != JsonValueKind.String
                || !Version.TryParse(tag.GetString()!.TrimStart('v', 'V', '.', ' '), out var parsed))
                return false;

            var latest = Normalize(parsed);
            NewVersion = latest > CurrentVersion ? latest : null;
            _setup = NewVersion != null ? FindSetup(json.RootElement) : null;
            return true;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return false;
        }
    }

    public async Task<string?> DownloadAsync(IProgress<int> progress)
    {
        if (_setup is not { } setup)
            return null;

        string? partial = null;
        try
        {
            var folder = _downloadFolder ?? DownloadsFolder();
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, setup.Name);
            if (File.Exists(path))
            {
                if (await IsIntactAsync(path, setup) && setup.Sha256 != null)
                    return path;
                path = FreePath(folder, setup.Name); // 이름만 같은 다른 파일은 덮어쓰지 않는다.
            }

            // 받는 중인 파일을 설치 파일로 착각하지 않도록, 다 받고 확인한 뒤에 이름을 바꾼다.
            partial = path + ".part";
            await DownloadToAsync(setup, partial, progress);
            if (!await IsIntactAsync(partial, setup))
                return null;

            File.Move(partial, path);
            return path;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException
                                      or UnauthorizedAccessException)
        {
            return null;
        }
        finally
        {
            TryDelete(partial);
        }
    }

    public bool ShowInFolder(string path)
    {
        if (!File.Exists(path))
            return false;

        try
        {
            Process.Start("explorer.exe", $"/select,\"{path}\"").Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>첨부 파일 중 설치 파일(TaskSetter-Setup-….exe). 없으면 null.</summary>
    private static SetupFile? FindSetup(JsonElement release)
    {
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var asset in assets.EnumerateArray())
        {
            if (TextOf(asset, "name") is not { } name || TextOf(asset, "browser_download_url") is not { } url
                || !name.StartsWith("TaskSetter-Setup", StringComparison.OrdinalIgnoreCase)
                || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                || name != Path.GetFileName(name)
                || !asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out var bytes))
                continue;

            const string prefix = "sha256:";
            var digest = TextOf(asset, "digest");
            return new SetupFile(name, url, bytes,
                digest?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true ? digest[prefix.Length..] : null);
        }
        return null;
    }

    private static string? TextOf(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static async Task DownloadToAsync(SetupFile setup, string path, IProgress<int> progress)
    {
        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }; // 느린 인터넷에서도 끝까지 받는다.
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TaskSetter");

        using var stall = new CancellationTokenSource(StallTimeout);
        using var response = await http.GetAsync(setup.Url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
        response.EnsureSuccessStatusCode();
        await using var from = await response.Content.ReadAsStreamAsync(stall.Token);
        await using var to = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);

        var buffer = new byte[81920];
        long received = 0;
        var reported = -1;
        int count;
        while ((count = await from.ReadAsync(buffer, stall.Token)) > 0)
        {
            stall.CancelAfter(StallTimeout);
            await to.WriteAsync(buffer.AsMemory(0, count));
            received += count;

            var percent = setup.Size > 0 ? (int)Math.Min(100, received * 100 / setup.Size) : 0;
            if (percent != reported)
                progress.Report(reported = percent);
        }
    }

    /// <summary>끝까지 받았고 GitHub에 올라간 파일과 내용이 같으면 true.</summary>
    private static async Task<bool> IsIntactAsync(string path, SetupFile setup)
    {
        await using var file = File.OpenRead(path);
        return file.Length == setup.Size
               && (setup.Sha256 == null || setup.Sha256.Equals(
                   Convert.ToHexString(await SHA256.HashDataAsync(file)), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"이름 (1).exe"처럼 아직 없는 파일 경로.</summary>
    private static string FreePath(string folder, string name)
    {
        for (var i = 1;; i++)
        {
            var path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}");
            if (!File.Exists(path))
                return path;
        }
    }

    private static void TryDelete(string? path)
    {
        try
        {
            if (path != null)
                File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // 받다 만 파일을 지우지 못해도 다음에 받을 때 덮어쓴다.
        }
    }

    /// <summary>유저의 다운로드 폴더(다른 드라이브로 옮긴 경우도 따른다).</summary>
    private static string DownloadsFolder() =>
        SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out var path) == 0
            ? path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags,
        IntPtr token, out string path);

    public bool OpenDownloadPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo(DownloadPageUrl) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>1.2, 1.2.0, 1.2.0.0을 같은 버전으로 보도록 세 자리로 맞춘다.</summary>
    private static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(0, version.Build));
}
