using System.Diagnostics;

namespace OnionMedia.Core.Services.Implementations;

/// <summary>
/// Power control for macOS. Shutdown and sleep use built-in commands that
/// don't require elevated privileges. True hibernation (safe sleep) requires
/// root privileges to change "pmset hibernatemode" on macOS, so it falls back
/// to a regular sleep instead of prompting the user for a password.
/// </summary>
public sealed class MacPowerService : IPCPower
{
	public void Shutdown()
	{
		Process.Start("osascript", "-e \"tell application \\\"System Events\\\" to shut down\"");
	}

	public void Standby()
	{
		Process.Start("pmset", "sleepnow");
	}

	public void Hibernate()
	{
		//macOS doesn't allow switching to hibernatemode without root privileges.
		Standby();
	}
}
