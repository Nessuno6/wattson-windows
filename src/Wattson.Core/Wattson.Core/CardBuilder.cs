using System;
using System.Collections.Generic;
using System.Linq;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core;

public static class CardBuilder
{
	public static CardIcon IconFor(UsbDevice device)
	{
		switch (device.TypeLabel)
		{
		case "Hub":
			return CardIcon.Hub;
		case "Storage":
			return CardIcon.Storage;
		case "Card reader":
			return CardIcon.CardReader;
		case "Ethernet":
			return CardIcon.Ethernet;
		case "Display":
			return CardIcon.Display;
		case "Audio":
			return CardIcon.Audio;
		case "Camera":
			return CardIcon.Camera;
		case "Keyboard":
		case "Input":
			return CardIcon.Keyboard;
		case "Trackpad":
		case "Mouse":
			return CardIcon.Mouse;
		case "iPhone":
		case "iPad":
		case "Phone or camera":
			return CardIcon.Phone;
		case "Bluetooth":
			return CardIcon.Bluetooth;
		default:
			return CardIcon.Usb;
		}
	}

	public static List<Card> Build(Reading reading, Settings settings)
	{
		List<Card> list = new List<Card>();
		foreach (Usb4Router root in reading.Usb4.Roots)
		{
			list.Add(ForRouter(root, reading));
		}
		foreach (UsbConnector connector in reading.Usb.Connectors)
		{
			list.Add(ForConnector(connector, settings));
		}
		if (settings.ShowDisplays)
		{
			foreach (DisplayInfo item in reading.Displays.Where((DisplayInfo d) => !d.IsInternal))
			{
				list.Add(ForDisplay(item));
			}
		}
		if (reading.Power.HasBattery && reading.Power.Batteries.Count > 0)
		{
			list.Add(ForBattery(reading));
		}
		return (from pair in list.Select((Card card, int index) => (card: card, index: index))
			orderby (pair.card.Warnings.Count <= 0) ? 1 : 0, pair.card.Role, pair.index
			select pair.card).ToList();
	}

	private static Card ForConnector(UsbConnector connector, Settings settings)
	{
		UsbDevice usbDevice = ((connector.Devices.Count == 1) ? connector.Devices[0] : null);
		Card card = new Card
		{
			Id = $"usb:{connector.Controller.InstanceId}:{connector.Port}",
			Connector = connector,
			NamingDevice = usbDevice,
			Role = CardRole.Device,
			Title = (usbDevice?.Name ?? connector.Label),
			Icon = ((usbDevice != null) ? IconFor(usbDevice) : (connector.OnUsb4Controller ? CardIcon.Thunderbolt : CardIcon.Usb))
		};
		card.Subtitle = ((usbDevice != null) ? connector.Label : ((connector.Devices.Count == 0) ? "Nothing enumerated" : $"{connector.Devices.Count} devices"));
		if (usbDevice != null)
		{
			List<string> source = new List<string>
			{
				usbDevice.TypeLabel,
				usbDevice.LinkSummary,
				settings.ShowVendors ? usbDevice.Vendor : null
			};
			card.Detail = string.Join(" · ", source.Where((string p) => !string.IsNullOrEmpty(p)));
			if (card.Detail.Length == 0)
			{
				card.Detail = null;
			}
			card.Devices = usbDevice.Children.SelectMany((UsbDevice c) => c.Flatten()).ToList();
			if (usbDevice.IsHub)
			{
				int? downstreamMilliamps = usbDevice.DownstreamMilliamps;
				if (downstreamMilliamps.HasValue)
				{
					int valueOrDefault = downstreamMilliamps.GetValueOrDefault();
					if (usbDevice.HubBusPowered == true)
					{
						card.Trailing = $"{valueOrDefault} mA asked";
					}
				}
			}
		}
		else
		{
			card.Devices = connector.Devices.SelectMany((UsbDevice d) => d.Flatten()).ToList();
		}
		string text = (connector.TypeC ? "USB-C" : "USB-A or internal");
		card.Rows.Add(("Port", text + ", " + (connector.SuperSpeedCapable ? "USB 3 capable" : "USB 2.0 only")));
		if (connector.OnUsb4Controller && connector.TypeC)
		{
			card.Rows.Add(("Router", connector.Controller.Usb4HostRouter));
		}
		card.Rows.Add(("Controller", connector.Controller.Name));
		if (!connector.UserConnectable)
		{
			card.Rows.Add(("Wiring", "The firmware marks this port not user-accessible (internal, or a header it does not describe)"));
		}
		foreach (string fault in connector.Faults)
		{
			card.Warnings.Add(fault);
		}
		foreach (UsbDevice item in from r in connector.Devices.SelectMany((UsbDevice d) => d.Flatten())
			select r.Device)
		{
			string problemText = item.ProblemText;
			if (problemText != null)
			{
				card.Warnings.Add(item.Name + ": " + problemText);
			}
			string altModeFailure = item.AltModeFailure;
			if (altModeFailure != null)
			{
				card.Warnings.Add(item.Name + ": alternate mode — " + altModeFailure);
			}
			string verdict = item.Verdict;
			if (verdict != null)
			{
				card.Warnings.Add((item == usbDevice) ? verdict : (item.Name + ": " + verdict));
			}
		}
		if (card.Warnings.Count > 0)
		{
			card.Role = CardRole.Fault;
		}
		return card;
	}

