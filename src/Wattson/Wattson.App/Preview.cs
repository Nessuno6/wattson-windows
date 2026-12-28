using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Wattson.Core;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.App;

internal static class Preview
{
	public static int Run(string folder)
	{
		Directory.CreateDirectory(folder);
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
		AppModel model = new AppModel();
		try
		{
			Pump(() => model.Reading.Usb.Controllers.Count > 0, TimeSpan.FromSeconds(8L));
			model.IsPresented = true;
			Pump(() => false, TimeSpan.FromSeconds(3L));
			using PanelForm panelForm = new PanelForm(model);
			Save(panelForm.RenderPreview(dark: false, expand: false), Path.Combine(folder, "panel-real-light.png"));
			Save(panelForm.RenderPreview(dark: true, expand: true), Path.Combine(folder, "panel-real-dark-expanded.png"));
			model.Freeze(SimulatedLaptop(), SimulatedHistory());
			Save(panelForm.RenderPreview(dark: false, expand: false), Path.Combine(folder, "panel-laptop-light.png"));
			Save(panelForm.RenderPreview(dark: true, expand: true), Path.Combine(folder, "panel-laptop-dark-expanded.png"));
			using (SettingsForm settingsForm = new SettingsForm(model)
			{
				StartPosition = FormStartPosition.Manual,
				Location = new Point(-5000, 0)
			})
			{
				settingsForm.Show();
				Pump(() => false, TimeSpan.FromMilliseconds(600L, 0L));
				using Bitmap bitmap = new Bitmap(settingsForm.Width, settingsForm.Height);
				settingsForm.DrawToBitmap(bitmap, new Rectangle(0, 0, settingsForm.Width, settingsForm.Height));
				bitmap.Save(Path.Combine(folder, "settings.png"), ImageFormat.Png);
				settingsForm.Close();
			}
			SaveIcons(Path.Combine(folder, "tray-icons.png"));
			SaveGlyphs(Path.Combine(folder, "glyphs.png"));
			Console.WriteLine(folder);
			return 0;
		}
		finally
		{
			if (model != null)
			{
				((IDisposable)model).Dispose();
			}
		}
	}

	private static void Pump(Func<bool> done, TimeSpan limit)
	{
		DateTime utcNow = DateTime.UtcNow;
		while (DateTime.UtcNow - utcNow < limit && !done())
		{
			Application.DoEvents();
			Thread.Sleep(30);
		}
	}

	private static void Save(Bitmap bitmap, string path)
	{
		bitmap.Save(path, ImageFormat.Png);
		bitmap.Dispose();
	}

