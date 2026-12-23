using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace TaskSetter.Logic.Update;

/// <summary>
/// IUpdateChecker 구현. GitHub 저장소의 최신 릴리스 태그(v1.2.3)를 지금 버전(csproj의 Version)과 비교한다.
/// 초안(Draft)과 Pre-release는 GitHub가 최신 릴리스로 치지 않으므로 알리지 않는다.
/// </summary>
public class GitHubUpdateChecker : IUpdateChecker
{
    private const string DefaultApiUrl = "https://api.github.com/repos/WhiteAppleKo/TaskSetter/releases/latest";
    private const string DownloadPageUrl = "https://github.com/WhiteAppleKo/TaskSetter/releases/latest";

    private readonly string _apiUrl;

    public GitHubUpdateChecker()
        : this(DefaultApiUrl, Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0))
    {
    }

    /// <param name="apiUrl">최신 릴리스 정보를 주는 주소(테스트할 때 다른 주소를 쓴다).</param>
    /// <param name="currentVersion">비교할 지금 버전.</param>
    public GitHubUpdateChecker(string apiUrl, Version currentVersion)
    {
        _apiUrl = apiUrl;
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
                || !Version.TryParse(tag.GetString()!.TrimStart('v', 'V'), out var parsed))
                return false;

            var latest = Normalize(parsed);
            NewVersion = latest > CurrentVersion ? latest : null;
            return true;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return false;
        }
    }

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
