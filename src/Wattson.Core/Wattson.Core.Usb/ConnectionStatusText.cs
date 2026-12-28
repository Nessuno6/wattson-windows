namespace Wattson.Core.Usb;

public static class ConnectionStatusText
{
	public static string? Fault(ConnectionStatus status)
	{
		return status switch
		{
			ConnectionStatus.DeviceFailedEnumeration => "The device did not finish enumerating", 
			ConnectionStatus.DeviceGeneralFailure => "The port reports a general failure", 
			ConnectionStatus.DeviceCausedOvercurrent => "Overcurrent: the device drew too much and the port shut it off", 
			ConnectionStatus.DeviceNotEnoughPower => "Not enough power: the device asked for more than this port can give", 
			ConnectionStatus.DeviceNotEnoughBandwidth => "Not enough bandwidth left on this controller", 
			ConnectionStatus.DeviceHubNestedTooDeeply => "Too many hubs in a chain", 
			ConnectionStatus.DeviceInLegacyHub => "Plugged into a legacy hub", 
			_ => null, 
		};
	}
}