	private static void SaveIcons(string path)
	{
		(string, Func<Icon>)[] array = new(string, Func<Icon>)[10]
		{
			("78%", () => TrayIcons.Battery(new TrayIcons.BatteryLook(78, Charging: false, Saver: false, Low: false))),
			("61% charging", () => TrayIcons.Battery(new TrayIcons.BatteryLook(61, Charging: true, Saver: false, Low: false))),
			("35% saver", () => TrayIcons.Battery(new TrayIcons.BatteryLook(35, Charging: false, Saver: true, Low: false))),
			("7%", () => TrayIcons.Battery(new TrayIcons.BatteryLook(7, Charging: false, Saver: false, Low: true))),
			("watts 45", () => TrayIcons.Number("45")),
			("watts 9.5", () => TrayIcons.Number("9.5")),
			("flow -12", () => TrayIcons.Number("-12")),
			("100", () => TrayIcons.Number("100")),
			("10G", () => TrayIcons.Number("10G")),
			("plug", () => TrayIcons.Glyph("\ue83e"))
		};
		int width = NativeUi.SmallIconSize.Width;
		int num = width * 4 + 16;
		using Bitmap bitmap = new Bitmap(num * array.Length, num * 2);
		using Graphics graphics = Graphics.FromImage(bitmap);
		graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
		graphics.PixelOffsetMode = PixelOffsetMode.Half;
		graphics.FillRectangle(Brushes.WhiteSmoke, 0, 0, bitmap.Width, num);
		graphics.FillRectangle(new SolidBrush(Color.FromArgb(32, 32, 32)), 0, num, bitmap.Width, num);
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			using Icon icon = array[num2].Item2();
			using Bitmap image = icon.ToBitmap();
			graphics.DrawImage(image, num2 * num + 4, 4, width, width);
			graphics.DrawImage(image, num2 * num + 8 + width, 4, width * 3, width * 3);
			graphics.DrawImage(image, num2 * num + 4, num + 4, width, width);
			graphics.DrawImage(image, num2 * num + 8 + width, num + 4, width * 3, width * 3);
		}
		bitmap.Save(path, ImageFormat.Png);
	}

	private static void SaveGlyphs(string path)
	{
		int[] array = new int[70]
		{
			59534, 60834, 59377, 59736, 59575, 59449, 59380, 59239, 59170, 59237,
			59746, 59626, 59717, 59455, 59454, 59472, 59138, 59322, 59149, 59150,
			59169, 59448, 59427, 59928, 59850, 60490, 60426, 59368, 59155, 59180,
			59250, 59767, 59765, 60619, 59582, 60320, 60341, 60330, 59798, 60897,
			61667, 59893, 59384, 59139, 59140, 60421, 59530, 63226, 59865, 59596,
			59375, 57811, 59563, 59742, 59770, 60836, 59633, 60551, 59747, 59388,
			59679, 59891, 59152, 59331, 59809, 59607, 60042, 59407, 61996, 59631
		};
		int num = (array.Length + 10 - 1) / 10;
		using Bitmap bitmap = new Bitmap(640, 64 * num, PixelFormat.Format24bppRgb);
		using Graphics graphics = Graphics.FromImage(bitmap);
		graphics.Clear(Color.White);
		using Font font = new Font(Theme.IconFamily, 24f, GraphicsUnit.Pixel);
		using Font font2 = new Font("Segoe UI", 10f, GraphicsUnit.Pixel);
		for (int i = 0; i < array.Length; i++)
		{
			int x = i % 10 * 64;
			int num2 = i / 10 * 64;
			TextRenderer.DrawText(graphics, ((char)array[i]).ToString(), font, new Rectangle(x, num2 + 4, 64, 36), Color.Black, TextFormatFlags.HorizontalCenter);
			TextRenderer.DrawText(graphics, array[i].ToString("X4"), font2, new Rectangle(x, num2 + 44, 64, 16), Color.DimGray, TextFormatFlags.HorizontalCenter);
		}
		bitmap.Save(path, ImageFormat.Png);
	}

	private static IEnumerable<PowerSample> SimulatedHistory()
	{
		DateTime dateTime = DateTime.Now.AddSeconds(-150.0);
		for (int i = 0; i < 150; i++)
		{
			double watts = 38.0 + 9.0 * Math.Sin((double)i / 9.0) + 6.0 * Math.Sin((double)i / 2.3) + (double)((i > 100) ? 12 : 0);
			yield return new PowerSample(dateTime.AddSeconds(i), watts, FromBattery: false);
		}
	}

	private static Reading SimulatedLaptop()
	{
		PowerSnapshot obj = new PowerSnapshot
		{
			AcOnline = true,
			HasBattery = true,
			BatteryPercent = 78,
			BatteryCharging = true,
			BatteryWatts = 23.41,
			BatteryVolts = 16.812,
			RemainingWh = 54.1,
			FullWh = 69.3,
			DesignWh = 72.0,
			MinutesToFull = 38
		};
		int num = 1;
		List<BatteryInfo> list = new List<BatteryInfo>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<BatteryInfo> span = CollectionsMarshal.AsSpan(list);
		int index = 0;
		span[index] = new BatteryInfo
		{
			Name = "DELL M59JH3",
			Manufacturer = "SMP",
			Chemistry = "Lithium polymer",
			CycleCount = 212u,
			TemperatureC = 31.2,
			DesignedCapacity = 72000u,
			FullChargedCapacity = 69300u,
			Serial = "4182",
			ManufactureDate = new DateOnly(2024, 3, 11)
		};
		obj.Batteries = list;
		obj.Meters = new EnergyMeter.Reading
		{
			PackageWatts = 18.24,
			CoresWatts = 14.9,
			GraphicsWatts = 1.2,
			MemoryWatts = 1.07,
			Meters = new Dictionary<string, double> { ["RAPL_Package0_PKG"] = 18.24 }
		};
		PowerSnapshot power = obj;
		ThrottleSnapshot obj2 = new ThrottleSnapshot
		{
			CpuName = "13th Gen Intel(R) Core(TM) i7-1365U",
			AchievedMHz = 2980.0,
			CeilingMHz = 5200.0,
			BaseMHz = 1800.0,
			BusyPercent = 72.0,
			PerformanceLimitPercent = 100.0
		};
		index = 1;
		List<ThermalZone> list2 = new List<ThermalZone>(index);
		CollectionsMarshal.SetCount(list2, index);
		Span<ThermalZone> span2 = CollectionsMarshal.AsSpan(list2);
		num = 0;
		span2[num] = new ThermalZone
		{
			Name = "\\_TZ.TZ01",
			TemperatureC = 91.0,
			PassiveLimitPercent = 82.0
		};
		obj2.Zones = list2;
		ThrottleSnapshot cpu = obj2;
		PowerModeState mode = new PowerModeState
		{
			Scheme = PowerModeControl.BalancedScheme,
			SchemeName = "Balanced",
			OverlayAvailable = true,
			Overlay = Overlay.Balanced,
			EnergySaverThresholdDc = 30u
		};
		UsbController usbController = new UsbController
		{
			InstanceId = "PCI\\VEN_8086&DEV_A71E",
			Name = "Intel(R) USB 3.20 eXtensible Host Controller - 1.20 (Microsoft)",
			RootPortCount = 12,
			HasSuperSpeedPorts = true,
			HasTypeCPorts = true,
			Usb4HostRouter = "USB4 Host Router"
		};
		UsbConnector usbConnector = new UsbConnector
		{
			Controller = usbController,
			IsRoot = true,
			Port = 2,
			CompanionPort = 10,
			TypeC = true,
			UserConnectable = true,
			SuperSpeedCapable = true
		};
		UsbDevice usbDevice = new UsbDevice
		{
			Id = "USB\\VID_2109&PID_0822\\1",
			InstanceId = "USB\\VID_2109&PID_0822\\1",
			Name = "USB3.1 Hub",
			Vendor = "VIA Labs, Inc.",
			VendorId = 8457,
			ProductId = 2082,
			BcdUsb = 800,
			SpeedMbps = 10000.0,
			OperatingSuperSpeed = true,
			OperatingSuperSpeedPlus = true,
			SuperSpeedCapable = true,
			SuperSpeedPlusCapable = true,
			IsHub = true,
			HubPorts = 4,
			HubBusPowered = false,
			MergedHalves = true,
			MaxPowerMilliamps = 0,
			Status = ConnectionStatus.DeviceConnected,
			Connector = usbConnector,
			PortLabel = usbConnector.Label,
			TypeLabel = "Hub"
		};
		UsbDevice usbDevice2 = new UsbDevice
		{
			Id = "USB\\VID_0BDA&PID_8156\\0001",
			InstanceId = "USB\\VID_0BDA&PID_8156\\0001",
			PersistentId = "0BDA:8156:0001",
			Name = "USB 10/100/1G/2.5G LAN",
			Vendor = "Realtek",
			VendorId = 3034,
			ProductId = 33110,
			BcdUsb = 800,
			Serial = "000001",
			SpeedMbps = 5000.0,
			OperatingSuperSpeed = true,
			SuperSpeedCapable = true,
			MaxPowerMilliamps = 352,
			Status = ConnectionStatus.DeviceConnected,
			TypeLabel = "Ethernet",
			Parent = usbDevice,
			Connector = usbConnector
		};
		UsbDevice usbDevice3 = new UsbDevice
		{
			Id = "USB\\VID_04E8&PID_4001\\S5TNNS0R",
			InstanceId = "USB\\VID_04E8&PID_4001\\S5TNNS0R",
			PersistentId = "04E8:4001:S5TNNS0R",
			Name = "Portable SSD T7",
			Vendor = "Samsung",
			VendorId = 1256,
			ProductId = 16385,
			BcdUsb = 528,
			Serial = "S5TNNS0R123456",
			SpeedMbps = 480.0,
			SuperSpeedCapable = true,
			SuperSpeedPlusCapable = true,
			DeclaredMbps = 10000.0,
			MaxPowerMilliamps = 500,
			Status = ConnectionStatus.DeviceConnected,
			TypeLabel = "Storage",
			Parent = usbDevice,
			Connector = usbConnector
		};
		UsbDevice usbDevice4 = new UsbDevice
		{
			Id = "USB\\VID_046D&PID_C548\\5&1",
			InstanceId = "USB\\VID_046D&PID_C548\\5&1",
			Name = "USB Receiver",
			Vendor = "Logitech",
			VendorId = 1133,
			ProductId = 50504,
			BcdUsb = 512,
			SpeedMbps = 12.0,
			MaxPowerMilliamps = 98,
			Status = ConnectionStatus.DeviceConnected,
			TypeLabel = "Keyboard",
			Parent = usbDevice,
			Connector = usbConnector
		};
		UsbConnector connector = new UsbConnector
		{
			Controller = usbController,
			IsRoot = false,
			Port = 3,
			SuperSpeedCapable = false
		};
		usbDevice3.Verdict = LinkVerdict.Explain(usbDevice3, connector, usbDevice);
		usbDevice.Children.AddRange(new UsbDevice[3] { usbDevice2, usbDevice3, usbDevice4 });
		usbConnector.Devices.Add(usbDevice);
		UsbConnector usbConnector2 = new UsbConnector
		{
			Controller = usbController,
			IsRoot = true,
			Port = 7,
			UserConnectable = false,
			SuperSpeedCapable = false
		};
		usbConnector2.Devices.Add(new UsbDevice
		{
			Id = "USB\\VID_0C45&PID_6730\\5&2",
			InstanceId = "USB\\VID_0C45&PID_6730\\5&2",
			Name = "Integrated Webcam",
			Vendor = "Microdia",
			VendorFromTable = true,
			VendorId = 3141,
			ProductId = 26416,
			BcdUsb = 513,
			SpeedMbps = 480.0,
			MaxPowerMilliamps = 500,
			Status = ConnectionStatus.DeviceConnected,
			TypeLabel = "Camera",
			Connector = usbConnector2
		});
		UsbScan usbScan = new UsbScan();
		num = 1;
		List<UsbController> list3 = new List<UsbController>(num);
		CollectionsMarshal.SetCount(list3, num);
		Span<UsbController> span3 = CollectionsMarshal.AsSpan(list3);
		index = 0;
		span3[index] = usbController;
		usbScan.Controllers = list3;
		index = 2;
		List<UsbConnector> list4 = new List<UsbConnector>(index);
		CollectionsMarshal.SetCount(list4, index);
		Span<UsbConnector> span4 = CollectionsMarshal.AsSpan(list4);
		num = 0;
		span4[num] = usbConnector;
		num++;
		span4[num] = usbConnector2;
		usbScan.Connectors = list4;
		UsbScan usb = usbScan;
		Usb4Rundown obj3 = new Usb4Rundown
		{
			CapturedAt = DateTime.Now.AddMinutes(-3.0),
			EventCount = 41
		};
		num = 2;
		List<Usb4Rundown.RundownRouter> list5 = new List<Usb4Rundown.RundownRouter>(num);
		CollectionsMarshal.SetCount(list5, num);
		Span<Usb4Rundown.RundownRouter> span5 = CollectionsMarshal.AsSpan(list5);
		index = 0;
		span5[index] = new Usb4Rundown.RundownRouter
		{
			TopologyId = "00-00-00-00-00-00-00",
			InstancePath = "PCI\\HOST"
		};
		index++;
		span5[index] = new Usb4Rundown.RundownRouter
		{
			TopologyId = "01-00-00-00-00-00-00",
			InstancePath = "USB4\\DOCK",
			VendorName = "CalDigit",
			ModelName = "TS4",
			Firmware = 42u
		};
		obj3.Routers = list5;
		index = 2;
		List<Usb4Rundown.RundownPort> list6 = new List<Usb4Rundown.RundownPort>(index);
		CollectionsMarshal.SetCount(list6, index);
		Span<Usb4Rundown.RundownPort> span6 = CollectionsMarshal.AsSpan(list6);
		num = 0;
		span6[num] = new Usb4Rundown.RundownPort
		{
			TopologyId = "00-00-00-00-00-00-00",
			IsDfp = true,
			DownstreamTopologyId = "01-00-00-00-00-00-00",
			SupportedLinkSpeeds = 12,
			CurrentLinkSpeed = 4,
			NegotiatedLinkWidth = 2,
			AdapterState = 2,
			LaneBonded = true
		};
		num++;
		span6[num] = new Usb4Rundown.RundownPort
		{
			TopologyId = "00-00-00-00-00-00-00",
			IsDfp = true,
			DownstreamTopologyId = "00-00-00-00-00-00-00",
			SupportedLinkSpeeds = 12
		};
		obj3.Ports = list6;
		num = 4;
		List<Usb4Rundown.RundownAdapter> list7 = new List<Usb4Rundown.RundownAdapter>(num);
		CollectionsMarshal.SetCount(list7, num);
		Span<Usb4Rundown.RundownAdapter> span7 = CollectionsMarshal.AsSpan(list7);
		index = 0;
		span7[index] = new Usb4Rundown.RundownAdapter
		{
			Kind = "PCIe",
			TopologyId = "01-00-00-00-00-00-00",
			IsTunneled = true
		};
		index++;
		span7[index] = new Usb4Rundown.RundownAdapter
		{
			Kind = "USB3",
			TopologyId = "01-00-00-00-00-00-00",
			IsTunneled = true
		};
		index++;
		span7[index] = new Usb4Rundown.RundownAdapter
		{
			Kind = "DP",
			TopologyId = "01-00-00-00-00-00-00",
			AdapterNumber = 10,
			IsDpOut = true,
			IsTunneled = true,
			MaxLinkRate = 3,
			MaxLinkCount = 2
		};
		index++;
		span7[index] = new Usb4Rundown.RundownAdapter
		{
			Kind = "DP",
			TopologyId = "01-00-00-00-00-00-00",
			AdapterNumber = 11,
			IsDpOut = true,
			IsTunneled = false,
			MaxLinkRate = 3,
			MaxLinkCount = 2
		};
		obj3.Adapters = list7;
		Usb4Rundown rundown = obj3;
		Usb4Router usb4Router = new Usb4Router
		{
			InstanceId = "PCI\\HOST",
			Name = "USB4 Host Router",
			Kind = RouterKind.HostRouter
		};
		usb4Router.Controllers.Add(usbController.Name);
		Usb4Router item = new Usb4Router
		{
			InstanceId = "USB4\\DOCK",
			Name = "USB4 Device Router",
			Kind = RouterKind.DeviceRouter
		};
		usb4Router.Children.Add(item);
		Usb4Scan usb4Scan = new Usb4Scan();
		index = 1;
		List<Usb4Router> list8 = new List<Usb4Router>(index);
		CollectionsMarshal.SetCount(list8, index);
		Span<Usb4Router> span8 = CollectionsMarshal.AsSpan(list8);
		num = 0;
		span8[num] = usb4Router;
		usb4Scan.Roots = list8;
		usb4Scan.DisplayTunnels = 1;
		Usb4Scan usb4Scan2 = usb4Scan;
		Usb4Scanner.Apply(usb4Scan2, rundown);
		List<DisplayInfo> displays = new List<DisplayInfo>
		{
			new DisplayInfo
			{
				Name = "DELL U2723QE",
				Manufacturer = "DEL",
				ProductCode = 17046,
				OutputTechnology = 18,
				Width = 3840,
				Height = 2160,
				RefreshHz = 60.0,
				TotalWidth = 4000,
				TotalHeight = 2222,
				PixelRate = 533250000uL,
				BitsPerChannel = 10,
				ColorEncoding = 0,
				HdrEnabled = false
			},
			new DisplayInfo
			{
				Name = "Built-in display",
				OutputTechnology = 11,
				Width = 1920,
				Height = 1200,
				RefreshHz = 60.0,
				PixelRate = 154000000uL,
				BitsPerChannel = 8
			}
		};
		List<VolumeInfo> list9 = new List<VolumeInfo>();
		VolumeInfo volumeInfo = new VolumeInfo
		{
			VolumeName = "\\\\?\\Volume{T7}\\"
		};
		num = 1;
		List<string> list10 = new List<string>(num);
		CollectionsMarshal.SetCount(list10, num);
		Span<string> span9 = CollectionsMarshal.AsSpan(list10);
		index = 0;
		span9[index] = "E:\\";
		volumeInfo.MountPoints = list10;
		volumeInfo.Label = "T7";
		volumeInfo.FileSystem = "exFAT";
		volumeInfo.TotalBytes = 1000202043392uL;
		volumeInfo.FreeBytes = 612384002048uL;
		index = 1;
		List<string> list11 = new List<string>(index);
		CollectionsMarshal.SetCount(list11, index);
		span9 = CollectionsMarshal.AsSpan(list11);
		num = 0;
		span9[num] = usbDevice3.InstanceId;
		volumeInfo.Ancestry = list11;
		list9.Add(volumeInfo);
		List<VolumeInfo> volumes = list9;
		return new Reading
		{
			Power = power,
			Cpu = cpu,
			Mode = mode,
			Usb = usb,
			Usb4 = usb4Scan2,
			Displays = displays,
			Volumes = volumes
		};
	}
}
