using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wattson.Core;

public sealed class Settings
{
	private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
	{
		WriteIndented = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public TrayMode TrayMode { get; set; }

	public bool ShowSparkline { get; set; } = true;

	public bool ShowBreakdown { get; set; } = true;

	public bool ShowThrottle { get; set; } = true;

	public bool ShowPowerMode { get; set; } = true;

	public bool ShowDevices { get; set; } = true;

	public bool ShowVendors { get; set; } = true;

	public bool ShowDisplays { get; set; } = true;

	public bool ShowPortSummary { get; set; } = true;

	public bool ShowDebugOptions { get; set; }

	public bool ReadDeviceDescriptors { get; set; } = true;

	public bool AnnouncePower { get; set; }

	public bool AnnounceStorage { get; set; }

	public bool AnnounceDevices { get; set; }

	public bool WarnBatteryDrain { get; set; } = true;

	public bool WarnUsbFaults { get; set; } = true;

	public bool NoticesNearTray { get; set; } = true;

	public bool NoticesInWindows { get; set; }

	public uint? SavedEnergySaverDc { get; set; }

	public uint? SavedEnergySaverAc { get; set; }

	public bool AutoCheckUpdates { get; set; } = true;

	public System.DateTime? LastUpdateCheckUtc { get; set; }

	public string? SkippedUpdateVersion { get; set; }

	[JsonIgnore]
	public static string FilePath => Path.Combine(AppPaths.Directory, "settings.json");

	public static Settings Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Options) ?? new Settings();
			}
		}
		catch
		{
		}
		return new Settings();
	}

	public void Save()
	{
		try
		{
			File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Options));
		}
		catch
		{
		}
	}
}
