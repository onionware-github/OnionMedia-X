using System;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OnionMedia.Avalonia;
using OnionMedia.Core.Services;
using Velopack;
using Velopack.Sources;

namespace OnionMedia.Services;

sealed class VeloSoftwareUpdateService : ISoftwareUpdateService
{
    private const string RepositoryUrl = "https://github.com/onionware-github/OnionMedia-X";

    private const string LatestReleaseApiUrl =
        "https://api.github.com/repos/onionware-github/OnionMedia-X/releases/latest";

    private static readonly HttpClient GithubClient = CreateGithubClient();

    private readonly IUrlService _urlService;
    private readonly Lazy<UpdateManager> _updateManager;
    private UpdateInfo? _availableUpdate;
    private Uri? _latestReleaseUrl;

    private UpdateManager UpdateManager => _updateManager.Value;
    public bool SupportsInternalUpdating => UpdateManager.IsInstalled;
    public Version? LatestVersion { get; private set; }

    public VeloSoftwareUpdateService(IUrlService urlService)
    {
        _urlService = urlService;
        _updateManager = new(() =>
            new UpdateManager(
                new GithubSource(RepositoryUrl, accessToken: null, prerelease: false),
                new UpdateOptions { ExplicitChannel = GetChannel() }));
    }

    public async Task<bool> CheckForUpdateAsync()
    {
#if DEBUG
        return false;
#endif

        _availableUpdate = null;
        LatestVersion = null;
        _latestReleaseUrl = null;

        using var response = await GithubClient.GetAsync(LatestReleaseApiUrl);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine("Fetching updates failed: " + response.StatusCode);
            return false;
        }
        
        await using var content = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(content);
        string tagName = document.RootElement.GetProperty("tag_name").GetString()
                         ?? throw new InvalidOperationException("The latest GitHub release has no tag name.");
        
        if (!TryParseVersion(tagName, out var latestVersion))
            throw new InvalidOperationException($"The latest GitHub release tag '{tagName}' is not a numeric version.");

        LatestVersion = latestVersion;
        _latestReleaseUrl = new Uri(document.RootElement.GetProperty("html_url").GetString()
                                    ?? throw new InvalidOperationException("The latest GitHub release has no URL."));

        if (latestVersion <= GetCurrentVersion())
            return false;

        if (SupportsInternalUpdating)
            _availableUpdate = await UpdateManager.CheckForUpdatesAsync();
        return true;
    }

    public async Task StartUpdateProcessAsync(IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        if (!SupportsInternalUpdating)
        {
            if (_latestReleaseUrl is null)
                throw new InvalidOperationException("No update is available. Call CheckForUpdateAsync first.");

            await _urlService.OpenUrlAsync(_latestReleaseUrl.ToString());
            return;
        }

        if (_availableUpdate is null)
            throw new InvalidOperationException("No update is available. Call CheckForUpdateAsync first.");

        await UpdateManager.DownloadUpdatesAsync(_availableUpdate, p => progress?.Report(p), cancellationToken);
        UpdateManager.ApplyUpdatesAndRestart(_availableUpdate.TargetFullRelease);
    }

    private static HttpClient CreateGithubClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OnionMedia-X");
        return client;
    }

    private static Version GetCurrentVersion()
    {
        var version = App.Version;
        return new Version(version.Major, version.Minor, version.Build, version.Revision);
    }

    private static bool TryParseVersion(string tagName, out Version version)
    {
        if (Version.TryParse(tagName.TrimStart('v', 'V'), out var parsed))
        {
            version = new Version(parsed.Major, Math.Max(parsed.Minor, 0), Math.Max(parsed.Build, 0),
                Math.Max(parsed.Revision, 0));
            return true;
        }

        version = new Version(0, 0, 0, 0);
        return false;
    }

    private static string GetChannel()
    {
        string platform = OperatingSystem.IsWindows() ? "win"
            : OperatingSystem.IsMacOS() ? "osx"
            : OperatingSystem.IsLinux() ? "linux"
            : throw new PlatformNotSupportedException("OnionMedia X updates are not available on this platform.");

        return (platform, RuntimeInformation.ProcessArchitecture) switch
        {
            ("win", Architecture.Arm64) => "win-arm64",
            ("win", Architecture.X64) => "win-x64",
            ("osx", Architecture.Arm64) => "osx-arm64",
            ("osx", Architecture.X64) => "osx-x64",
            ("linux", Architecture.Arm64) => "linux-arm64",
            ("linux", Architecture.X64) => "linux-x64",
            _ => throw new PlatformNotSupportedException(
                "OnionMedia X updates are not available for this architecture.")
        };
    }
}
