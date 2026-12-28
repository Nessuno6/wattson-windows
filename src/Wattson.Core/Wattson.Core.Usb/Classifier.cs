using System;
using System.Collections.Generic;
using System.Linq;
using Wattson.Core.Native;

namespace Wattson.Core.Usb;

public static class Classifier
{
	private static readonly (string Needle, string Label)[] NameRules = new(string, string)[10]
	{
		("iPhone", "iPhone"),
		("iPad", "iPad"),
		("Apple Watch", "Apple Watch"),
		("AirPods", "AirPods"),
		("Magic Keyboard", "Keyboard"),
		("Magic Mouse", "Mouse"),
		("Magic Trackpad", "Trackpad"),
		("Card Reader", "Card reader"),
		("CardReader", "Card reader"),
		("SD Reader", "Card reader")
	};

	public static string? TypeLabel(UsbDevice device, PnpNode? node)
	{
		(string, string)[] nameRules = NameRules;
		for (int i = 0; i < nameRules.Length; i++)
		{
			var (value, result) = nameRules[i];
			if (device.Name.Contains(value, StringComparison.OrdinalIgnoreCase))
			{
				return result;
			}
		}
		if (device.IsHub)
		{
			return "Hub";
		}
		List<UsbInterfaceInfo> interfaces = device.Interfaces;
		HashSet<string> classes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> services = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (node != null)
		{
			Note(node);
			foreach (PnpNode item in from d in node.Descendants(3)
				where !IsBluetoothEnumerated(d)
				select d)
			{
				Note(item);
			}
		}
		if (Has(224, 1, 1) || classes.Contains("Bluetooth"))
		{
			return "Bluetooth";
		}
		if (Has(8) || classes.Contains("DiskDrive") || services.Contains("USBSTOR") || services.Contains("UASPStor"))
		{
			return "Storage";
		}
		if (Has(2, 6) || Has(2, 13) || Has(224, 1, 3) || Has(239, 4, 1) || classes.Contains("Net"))
		{
			return "Ethernet";
		}
		if (Has(17) || device.VendorId == 6121 || classes.Contains("Display") || classes.Contains("Monitor"))
		{
			return "Display";
		}
		if (Has(14) || classes.Contains("Camera") || classes.Contains("Image"))
		{
			return "Camera";
		}
		if (Has(1) || classes.Contains("MEDIA") || classes.Contains("AudioEndpoint"))
		{
			return "Audio";
		}
		if (Has(3, null, 1) || classes.Contains("Keyboard"))
		{
			return "Keyboard";
		}
		if (Has(3, null, 2) || classes.Contains("Mouse"))
		{
			return "Mouse";
		}
		if (Has(3) || classes.Contains("HIDClass"))
		{
			return "Input";
		}
		if (Has(6) || classes.Contains("WPD"))
		{
			return "Phone or camera";
		}
		if (Has(2, 2) || classes.Contains("Ports"))
		{
			return "Serial";
		}
		if (Has(7) || classes.Contains("Printer"))
		{
			return "Printer";
		}
		if (Has(11) || classes.Contains("SmartCardReader"))
		{
			return "Smart card";
		}
		if (Has(254, 1))
		{
			return "Firmware update";
		}
		if (classes.Contains("Biometric"))
		{
			return "Fingerprint reader";
		}
		return null;
		bool Has(int cls, int? sub = null, int? protocol = null)
		{
			if (!interfaces.Any((UsbInterfaceInfo usbInterfaceInfo) => usbInterfaceInfo.Class == cls && (!sub.HasValue || usbInterfaceInfo.SubClass == sub) && (!protocol.HasValue || usbInterfaceInfo.Protocol == protocol)))
			{
				if (interfaces.Count == 0 && device.DeviceClass == cls)
				{
					return !sub.HasValue;
				}
				return false;
			}
			return true;
		}
		void Note(PnpNode n)
		{
			string className = n.ClassName;
			if (className != null)
			{
				classes.Add(className);
			}
			string service = n.Service;
			if (service != null)
			{
				services.Add(service);
			}
		}
	}

	private static bool IsBluetoothEnumerated(PnpNode node)
	{
		if (!node.InstanceId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase) && !node.InstanceId.StartsWith("{", StringComparison.Ordinal))
		{
			return node.Ancestors().Take(4).Any((PnpNode a) => a.InstanceId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase));
		}
		return true;
	}

	public static string? InterfaceSummary(UsbDevice device)
	{
		List<string> list = (from i in device.Interfaces
			where i.Alternate == 0
			select ClassName(i.Class, i.SubClass, i.Protocol)).Distinct().ToList();
		if (list.Count != 0)
		{
			return string.Join(", ", list);
		}
		return null;
	}

	public static string ClassName(int cls, int sub, int protocol)
	{
		return cls switch
		{
			1 => "Audio", 
			2 => sub switch
			{
				2 => "Serial (CDC-ACM)", 
				6 => "Ethernet (ECM)", 
				13 => "Ethernet (NCM)", 
				_ => "Communications", 
			}, 
			3 => protocol switch
			{
				1 => "Keyboard", 
				2 => "Mouse", 
				_ => "HID", 
			}, 
			5 => "Physical", 
			6 => "Still image (PTP/MTP)", 
			7 => "Printer", 
			8 => protocol switch
			{
				98 => "Mass storage (UAS)", 
				80 => "Mass storage (BOT)", 
				_ => "Mass storage", 
			}, 
			9 => "Hub", 
			10 => "CDC data", 
			11 => "Smart card", 
			13 => "Content security", 
			14 => "Video", 
			15 => "Personal healthcare", 
			16 => "Audio/Video", 
			17 => "Billboard", 
			18 => "Type-C bridge", 
			220 => "Diagnostic", 
			224 => (sub == 1 && protocol == 1) ? "Bluetooth" : ((sub == 1 && protocol == 3) ? "RNDIS" : "Wireless"), 
			239 => (sub == 4 && protocol == 1) ? "RNDIS" : "Miscellaneous", 
			254 => (sub == 1) ? "Firmware update (DFU)" : "Application specific", 
			255 => "Vendor specific", 
			_ => $"Class 0x{cls:X2}", 
		};
	}
}