	private static Card ForRouter(Usb4Router router, Reading reading)
	{
		Card card = new Card
		{
			Id = "usb4:" + router.InstanceId,
			Title = router.DisplayName,
			Icon = CardIcon.Thunderbolt,
			Role = CardRole.Thunderbolt,
			HostRouter = router,
			OffersUsb4Read = (router.Kind == RouterKind.HostRouter)
		};
		List<(Usb4Router, int)> list = router.Children.SelectMany((Usb4Router c) => c.Flatten()).ToList();
		Card card2 = card;
		card2.Subtitle = list.Count switch
		{
			0 => router.KindLabel + " · nothing attached", 
			1 => router.KindLabel + " · 1 device attached", 
			_ => router.KindLabel + $" · {list.Count} devices attached", 
		};
		foreach (var item3 in list)
		{
			card.Routers.Add(item3);
		}
		Usb4Router item = list.FirstOrDefault().Item1;
		string text = item?.Link?.Summary;
		if (text != null)
		{
			card.Detail = item.DisplayName + ": " + text;
		}
		else if (item != null)
		{
			card.Detail = item.DisplayName;
		}
		string text2 = router.Link?.Supported;
		if (text2 != null)
		{
			card.Rows.Add(("Ports support", text2));
		}
		if (router.Controllers.Count > 0)
		{
			card.Rows.Add(("USB inside", string.Join(", ", router.Controllers)));
		}
		if (reading.Usb4.DisplayTunnels > 0)
		{
			card.Rows.Add(("Displays", (reading.Usb4.DisplayTunnels == 1) ? "1 monitor over a DisplayPort tunnel" : $"{reading.Usb4.DisplayTunnels} monitors over DisplayPort tunnels"));
		}
		if (router.PcieEndpoints.Count > 0)
		{
			card.Rows.Add(("Over PCIe", string.Join(", ", router.PcieEndpoints.Take(4))));
		}
		if (router.Kind == RouterKind.ThunderboltController)
		{
			card.Rows.Add(("Managed by", "the controller's firmware (Thunderbolt 3): Windows does not report its links"));
		}
		Usb4Rundown rundown = reading.Usb4.Rundown;
		if (rundown != null)
		{
			card.Rows.Add(("Link details", $"read {rundown.CapturedAt:t} — {rundown.Routers.Count} routers"));
		}
		uint? problemCode = router.ProblemCode;
		if (problemCode.HasValue)
		{
			uint valueOrDefault = problemCode.GetValueOrDefault();
			card.Warnings.Add(router.Name + ": " + ProblemCodes.Describe(valueOrDefault));
		}
		problemCode = router.RootRouterProblem;
		if (problemCode.HasValue)
		{
			uint valueOrDefault2 = problemCode.GetValueOrDefault();
			card.Warnings.Add("USB4 root router: " + ProblemCodes.Describe(valueOrDefault2));
		}
		foreach (var item4 in list)
		{
			Usb4Router item2 = item4.Item1;
			problemCode = item2.ProblemCode;
			if (problemCode.HasValue)
			{
				uint valueOrDefault3 = problemCode.GetValueOrDefault();
				card.Warnings.Add(item2.DisplayName + ": " + ProblemCodes.Describe(valueOrDefault3));
			}
		}
		return card;
	}

