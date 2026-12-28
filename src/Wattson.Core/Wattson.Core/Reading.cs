using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core;

public sealed class Reading
{
	public DateTime At { get; set; } = DateTime.Now;

	public PowerSnapshot Power { get; set; } = new PowerSnapshot();

	public ThrottleSnapshot? Cpu { get; set; }

	public PowerModeState? Mode { get; set; }

	public UsbScan Usb { get; set; } = new UsbScan();

	public Usb4Scan Usb4 { get; set; } = new Usb4Scan();

	public List<DisplayInfo> Displays { get; set; } = new List<DisplayInfo>();

	public List<VolumeInfo> Volumes { get; set; } = new List<VolumeInfo>();

	public string? PortSummary
	{
		get
		{
			List<string> list = new List<string>();
			List<Usb4Router> list2 = Usb4.Roots.Where((Usb4Router r) => r.Kind != RouterKind.Other).ToList();
			if (list2.Count > 0)
			{
				string text = list2.Select((Usb4Router r) => r.Link?.Supported).FirstOrDefault((string s) => s != null);
				list.Add(list2.Any((Usb4Router r) => r.Kind == RouterKind.HostRouter) ? ("USB4" + ((text != null) ? (" (" + text + ")") : "")) : "Thunderbolt 3");
			}
			if (Usb.Controllers.Any((UsbController c) => c.HasSuperSpeedPorts))
			{
				list.Add("USB 3");
			}
			else if (Usb.Controllers.Count > 0)
			{
				list.Add("USB 2.0");
			}
			if (Usb.Controllers.Any((UsbController c) => c.HasTypeCPorts))
			{
				list.Add("USB-C ports");
			}
			if (list.Count != 0)
			{
				return "This PC: " + string.Join(" · ", list);
			}
			return null;
		}
	}

	public static Reading Take(bool readDescriptors = true)
	{
		using PowerReader powerReader = new PowerReader();
		powerReader.Read();
		using ThrottleReader throttleReader = new ThrottleReader();
		Thread.Sleep(1000);
		PowerSnapshot powerSnapshot = powerReader.Read();
		ThrottleSnapshot cpu = (throttleReader.IsSupported ? throttleReader.Read() : null);
		UsbScan usbScan = UsbScanner.Scan(readDescriptors);
		powerSnapshot.UsbBusWatts = ComputeUsbBusWatts(usbScan);
		List<DisplayInfo> list = DisplayReader.Read();
		Usb4Scan usb4Scan = Usb4Scanner.Scan(usbScan.Controllers, Usb4Rundown.Load(Usb4Rundown.FilePath));
		usb4Scan.DisplayTunnels = list.Count((DisplayInfo d) => d.IsUsb4Tunnel);
		return new Reading
		{
			Power = powerSnapshot,
			Cpu = cpu,
			Mode = PowerModeControl.Read(),
			Usb = usbScan,
			Usb4 = usb4Scan,
			Displays = list,
			Volumes = VolumeReader.Read()
		};
	}

	public static double ComputeUsbBusWatts(UsbScan? usb)
	{
		if (usb == null)
		{
			return 0.0;
		}
		return Math.Round((from d in usb.AllDevices
			where (d.Connector == null || d.Connector.UserConnectable) && (!d.IsHub || d.HubBusPowered == true) && d.MaxPowerMilliamps.HasValue && d.MaxPowerMilliamps.Value > 0
			select (double)d.MaxPowerMilliamps.Value * 5.0 / 1000.0).Sum(), 2);
	}

	public List<VolumeInfo> VolumesOn(UsbDevice device)
	{
		return Volumes.Where((VolumeInfo v) => v.MountPoints.Count > 0 && v.LivesOn(device.InstanceId) && !device.Children.SelectMany((UsbDevice c) => c.Flatten()).Any(((UsbDevice Device, int Depth) c) => v.LivesOn(c.Device.InstanceId))).ToList();
	}
}
