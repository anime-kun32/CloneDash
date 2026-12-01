
using CloneDash.Common.Compatibility.Valve;
using Nucleus;

namespace CloneDash.Compatibility.MuseDash;

public static partial class MuseDash1Compatibility
{
	private static string CustomInstallPathFile =>
		Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"CloneDash",
			"MuseDashInstallPath.txt"
		);

	private static bool IsValidMuseDashDirectory(string? directory) {
		if (string.IsNullOrWhiteSpace(directory))
			return false;

		return Directory.Exists(Path.Combine(directory, "MuseDash_Data"));
	}

	private static string? FindMuseDashDirectory(string directory) {
		// Check the directory itself.
		if (IsValidMuseDashDirectory(directory))
			return directory;

		// Check common wrapper layouts.
		string[] nestedNames = ["MuseDash", "Muse Dash"];

		foreach (string nestedName in nestedNames) {
			string nested = Path.Combine(directory, nestedName);

			if (IsValidMuseDashDirectory(nested))
				return nested;
		}

		return null;
	}

	private static string? ResolveMuseDashDirectory(string exePath) {
		if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
			return null;

		string? selectedDir = Path.GetDirectoryName(exePath);

		if (string.IsNullOrWhiteSpace(selectedDir))
			return null;

		// Check selected directory and its known game subfolders.
		string? result = FindMuseDashDirectory(selectedDir);

		if (result != null)
			return result;

		// Check parent directory and its known game subfolders.
		string? parentDir = Path.GetDirectoryName(selectedDir);

		if (!string.IsNullOrWhiteSpace(parentDir)) {
			result = FindMuseDashDirectory(parentDir);

			if (result != null)
				return result;
		}

		return null;
	}

	private static string? LoadSavedMuseDashDirectory() {
		try {
			if (!File.Exists(CustomInstallPathFile))
				return null;

			string savedPath = File.ReadAllText(CustomInstallPathFile).Trim();

			return IsValidMuseDashDirectory(savedPath) ? savedPath : null;
		}
		catch {
			return null;
		}
	}

	private static void SaveMuseDashDirectory(string directory) {
		try {
			string? parent = Path.GetDirectoryName(CustomInstallPathFile);

			if (!string.IsNullOrWhiteSpace(parent))
				Directory.CreateDirectory(parent);

			File.WriteAllText(CustomInstallPathFile, directory);
		}
		catch {
			// Saving the path is optional; initialization can still succeed.
		}
	}

	private static bool TryResolveCustomMuseDashInstallPathFromDialog(out string? installDir) {
		installDir = null;

		var defaultPath = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

		var picked = Platform.OpenFileDialog(
			"Select Muse Dash.exe or its launcher",
			defaultPath,
			["*.exe"],
			"Executable files"
		);

		if (picked.Cancelled)
			return false;

		string? resolved = ResolveMuseDashDirectory(picked.Result);

		if (resolved == null)
			return false;

		installDir = resolved;
		SaveMuseDashDirectory(resolved);

		return true;
	}

	private static AppStatus INIT_WINDOWS() {
		if (!OperatingSystem.IsWindows())
			return AppStatus.OperatingSystemNotCompatible;

		string? installdir = null;

		// Try Steam installation first.
		if (SteamApps.WhereIsAppInstalled(MUSEDASH_APPID)
			.IsOK(out string? steamDir, out _)) {
			installdir = steamDir;
		}

		// Try previously saved custom installation.
		if (installdir == null)
			installdir = LoadSavedMuseDashDirectory();

		// If no valid installation was found, ask the user to select one.
		if (string.IsNullOrWhiteSpace(installdir) ||
			!IsValidMuseDashDirectory(installdir)) {

			if (!TryResolveCustomMuseDashInstallPathFromDialog(out installdir))
				return AppStatus.CriticalPathNotFound;
		}

		WhereIsMuseDashInstalled = installdir;
		WhereIsMuseDashDataFolder = Path.Combine(installdir, "MuseDash_Data");

		string platform = "StandaloneWindows64";
		StandalonePlatform = platform;

		string streamingassets = Path.Combine(
			installdir,
			"MuseDash_Data",
			"StreamingAssets",
			"aa",
			platform
		);

		// Check whether the required asset directory exists.
		if (!Directory.Exists(streamingassets))
			return AppStatus.CriticalPathNotFound;

		BuildTarget = streamingassets;
		StreamingFiles = Directory.GetFiles(streamingassets);

		return AppStatus.OK;
	}
}
