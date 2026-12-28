namespace Wattson.Core;

public static class TrayModeLabels
{
	public static string Label(TrayMode mode)
	{
		return mode switch
		{
			TrayMode.LiveWattage => "Live wattage", 
			TrayMode.BatteryFlow => "Battery flow", 
			TrayMode.BatteryLevel => "Battery level", 
			TrayMode.LevelAndWattage => "Level and wattage (two icons)", 
			TrayMode.DeviceCount => "Device count", 
			TrayMode.FastestLink => "Fastest link", 
			_ => "Battery icon only", 
		};
	}
}
