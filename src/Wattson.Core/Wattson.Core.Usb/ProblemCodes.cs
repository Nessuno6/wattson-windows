namespace Wattson.Core.Usb;

public static class ProblemCodes
{
	public static string Describe(uint code)
	{
		return code switch
		{
			1u => "Windows reports the device is not configured correctly (code 1)", 
			3u => "The driver may be corrupted, or memory is low (code 3)", 
			10u => "The device cannot start (code 10)", 
			12u => "Not enough free resources for the device (code 12)", 
			14u => "Needs a restart to work (code 14)", 
			18u => "Drivers need reinstalling (code 18)", 
			19u => "Its registry configuration is damaged (code 19)", 
			21u => "Windows is removing the device (code 21)", 
			22u => "The device is disabled (code 22)", 
			24u => "The device is not present or not working (code 24)", 
			28u => "No driver is installed (code 28)", 
			29u => "Disabled by the firmware (code 29)", 
			31u => "Windows could not load its drivers (code 31)", 
			32u => "Its driver is disabled (code 32)", 
			37u => "Its driver failed to initialise (code 37)", 
			38u => "Driver still loaded from a previous instance (code 38)", 
			39u => "Its driver is missing or corrupted (code 39)", 
			43u => "Windows stopped the device: it reported problems (code 43)", 
			45u => "Not connected (code 45)", 
			47u => "Prepared for safe removal (code 47)", 
			48u => "Its driver is blocked (code 48)", 
			52u => "Driver signature could not be verified (code 52)", 
			_ => $"Windows reports a problem (code {code})", 
		};
	}
}
