using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace P16Toolkit.Services;

public sealed class AppUpdateInfo
{
    public string CurrentVersion { get; init; } = "";
    public string LatestVersion { get; init; } = "";
    public string ReleaseUrl { get; init; } = "https://github.com/55openoi/ColorfulToolkit/releases/latest";
    public string? SetupDownloadUrl { get; init; }
    public string? SetupFileName { get; init; }
    public string ReleaseNotes { get; init; } = "";
}

public sealed class UpdateCheckResult
{
    public bool Success { get; init; }
    public bool HasUpdate { get; init; }
    public string ErrorMessage { get; init; } = "";
    public AppUpdateInfo? Info { get; init; }
}

public static class UpdateService
{
    private const string LatestApiUrl = "https://api.github.com/repos/55openoi/ColorfulToolkit/releases/latest";
    private const string LatestWebUrl = "https://github.com/55openoi/ColorfulToolkit/releases/latest";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(12)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"ColorfulToolkit/{GetCurrentVersionString()}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static string GetCurrentVersionString()
    {
        var asm = Assembly.GetExecutingAssembly();
        var infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVer))
        {
            int plusIdx = infoVer.IndexOf('+');
            return plusIdx > 0 ? infoVer[..plusIdx] : infoVer;
        }
        return asm.GetName().Version?.ToString(3) ?? "1.3.0";
    }

    public static async Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken ct = default)
    {
        string currentStr = GetCurrentVersionString();
        Version currentVer = ParseVersionOrDefault(currentStr);

        try
        {
            using var resp = await Http.GetAsync(LatestApiUrl, ct).ConfigureAwait(false);
            if (resp.IsSuccessStatusCode)
            {
                string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string tag = root.TryGetProperty("tag_name", out var tagEl) ? (tagEl.GetString() ?? "") : "";
                string htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? (urlEl.GetString() ?? LatestWebUrl) : LatestWebUrl;
                string body = root.TryGetProperty("body", out var bodyEl) ? (bodyEl.GetString() ?? "") : "";

                string? setupUrl = null;
                string? setupName = null;
                if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assetsEl.EnumerateArray())
                    {
                        string name = asset.TryGetProperty("name", out var nEl) ? (nEl.GetString() ?? "") : "";
                        string dl = asset.TryGetProperty("browser_download_url", out var dlEl) ? (dlEl.GetString() ?? "") : "";
                        if (name.EndsWith("-Setup.exe", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(dl))
                        {
                            setupName = name;
                            setupUrl = dl;
                            break;
                        }
                    }
                }

                string latestStr = NormalizeVersionText(tag);
                Version latestVer = ParseVersionOrDefault(latestStr);
                bool hasUpdate = latestVer > currentVer;

                return new UpdateCheckResult
                {
                    Success = true,
                    HasUpdate = hasUpdate,
                    Info = new AppUpdateInfo
                    {
                        CurrentVersion = currentStr,
                        LatestVersion = latestStr,
                        ReleaseUrl = htmlUrl,
                        SetupDownloadUrl = setupUrl,
                        SetupFileName = setupName,
                        ReleaseNotes = body.Trim()
                    }
                };
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            ConfigService.Log("GitHub API update check failed, trying web redirect fallback: " + ex.Message);
        }

        // Fallback: inspect GitHub /releases/latest HTTP 302 Location header without consuming API quota
        try
        {
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var fallbackClient = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            fallbackClient.DefaultRequestHeaders.UserAgent.ParseAdd($"ColorfulToolkit/{currentStr}");

            using var resp = await fallbackClient.GetAsync(LatestWebUrl, ct).ConfigureAwait(false);
            if (resp.StatusCode is HttpStatusCode.Found or HttpStatusCode.MovedPermanently or HttpStatusCode.RedirectKeepVerb)
            {
                string? loc = resp.Headers.Location?.ToString();
                if (!string.IsNullOrWhiteSpace(loc))
                {
                    int idx = loc.LastIndexOf("/tag/", StringComparison.OrdinalIgnoreCase);
                    string tag = idx >= 0 ? loc[(idx + 5)..] : "";
                    string latestStr = NormalizeVersionText(tag);
                    Version latestVer = ParseVersionOrDefault(latestStr);
                    string fullUrl = loc.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? loc : "https://github.com" + loc;
                    string dlName = $"ColorfulToolkit-v{latestStr}-Setup.exe";
                    string dlUrl = $"https://github.com/55openoi/ColorfulToolkit/releases/download/v{latestStr}/{dlName}";

                    return new UpdateCheckResult
                    {
                        Success = true,
                        HasUpdate = latestVer > currentVer,
                        Info = new AppUpdateInfo
                        {
                            CurrentVersion = currentStr,
                            LatestVersion = latestStr,
                            ReleaseUrl = fullUrl,
                            SetupDownloadUrl = dlUrl,
                            SetupFileName = dlName,
                            ReleaseNotes = ""
                        }
                    };
                }
            }

            return new UpdateCheckResult
            {
                Success = false,
                ErrorMessage = $"HTTP {(int)resp.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public static async Task<string> DownloadInstallerAsync(
        AppUpdateInfo info,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(info.SetupDownloadUrl))
            throw new InvalidOperationException("No setup download URL available.");

        string fileName = string.IsNullOrWhiteSpace(info.SetupFileName)
            ? $"ColorfulToolkit-v{info.LatestVersion}-Setup.exe"
            : info.SetupFileName;
        string targetPath = Path.Combine(Path.GetTempPath(), fileName);

        using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        dlClient.DefaultRequestHeaders.UserAgent.ParseAdd($"ColorfulToolkit/{info.CurrentVersion}");

        using var resp = await dlClient.GetAsync(info.SetupDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        long? totalBytes = resp.Content.Headers.ContentLength;
        await using var input = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using (var output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            byte[] buffer = new byte[81920];
            long received = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                received += read;
                if (totalBytes > 0)
                {
                    progress?.Report(Math.Clamp(received * 100.0 / totalBytes.Value, 0, 100));
                }
            }
        }
        progress?.Report(100);
        return targetPath;
    }

    public static void LaunchInstallerAndExit(string installerPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = "/SILENT",
            UseShellExecute = true
        });

        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (System.Windows.Application.Current is App app)
                app.ExitToolkit();
            else
                System.Windows.Application.Current?.Shutdown(0);
        });
    }

    private static string NormalizeVersionText(string raw)
    {
        string s = raw.Trim();
        if (s.StartsWith('v') || s.StartsWith('V'))
            s = s[1..];
        int dash = s.IndexOf('-');
        if (dash > 0) s = s[..dash];
        return s;
    }

    private static Version ParseVersionOrDefault(string text)
    {
        string clean = NormalizeVersionText(text);
        if (Version.TryParse(clean, out var v))
        {
            return new Version(
                v.Major,
                v.Minor < 0 ? 0 : v.Minor,
                v.Build < 0 ? 0 : v.Build);
        }
        return new Version(0, 0, 0);
    }
}
