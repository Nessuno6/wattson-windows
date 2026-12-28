namespace Wattson.Core.Usb;

public static class LinkVerdict
{
	public static string? Explain(UsbDevice device, UsbConnector connector, UsbDevice? parent)
	{
		if (device.Status != ConnectionStatus.DeviceConnected || !device.SpeedMbps.HasValue)
		{
			return null;
		}
		if (device.SuperSpeedCapable && !device.OperatingSuperSpeed)
		{
			if (!connector.SuperSpeedCapable)
			{
				if (parent == null)
				{
					return "Declares SuperSpeed, but this port is USB 2.0 only, so it runs at 480 Mbps.";
				}
				if (parent.SuperSpeedCapable && !parent.OperatingSuperSpeed)
				{
					return "Declares SuperSpeed, but " + parent.Name + " above it came up at USB 2.0 itself.";
				}
				return "Declares SuperSpeed, but the port on " + parent.Name + " is USB 2.0 only.";
			}
			if (!connector.TypeC)
			{
				return "Declares SuperSpeed and the port has SuperSpeed lanes, yet they met at USB 2.0: the cable or an adapter in between has no SuperSpeed wires.";
			}
			return "Declares SuperSpeed and the port has SuperSpeed lanes, yet they met at USB 2.0: either the cable or an adapter in between has no SuperSpeed wires, or DisplayPort has taken all four high-speed lanes.";
		}
		if (device.SuperSpeedPlusCapable && device.OperatingSuperSpeed && !device.OperatingSuperSpeedPlus)
		{
			double? declaredMbps = device.DeclaredMbps;
			string text = ((declaredMbps.HasValue && declaredMbps.GetValueOrDefault() > 5000.0) ? Format.Rate(device.DeclaredMbps.Value) : "10 Gbps or more");
			if (parent != null)
			{
				return $"Declares {text}, came up at 5 Gbps: {parent.Name}, the port, or the cable is limited to 5 Gbps.";
			}
			return "Declares " + text + ", came up at 5 Gbps: this port or the cable is limited to 5 Gbps.";
		}
		return null;
	}
}
