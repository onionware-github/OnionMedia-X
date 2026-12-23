namespace OnionMedia.Core.Services;

public interface ISoftwareUpdateService
{
	bool SupportsInternalUpdating { get; }
	Version? LatestVersion { get; }

	/// <summary>
	/// Checks for updates.
	/// </summary>
	/// <returns>True, when updates are available, false if not.</returns>
	Task<bool> CheckForUpdateAsync();
	
	/// <summary>
	/// Starts the update process or opens the download page for external update managers.
	/// </summary>
	/// <param name="progress">
	/// Reports the current download progress if internal updating is supported.
	/// </param>
	/// <param name="cancellationToken">
	/// Cancels the update process.
	/// </param>
	Task StartUpdateProcessAsync(IProgress<int>? progress = null, CancellationToken cancellationToken = default);
}