	private static Card ForDisplay(DisplayInfo display)
	{
		Card card = new Card
		{
			Id = $"display:{display.Name}:{display.ProductCode}:{display.OutputTechnology}",
			Title = display.Name,
			Subtitle = display.Connection,
			Detail = display.ModeSummary,
			Icon = CardIcon.Display,
			Role = CardRole.Display
		};
		if (display.Manufacturer != null)
		{
			card.Rows.Add(("Made by", $"{display.Manufacturer} (product 0x{display.ProductCode:X4})"));
		}
		if (display.TotalWidth > 0)
		{
			card.Rows.Add(("Timing", $"{display.TotalWidth} × {display.TotalHeight} total, pixel clock {(double)display.PixelRate / 1000000.0:0.##} MHz"));
		}
		double? dataRateGbps = display.DataRateGbps;
		if (dataRateGbps.HasValue)
		{
			double valueOrDefault = dataRateGbps.GetValueOrDefault();
			card.Rows.Add(("Needs", $"{valueOrDefault:0.00} Gbps uncompressed"));
		}
		string compressionVerdict = display.CompressionVerdict;
		if (compressionVerdict != null)
		{
			card.Rows.Add(("Compressed", compressionVerdict));
		}
		return card;
	}

	private static Card ForBattery(Reading reading)
	{
		PowerSnapshot power = reading.Power;
		BatteryInfo batteryInfo = power.Batteries[0];
		Card card = new Card
		{
			Id = "battery",
			Title = (batteryInfo.Name ?? "Battery"),
			Subtitle = (batteryInfo.Manufacturer ?? "Battery"),
			Icon = CardIcon.Battery,
			Role = CardRole.Battery
		};
		List<string> list = new List<string>();
		double? capacityPercent = power.CapacityPercent;
		if (capacityPercent.HasValue)
		{
			double valueOrDefault = capacityPercent.GetValueOrDefault();
			list.Add($"{Math.Min(valueOrDefault, 100.0):0}% of design capacity");
		}
		int? cycleCount = power.CycleCount;
		if (cycleCount.HasValue)
		{
			int valueOrDefault2 = cycleCount.GetValueOrDefault();
			list.Add($"{valueOrDefault2} cycles");
		}
		card.Detail = ((list.Count > 0) ? string.Join(" · ", list) : null);
		capacityPercent = power.FullWh;
		if (capacityPercent.HasValue)
		{
			double valueOrDefault3 = capacityPercent.GetValueOrDefault();
			capacityPercent = power.DesignWh;
			if (capacityPercent.HasValue)
			{
				double valueOrDefault4 = capacityPercent.GetValueOrDefault();
				card.Rows.Add(("Holds", $"{valueOrDefault3:0.0} Wh of {valueOrDefault4:0.0} Wh designed"));
			}
		}
		capacityPercent = power.RemainingWh;
		if (capacityPercent.HasValue)
		{
			double valueOrDefault5 = capacityPercent.GetValueOrDefault();
			card.Rows.Add(("Now", $"{valueOrDefault5:0.0} Wh"));
		}
		capacityPercent = power.BatteryVolts;
		if (capacityPercent.HasValue)
		{
			double valueOrDefault6 = capacityPercent.GetValueOrDefault();
			card.Rows.Add(("Voltage", $"{valueOrDefault6:0.000} V"));
		}
		capacityPercent = power.TemperatureC;
		if (capacityPercent.HasValue)
		{
			double valueOrDefault7 = capacityPercent.GetValueOrDefault();
			card.Rows.Add(("Temperature", $"{valueOrDefault7:0.0} °C"));
		}
		if (batteryInfo.Chemistry != null)
		{
			card.Rows.Add(("Chemistry", batteryInfo.Chemistry));
		}
		DateOnly? manufactureDate = batteryInfo.ManufactureDate;
		if (manufactureDate.HasValue)
		{
			DateOnly valueOrDefault8 = manufactureDate.GetValueOrDefault();
			card.Rows.Add(("Made", valueOrDefault8.ToString("d")));
		}
		if (batteryInfo.Serial != null)
		{
			card.Rows.Add(("Serial", Format.MiddleTruncated(batteryInfo.Serial, 28)));
		}
		if (power.Batteries.Count > 1)
		{
			card.Rows.Add(("Packs", power.Batteries.Count.ToString()));
		}
		if (power.BatteryCritical)
		{
			card.Warnings.Add("The battery reports a critical state.");
		}
		return card;
	}

