using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core.Report;

public static class SelfTest
{
	public static int Run(TextWriter output)
	{
		int passed = 0;
		int failed = 0;
		Guard("formatting", delegate
		{
			Check("bcdUSB 0x0320 reads USB 3.2", Format.UsbVersion(800) == "USB 3.2", Format.UsbVersion(800));
			Check("bcdUSB 0x0201 keeps its leading zero", Format.UsbVersion(513) == "USB 2.01", Format.UsbVersion(513));
			Check("bcdUSB 0x0210 reads USB 2.1", Format.UsbVersion(528) == "USB 2.1", Format.UsbVersion(528));
			Check("480 Mbps", Format.Rate(480.0) == "480 Mbps", Format.Rate(480.0));
			Check("5 Gbps", Format.Rate(5000.0) == "5 Gbps", Format.Rate(5000.0));
			Check("1.5 Mbps", Format.Rate(1.5) == "1.5 Mbps", Format.Rate(1.5));
			Check("durations", Format.Duration(304) == "5 h 4 min" && Format.Duration(42) == "42 min");
			Check("serials keep both ends", Format.MiddleTruncated("4C530001230819115432ABCDEFGH", 12) == "4C530…CDEFGH", Format.MiddleTruncated("4C530001230819115432ABCDEFGH", 12));
		});
		Guard("configuration descriptor", delegate
		{
			ConfigInfo configInfo = ConfigInfo.Parse(new byte[32]
			{
				9, 2, 32, 0, 1, 1, 0, 192, 50, 9,
				4, 0, 0, 2, 8, 6, 80, 0, 7, 5,
				129, 2, 0, 2, 0, 7, 5, 2, 2, 0,
				2, 0
			});
			Check("config parses", configInfo != null);
			Check("bMaxPower is 2 mA units on USB 2", configInfo != null && configInfo.MaxPowerMilliamps(superSpeed: false) == 100, configInfo?.MaxPowerMilliamps(superSpeed: false).ToString());
			Check("bMaxPower is 8 mA units on SuperSpeed", configInfo != null && configInfo.MaxPowerMilliamps(superSpeed: true) == 400);
			Check("self-powered bit", configInfo?.SelfPowered ?? false);
			UsbInterfaceInfo usbInterfaceInfo = configInfo?.Interfaces.SingleOrDefault();
			Check("mass storage interface found", (object)usbInterfaceInfo != null && usbInterfaceInfo.Class == 8 && usbInterfaceInfo.Protocol == 80);
		});
		Guard("BOS descriptor", delegate
		{
			List<byte> list = new List<byte> { 5, 15, 0, 0, 4 };
			list.AddRange(new byte[7] { 7, 16, 2, 6, 0, 0, 0 });
			list.AddRange(new byte[10] { 10, 16, 3, 0, 14, 0, 1, 10, 255, 7 });
			list.AddRange(new byte[12]
			{
				20, 16, 10, 0, 1, 0, 0, 0, 0, 17,
				0, 0
			});
			list.AddRange(BitConverter.GetBytes(671792u));
			list.AddRange(BitConverter.GetBytes(671920u));
			Guid value = Guid.NewGuid();
			list.AddRange(new byte[4] { 20, 16, 4, 0 });
			list.AddRange(value.ToByteArray());
			list[2] = (byte)list.Count;
			BosInfo bosInfo = BosInfo.Parse(list.ToArray());
			Check("BOS parses", bosInfo != null);
			Check("USB 2.0 extension LPM", bosInfo?.Usb2Lpm ?? false);
			Check("SuperSpeed declared", bosInfo?.DeclaresSuperSpeed ?? false);
			Check("SuperSpeedPlus declared", bosInfo?.DeclaresSuperSpeedPlus ?? false);
			Check("10 Gbps lane rate decoded", bosInfo != null && bosInfo.DeclaredMbps.GetValueOrDefault() == 10000.0, bosInfo?.DeclaredMbps?.ToString());
			Check("minimum lanes decoded", bosInfo != null && bosInfo.MinRxLanes == 1 && bosInfo != null && bosInfo.MinTxLanes == 1);
			Check("container ID", bosInfo != null && bosInfo.ContainerId == value);
			SublinkSpeed sublinkSpeed = SublinkSpeed.Decode(671920u);
			Check("sublink direction bit", sublinkSpeed.Transmit && sublinkSpeed.Protocol == 1 && sublinkSpeed.Exponent == 3 && sublinkSpeed.Mantissa == 10);
		});
		Guard("Billboard", delegate
		{
			BillboardInfo billboardInfo = BosInfo.ParseBillboard(new byte[52]
			{
				52, 16, 13, 0, 2, 0, 0, 0, 11, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				33, 1, 1, 0, 1, 255, 0, 0, 135, 128,
				1, 0
			});
			Check("two alternate modes", billboardInfo.Modes.Count == 2);
			Check("DisplayPort SVID named", billboardInfo.Modes[0].Name == "DisplayPort");
			Check("running mode reported", billboardInfo.Running == "DisplayPort", billboardInfo.Running);
			string failure = billboardInfo.Failure;
			Check("failed mode explained", failure != null && failure.Contains("Thunderbolt tried and failed") && billboardInfo.Failure.Contains("not enough power"), billboardInfo.Failure);
			Check("billboard version", billboardInfo.Version == 289);
		});
		Guard("string descriptor", delegate
		{
			string text = "Kingston";
			List<byte> list = new List<byte>
			{
				(byte)(2 + 2 * text.Length),
				3
			};
			list.AddRange(Encoding.Unicode.GetBytes(text));
			Check("UTF-16 string", UsbStrings.Parse(list.ToArray()) == text);
			Check("not a string descriptor", UsbStrings.Parse(new byte[4] { 4, 2, 65, 0 }) == null);
		});
		Guard("link verdicts", delegate
		{
			UsbController controller = new UsbController
			{
				Name = "test"
			};
			UsbConnector connector = new UsbConnector
			{
				Controller = controller,
				IsRoot = true,
				Port = 1,
				SuperSpeedCapable = true,
				TypeC = false
			};
			UsbConnector connector2 = new UsbConnector
			{
				Controller = controller,
				IsRoot = true,
				Port = 2,
				SuperSpeedCapable = false
			};
			UsbDevice device = new UsbDevice
			{
				Name = "Drive",
				Status = ConnectionStatus.DeviceConnected,
				SpeedMbps = 480.0,
				SuperSpeedCapable = true
			};
			Check("SuperSpeed device on a SuperSpeed port at 480 blames the path", LinkVerdict.Explain(device, connector, null)?.Contains("met at USB 2.0") ?? false);
			Check("SuperSpeed device on a USB 2.0 port says so", LinkVerdict.Explain(device, connector2, null)?.Contains("USB 2.0 only") ?? false);
			UsbDevice device2 = new UsbDevice
			{
				Name = "SSD",
				Status = ConnectionStatus.DeviceConnected,
				SpeedMbps = 5000.0,
				SuperSpeedCapable = true,
				SuperSpeedPlusCapable = true,
				OperatingSuperSpeed = true,
				DeclaredMbps = 10000.0
			};
			Check("10 Gbps device at 5 Gbps", LinkVerdict.Explain(device2, connector, null)?.Contains("came up at 5 Gbps") ?? false);
			UsbDevice device3 = new UsbDevice
			{
				Name = "Mouse",
				Status = ConnectionStatus.DeviceConnected,
				SpeedMbps = 12.0
			};
			Check("a USB 2 device at full speed is not slow", LinkVerdict.Explain(device3, connector, null) == null);
			UsbConnector connector3 = new UsbConnector
			{
				Controller = controller,
				IsRoot = true,
				Port = 3,
				SuperSpeedCapable = true,
				TypeC = true
			};
			Check("USB-C verdict mentions DisplayPort lanes", LinkVerdict.Explain(device, connector3, null)?.Contains("DisplayPort") ?? false);
		});
		Guard("displays", delegate
		{
			DisplayInfo displayInfo = new DisplayInfo
			{
				OutputTechnology = 5,
				PixelRate = 533250000uL,
				BitsPerChannel = 10,
				ColorEncoding = 0
			};
			Check("4K60 10-bit RGB data rate", Math.Abs(displayInfo.DataRateGbps.GetValueOrDefault() - 15.9975) < 0.01, displayInfo.DataRateGbps?.ToString());
			Check("over HDMI it exceeds HDMI 2.0", displayInfo.CompressionVerdict?.Contains("HDMI 2.1 FRL") ?? false, displayInfo.CompressionVerdict);
			DisplayInfo displayInfo2 = new DisplayInfo
			{
				OutputTechnology = 10,
				PixelRate = 533250000uL,
				BitsPerChannel = 10,
				ColorEncoding = 0
			};
			Check("under DP 1.4 proves nothing", displayInfo2.CompressionVerdict == null);
			DisplayInfo displayInfo3 = new DisplayInfo
			{
				OutputTechnology = 18,
				PixelRate = 938250000uL,
				BitsPerChannel = 10,
				ColorEncoding = 0
			};
			Check("5K 10-bit over a USB4 tunnel exceeds DP 1.4", displayInfo3.CompressionVerdict?.Contains("DisplayPort 2.x, or compressed") ?? false, displayInfo3.CompressionVerdict);
			Check("4:2:0 halves the bits", Math.Abs(new DisplayInfo
			{
				PixelRate = 1000000000uL,
				BitsPerChannel = 8,
				ColorEncoding = 3
			}.DataRateGbps.GetValueOrDefault() - 12.0) < 0.001);
			Check("EDID manufacturer either byte order", DisplayReader.PnpId(44048) == "DEL" && DisplayReader.PnpId(4268) == "DEL");
		});
		Guard("throttling", delegate
		{
			ThrottleSnapshot throttleSnapshot = new ThrottleSnapshot
			{
				BusyPercent = 90.0,
				AchievedMHz = 2900.0,
				CeilingMHz = 4900.0
			};
			Check("busy and far under the ceiling is heavy", throttleSnapshot.Level == ThrottleLevel.Heavy, throttleSnapshot.Level.ToString());
			ThrottleSnapshot throttleSnapshot2 = new ThrottleSnapshot
			{
				BusyPercent = 10.0,
				AchievedMHz = 800.0,
				CeilingMHz = 4900.0
			};
			Check("idle and low is not throttled", throttleSnapshot2.Level == ThrottleLevel.None);
			ThrottleSnapshot throttleSnapshot3 = new ThrottleSnapshot
			{
				BusyPercent = 100.0,
				AchievedMHz = 4600.0,
				CeilingMHz = 4900.0
			};
			Check("all-core turbo is not throttled", throttleSnapshot3.Level == ThrottleLevel.None);
			ThrottleSnapshot throttleSnapshot4 = new ThrottleSnapshot
			{
				BusyPercent = 5.0,
				PerformanceLimitPercent = 80.0
			};
			Check("a Windows performance limit counts", throttleSnapshot4.Level == ThrottleLevel.Moderate);
			ThrottleSnapshot throttleSnapshot5 = new ThrottleSnapshot();
			int num = 1;
			List<ThermalZone> list = new List<ThermalZone>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<ThermalZone> span = CollectionsMarshal.AsSpan(list);
			int index = 0;
			span[index] = new ThermalZone
			{
				Name = "tz",
				PassiveLimitPercent = 60.0,
				TemperatureC = 97.0
			};
			throttleSnapshot5.Zones = list;
			ThrottleSnapshot throttleSnapshot6 = throttleSnapshot5;
			Check("a passive thermal limit is heavy", throttleSnapshot6.Level == ThrottleLevel.Heavy && throttleSnapshot6.HeatIsLimiting);
		});
		Guard("USB4 rundown", delegate
		{
			Usb4Rundown usb4Rundown = new Usb4Rundown();
			int num = 2;
			List<Usb4Rundown.RundownRouter> list = new List<Usb4Rundown.RundownRouter>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<Usb4Rundown.RundownRouter> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = new Usb4Rundown.RundownRouter
			{
				DomainId = 0u,
				TopologyId = "00-00-00-00-00-00-00",
				InstancePath = "PCI\\HOST"
			};
			num2++;
			span[num2] = new Usb4Rundown.RundownRouter
			{
				DomainId = 0u,
				TopologyId = "01-00-00-00-00-00-00",
				InstancePath = "USB4\\DOCK",
				VendorName = "CalDigit",
				ModelName = "TS4",
				Firmware = 42u
			};
			usb4Rundown.Routers = list;
			num2 = 1;
			List<Usb4Rundown.RundownPort> list2 = new List<Usb4Rundown.RundownPort>(num2);
			CollectionsMarshal.SetCount(list2, num2);
			Span<Usb4Rundown.RundownPort> span2 = CollectionsMarshal.AsSpan(list2);
			num = 0;
			span2[num] = new Usb4Rundown.RundownPort
			{
				DomainId = 0u,
				TopologyId = "00-00-00-00-00-00-00",
				IsDfp = true,
				DownstreamTopologyId = "01-00-00-00-00-00-00",
				CurrentLinkSpeed = 4,
				NegotiatedLinkWidth = 2,
				SupportedLinkSpeeds = 12,
				AdapterState = 2,
				LaneBonded = true
			};
			usb4Rundown.Ports = list2;
			num = 4;
			List<Usb4Rundown.RundownAdapter> list3 = new List<Usb4Rundown.RundownAdapter>(num);
			CollectionsMarshal.SetCount(list3, num);
			Span<Usb4Rundown.RundownAdapter> span3 = CollectionsMarshal.AsSpan(list3);
			num2 = 0;
			span3[num2] = new Usb4Rundown.RundownAdapter
			{
				Kind = "PCIe",
				DomainId = 0u,
				TopologyId = "01-00-00-00-00-00-00",
				IsDownstream = false,
				IsTunneled = true
			};
			num2++;
			span3[num2] = new Usb4Rundown.RundownAdapter
			{
				Kind = "USB3",
				DomainId = 0u,
				TopologyId = "01-00-00-00-00-00-00",
				IsDownstream = false,
				IsTunneled = true,
				ActualLinkRate = 0
			};
			num2++;
			span3[num2] = new Usb4Rundown.RundownAdapter
			{
				Kind = "DP",
				DomainId = 0u,
				TopologyId = "01-00-00-00-00-00-00",
				AdapterNumber = 10,
				IsDpOut = true,
				IsTunneled = true,
				MaxLinkRate = 3,
				MaxLinkCount = 2
			};
			num2++;
			span3[num2] = new Usb4Rundown.RundownAdapter
			{
				Kind = "DP",
				DomainId = 0u,
				TopologyId = "01-00-00-00-00-00-00",
				AdapterNumber = 11,
				IsDpOut = true,
				IsTunneled = false,
				MaxLinkRate = 3,
				MaxLinkCount = 2
			};
			usb4Rundown.Adapters = list3;
			RouterLink routerLink = usb4Rundown.Describe(usb4Rundown.Routers[1]);
			Check("Gen 3 × 2 lanes is 40 Gbps", routerLink.TotalGbps.GetValueOrDefault() == 40.0 && routerLink.Speed == "Gen 3" && routerLink.Width == "2 lanes", routerLink.Summary);
			Check("link state decoded", routerLink.State == "active (CL0)", routerLink.State);
			Check("tunnels named, idle ones admitted", routerLink.TunnelSummary == "PCIe, USB 3 (10 Gbps), DisplayPort 0 (up to HBR3 × 4) (DisplayPort 1 offered, not running)", routerLink.TunnelSummary);
			Check("supported speeds", Usb4Rundown.SupportedSpeeds(12) == "Gen 2, Gen 3");
			Usb4Router usb4Router = new Usb4Router
			{
				InstanceId = "USB4\\DOCK",
				Name = "USB4 Device Router"
			};
			usb4Router.Link = routerLink;
			Check("router named from its DROM", usb4Router.DisplayName == "CalDigit TS4", usb4Router.DisplayName);
		});
		Guard("search keeps the path to a match", delegate
		{
			UsbDevice usbDevice = new UsbDevice
			{
				Name = "Hub",
				IsHub = true
			};
			UsbDevice item = new UsbDevice
			{
				Name = "Card reader"
			};
			UsbDevice item2 = new UsbDevice
			{
				Name = "Kingston DataTraveler"
			};
			Card obj = new Card
			{
				Id = "c",
				Title = "Dock"
			};
			int num = 3;
			List<(UsbDevice, int)> list = new List<(UsbDevice, int)>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<(UsbDevice, int)> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = (usbDevice, 0);
			num2++;
			span[num2] = (item, 1);
			num2++;
			span[num2] = (item2, 1);
			obj.Devices = list;
			Card card = obj;
			num2 = 1;
			List<Card> list2 = new List<Card>(num2);
			CollectionsMarshal.SetCount(list2, num2);
			Span<Card> span2 = CollectionsMarshal.AsSpan(list2);
			num = 0;
			span2[num] = card;
			List<Card> list3 = CardBuilder.Filter(list2, "kingston");
			Check("match kept with its hub", list3.Count == 1 && list3[0].Devices.Count == 2 && list3[0].Devices[0].Device == usbDevice);
		});
		output.WriteLine();
		output.WriteLine($"{passed} passed, {failed} failed");
		return (failed != 0) ? 1 : 0;
		void Check(string name, bool ok, string? detail = null)
		{
			if (ok)
			{
				passed++;
			}
			else
			{
				failed++;
			}
			output.WriteLine((ok ? "pass" : "FAIL") + "  " + name + ((!ok && detail != null) ? ("  (" + detail + ")") : ""));
		}
		void Guard(string name, Action body)
		{
			try
			{
				body();
			}
			catch (Exception ex)
			{
				Check(name, ok: false, ex.GetType().Name + ": " + ex.Message);
			}
		}
	}
}
