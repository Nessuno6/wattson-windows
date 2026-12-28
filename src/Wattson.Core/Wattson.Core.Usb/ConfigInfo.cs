using System.Collections.Generic;

namespace Wattson.Core.Usb;

public sealed class ConfigInfo
{
	public int MaxPowerUnits { get; set; }

	public bool SelfPowered { get; set; }

	public bool RemoteWakeup { get; set; }

	public List<UsbInterfaceInfo> Interfaces { get; set; } = new List<UsbInterfaceInfo>();

	public int MaxPowerMilliamps(bool superSpeed)
	{
		return MaxPowerUnits * (superSpeed ? 8 : 2);
	}

	public static ConfigInfo? Parse(byte[]? data)
	{
		if (data == null || data.Length < 9 || data[1] != 2)
		{
			return null;
		}
		List<UsbInterfaceInfo> list = new List<UsbInterfaceInfo>();
		int num;
		for (int i = data[0]; i + 2 <= data.Length; i += num)
		{
			num = data[i];
			if (num < 2 || i + num > data.Length)
			{
				break;
			}
			if (data[i + 1] == 4 && num >= 9)
			{
				list.Add(new UsbInterfaceInfo(data[i + 2], data[i + 3], data[i + 5], data[i + 6], data[i + 7]));
			}
		}
		return new ConfigInfo
		{
			MaxPowerUnits = data[8],
			SelfPowered = ((data[7] & 0x40) != 0),
			RemoteWakeup = ((data[7] & 0x20) != 0),
			Interfaces = list
		};
	}
}