	public static List<Card> Filter(List<Card> cards, string query)
	{
		string needle = query.Trim();
		if (needle.Length == 0)
		{
			return cards;
		}
		List<Card> list = new List<Card>();
		foreach (Card card2 in cards)
		{
			if (card2.Title.Contains(needle, StringComparison.OrdinalIgnoreCase) || (card2.NamingDevice != null && Matches(card2.NamingDevice)) || card2.Routers.Any(((Usb4Router Router, int Depth) r) => r.Router.DisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase)))
			{
				list.Add(card2);
				continue;
			}
			HashSet<int> keep = new HashSet<int>();
			for (int num = 0; num < card2.Devices.Count; num++)
			{
				if (!Matches(card2.Devices[num].Device))
				{
					continue;
				}
				keep.Add(num);
				int item = card2.Devices[num].Depth;
				int num2 = num - 1;
				while (num2 >= 0 && item > 0)
				{
					if (card2.Devices[num2].Depth < item)
					{
						keep.Add(num2);
						item = card2.Devices[num2].Depth;
					}
					num2--;
				}
			}
			if (keep.Count != 0)
			{
				Card card = new Card
				{
					Id = card2.Id,
					Title = card2.Title,
					Subtitle = card2.Subtitle,
					Detail = card2.Detail,
					Icon = card2.Icon,
					Role = card2.Role,
					Trailing = card2.Trailing,
					Connector = card2.Connector,
					NamingDevice = card2.NamingDevice,
					HostRouter = card2.HostRouter,
					Devices = card2.Devices.Where(((UsbDevice Device, int Depth) _, int i) => keep.Contains(i)).ToList()
				};
				card.Rows.AddRange(card2.Rows);
				card.Warnings.AddRange(card2.Warnings);
				list.Add(card);
			}
		}
		return list;
		bool Matches(UsbDevice d)
		{
			return new string[5]
			{
				d.Name,
				d.Vendor ?? "",
				d.TypeLabel ?? "",
				d.Serial ?? "",
				d.UsbIds ?? ""
			}.Any((string s) => s.Contains(needle, StringComparison.OrdinalIgnoreCase));
		}
	}

	public static List<(string Title, List<(string Label, string Value)> Rows)> Inspector(UsbDevice device)
	{
		List<(string, List<(string, string)>)> list = new List<(string, List<(string, string)>)>();
		List<(string, string)> list2 = new List<(string, string)>();
		int? maxPowerMilliamps = device.MaxPowerMilliamps;
		if (maxPowerMilliamps.HasValue)
		{
			int valueOrDefault = maxPowerMilliamps.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				list2.Add(("Asks for", $"{valueOrDefault} mA at 5 V ({(double)(valueOrDefault * 5) / 1000.0:0.0} W, allocated, not measured)"));
				goto IL_00be;
			}
		}
		if (device.MaxPowerMilliamps == 0)
		{
			list2.Add(("Asks for", "Nothing from the port: it has its own supply"));
		}
		goto IL_00be;
		IL_00be:
		if (device.SelfPowered == true)
		{
			list2.Add(("Supply", "Self-powered"));
		}
		if (device.IsHub)
		{
			bool? hubBusPowered = device.HubBusPowered;
			if (hubBusPowered.HasValue)
			{
				bool valueOrDefault2 = hubBusPowered == true;
				list2.Add(("Hub", valueOrDefault2 ? "Bus-powered: shares what its upstream port gives it" : "Self-powered: has its own supply"));
			}
			maxPowerMilliamps = device.DownstreamMilliamps;
			if (maxPowerMilliamps.HasValue)
			{
				int valueOrDefault3 = maxPowerMilliamps.GetValueOrDefault();
				list2.Add(("Downstream", $"{valueOrDefault3} mA asked for by what is plugged into it"));
			}
		}
		if (device.Status == ConnectionStatus.DeviceNotEnoughPower)
		{
			list2.Add(("Shortfall", "Asked for more than the port can give"));
		}
		if (list2.Count == 0)
		{
			list2.Add(("Power", "Not reported"));
		}
		list.Add(("Power", list2));
		List<(string, string)> list3 = new List<(string, string)>();
		string speedDescription = device.SpeedDescription;
		if (speedDescription != null)
		{
			list3.Add(("Speed", speedDescription));
		}
		string version = device.Version;
		if (version != null)
		{
			list3.Add(("Version", version));
		}
		double? declaredMbps = device.DeclaredMbps;
		if (declaredMbps.HasValue)
		{
			double valueOrDefault4 = declaredMbps.GetValueOrDefault();
			list3.Add(("Declares", Format.Rate(valueOrDefault4)));
		}
		if (device.AltModes.Count > 0)
		{
			list3.Add(("Alt modes", string.Join(", ", device.AltModes.Select((AltModeInfo m) => m.Name + " (" + m.StateText + ")"))));
		}
		string altModeFailure = device.AltModeFailure;
		if (altModeFailure != null)
		{
			list3.Add(("Alt mode", altModeFailure));
		}
		string verdict = device.Verdict;
		if (verdict != null)
		{
			list3.Add(("Why slower", verdict));
		}
		if (device.MergedHalves)
		{
			list3.Add(("Halves", "USB 3 and USB 2 hubs, shown as one"));
		}
		if (list3.Count > 0)
		{
			list.Add(("Link", list3));
		}
		List<(string, string)> list4 = new List<(string, string)>();
		string vendor = device.Vendor;
		if (vendor != null)
		{
			list4.Add(("Vendor", device.VendorFromTable ? (vendor + " (from its USB vendor ID)") : vendor));
		}
		string usbIds = device.UsbIds;
		if (usbIds != null)
		{
			list4.Add(("VID:PID", usbIds));
		}
		string serial = device.Serial;
		if (serial != null)
		{
			list4.Add(("Serial", Format.MiddleTruncated(serial, 28)));
		}
		string text = Classifier.InterfaceSummary(device);
		if (text != null)
		{
			list4.Add(("Interfaces", text));
		}
		string pnpClass = device.PnpClass;
		if (pnpClass != null)
		{
			list4.Add(("Windows class", (device.Service != null) ? (pnpClass + " (" + device.Service + ")") : pnpClass));
		}
		string problemText = device.ProblemText;
		if (problemText != null)
		{
			list4.Add(("Problem", problemText));
		}
		if (list4.Count > 0)
		{
			list.Add(("Identity", list4));
		}
		return list;
	}
}
