using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Wattson.Core.Native;

namespace Wattson.Core.Usb;

public static class UsbScanner
{
	internal sealed class RawHub
	{
		public string Name = "";

		public int HubType;

		public int PortCount;

		public bool? BusPowered;

		public readonly List<RawPort> Ports = new List<RawPort>();

		public PnpNode? Node;

		public UsbController? Controller;
	}

	internal sealed class RawPort
	{
		public RawHub Hub;

		public int Number;

		public uint Properties;

		public int CompanionPort;

		public string? CompanionHub;

		public uint Protocols;

		public uint Flags;

		public ConnectionStatus Status;

		public RawDevice? Device;

		public bool TypeC => (Properties & 8) != 0;

		public bool UserConnectable => (Properties & 1) != 0;

		public bool DebugCapable => (Properties & 2) != 0;

		public bool SpeaksUsb3 => (Protocols & 4) != 0;
	}

	internal sealed class RawDevice
	{
		public byte[] Descriptor = new byte[18];

		public int Speed;

		public bool IsHub;

		public int Address;

		public uint V2Flags;

		public string? DriverKey;

		public PnpNode? Node;

		public UsbController? Controller;

		public double? SspLaneMbps;

		public int? SspLanes;

		public Described? Described;

		public RawHub? ChildHub;

		public int Vid => Descriptor[8] | (Descriptor[9] << 8);

		public int Pid => Descriptor[10] | (Descriptor[11] << 8);

		public int BcdUsb => Descriptor[2] | (Descriptor[3] << 8);

		public int BcdDevice => Descriptor[12] | (Descriptor[13] << 8);

		public int DeviceClass => Descriptor[4];

		public int ManufacturerIndex => Descriptor[14];

		public int ProductIndex => Descriptor[15];

		public int SerialIndex => Descriptor[16];
	}

	internal sealed record Described(ConfigInfo? Config, BosInfo? Bos, string? Manufacturer, string? Product, string? Serial, byte[]? RawConfig, byte[]? RawBos);

	public sealed class RawLog
	{
		public readonly List<string> Lines = new List<string>();

		public void Add(string label, byte[]? data)
		{
			Lines.Add(label + ": " + ((data == null) ? "(refused)" : Convert.ToHexString(data)));
		}
	}

	private static readonly Guid HostControllerInterface = new Guid("3abf6f2d-71c4-462a-8a92-1e6861e6af27");

	private static readonly ConcurrentDictionary<string, Described> DescriptorCache = new ConcurrentDictionary<string, Described>();

	public static UsbScan Scan(bool readDescriptors = true, RawLog? log = null)
	{
		List<string> list = new List<string>();
		List<UsbController> list2 = new List<UsbController>();
		List<UsbConnector> list3 = new List<UsbConnector>();
		Dictionary<string, PnpNode> driverKeys = DriverKeyMap();
		Dictionary<string, RawHub> hubs = new Dictionary<string, RawHub>(StringComparer.OrdinalIgnoreCase);
		List<RawHub> list4 = new List<RawHub>();
		foreach (string item in PnpNode.Interfaces(HostControllerInterface))
		{
			PnpNode pnpNode = PnpNode.FromInterface(item);
			string text = null;
			using (SafeFileHandle safeFileHandle = Kernel32.Open(item))
			{
				if (!safeFileHandle.IsInvalid)
				{
					byte[] array = Kernel32.Ioctl(safeFileHandle, Ioctl.UsbGetRootHubName, null, 1028);
					if (array != null && array.Length > 4)
					{
						text = Kernel32.WideString(array, 4);
					}
				}
			}
			UsbController usbController = new UsbController
			{
				InstanceId = (pnpNode?.InstanceId ?? item),
				Name = (pnpNode?.FriendlyName ?? "USB host controller"),
				RootHubName = text,
				Node = pnpNode
			};
			list2.Add(usbController);
			if (text == null)
			{
				list.Add(usbController.Name + ": root hub did not answer");
				continue;
			}
			RawHub rawHub = WalkHub(text, 1, driverKeys, hubs, readDescriptors, log, list, 0);
			if (rawHub != null)
			{
				rawHub.Controller = usbController;
				usbController.RootPortCount = rawHub.Ports.Count;
				usbController.HasSuperSpeedPorts = rawHub.Ports.Any((RawPort p) => p.SpeaksUsb3);
				usbController.HasTypeCPorts = rawHub.Ports.Any((RawPort p) => p.TypeC);
				int num = 1;
				List<RawHub> list5 = new List<RawHub>(num);
				CollectionsMarshal.SetCount(list5, num);
				Span<RawHub> span = CollectionsMarshal.AsSpan(list5);
				int index = 0;
				span[index] = rawHub;
				list4.Add(rawHub);
			}
		}
		if (list4.Count > 0)
		{
			foreach (UsbConnector item2 in Pair(list4, list2[0], hubs, isRoot: true, null))
			{
				if (item2.Devices.Count > 0 || item2.Faults.Count > 0)
				{
					list3.Add(item2);
				}
			}
		}
		return new UsbScan
		{
			Controllers = list2,
			Connectors = list3,
			Errors = list
		};
	}

	private static Dictionary<string, PnpNode> DriverKeyMap()
	{
		Dictionary<string, PnpNode> dictionary = new Dictionary<string, PnpNode>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in PnpNode.InstanceIds("USB"))
		{
			PnpNode pnpNode = PnpNode.FromInstanceId(item);
			string text = pnpNode?.DriverKey;
			if (pnpNode != null && text != null)
			{
				dictionary.TryAdd(text, pnpNode);
			}
		}
		return dictionary;
	}

	private static string Normalize(string name)
	{
		string text = name.Trim();
		string[] array = new string[3] { "\\\\?\\", "\\\\.\\", "\\??\\" };
		foreach (string text2 in array)
		{
			if (text.StartsWith(text2, StringComparison.Ordinal))
			{
				string text3 = text;
				int length = text2.Length;
				text = text3.Substring(length, text3.Length - length);
			}
		}
		return text;
	}

	private static RawHub? WalkHub(string name, int expectedType, Dictionary<string, PnpNode> driverKeys, Dictionary<string, RawHub> hubs, bool readDescriptors, RawLog? log, List<string> errors, int depth)
	{
		if (depth > 8)
		{
			return null;
		}
		name = Normalize(name);
		using SafeFileHandle safeFileHandle = Kernel32.Open("\\\\.\\" + name, 1073741824u);
		if (safeFileHandle.IsInvalid)
		{
			errors.Add("hub " + name + ": could not open");
			return null;
		}
		RawHub rawHub = new RawHub
		{
			Name = name,
			HubType = expectedType
		};
		byte[] array = Kernel32.IoctlInPlace(safeFileHandle, Ioctl.UsbGetNodeInformation, new byte[76]);
		log?.Add("[" + name + "] NODE_INFORMATION", array);
		if (array != null && array.Length >= 76)
		{
			rawHub.PortCount = array[6];
			rawHub.BusPowered = array[75] != 0;
		}
		byte[] array2 = Kernel32.IoctlInPlace(safeFileHandle, Ioctl.UsbGetHubInformationEx, new byte[96]);
		log?.Add("[" + name + "] HUB_INFORMATION_EX", array2);
		if (array2 != null && array2.Length >= 6)
		{
			rawHub.HubType = BitConverter.ToInt32(array2, 0);
			ushort num = BitConverter.ToUInt16(array2, 4);
			if (num > 0)
			{
				rawHub.PortCount = num;
			}
		}
		byte[] array3 = Kernel32.IoctlInPlace(safeFileHandle, Ioctl.UsbGetHubCapabilitiesEx, new byte[4]);
		log?.Add("[" + name + "] HUB_CAPABILITIES_EX", array3);
		if (array3 != null && array3.Length == 4 && !rawHub.BusPowered.HasValue)
		{
			rawHub.BusPowered = (BitConverter.ToUInt32(array3, 0) & 0x40) != 0;
		}
		hubs[name] = rawHub;
		for (int i = 1; i <= rawHub.PortCount; i++)
		{
			try
			{
				rawHub.Ports.Add(ReadPort(safeFileHandle, rawHub, i, driverKeys, hubs, readDescriptors, log, errors, depth));
			}
			catch (Exception ex)
			{
				errors.Add($"hub {name} port {i}: {ex.Message}");
			}
		}
		return rawHub;
	}

	private static RawPort ReadPort(SafeFileHandle handle, RawHub hub, int number, Dictionary<string, PnpNode> driverKeys, Dictionary<string, RawHub> hubs, bool readDescriptors, RawLog? log, List<string> errors, int depth)
	{
		RawPort rawPort = new RawPort
		{
			Hub = hub,
			Number = number
		};
		string text = $"[{hub.Name}#{number}]";
		byte[] array = new byte[1040];
		BitConverter.GetBytes(number).CopyTo(array, 0);
		byte[] array2 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetPortConnectorProperties, array);
		log?.Add(text + " PORT_CONNECTOR_PROPERTIES", array2);
		if (array2 != null && array2.Length >= 16)
		{
			rawPort.Properties = BitConverter.ToUInt32(array2, 8);
			rawPort.CompanionPort = BitConverter.ToUInt16(array2, 14);
			string text2 = ((array2.Length > 16) ? Kernel32.WideString(array2, 16) : null);
			rawPort.CompanionHub = (string.IsNullOrWhiteSpace(text2) ? null : Normalize(text2));
		}
		byte[] array3 = new byte[16];
		BitConverter.GetBytes(number).CopyTo(array3, 0);
		BitConverter.GetBytes(16).CopyTo(array3, 4);
		BitConverter.GetBytes(7).CopyTo(array3, 8);
		byte[] array4 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetNodeConnectionInformationExV2, array3);
		log?.Add(text + " CONNECTION_INFORMATION_EX_V2", array4);
		if (array4 != null && array4.Length >= 16)
		{
			rawPort.Protocols = BitConverter.ToUInt32(array4, 8);
			rawPort.Flags = BitConverter.ToUInt32(array4, 12);
		}
		byte[] array5 = new byte[387];
		BitConverter.GetBytes(number).CopyTo(array5, 0);
		byte[] array6 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetNodeConnectionInformationEx, array5);
		log?.Add(text + " CONNECTION_INFORMATION_EX", array6);
		if (array6 == null || array6.Length < 35)
		{
			return rawPort;
		}
		rawPort.Status = (ConnectionStatus)BitConverter.ToInt32(array6, 31);
		if (rawPort.Status == ConnectionStatus.NoDeviceConnected)
		{
			return rawPort;
		}
		RawDevice rawDevice = new RawDevice
		{
			Speed = array6[23],
			IsHub = (array6[24] != 0),
			Address = BitConverter.ToUInt16(array6, 25),
			V2Flags = rawPort.Flags
		};
		Array.Copy(array6, 4, rawDevice.Descriptor, 0, 18);
		rawPort.Device = rawDevice;
		byte[] array7 = new byte[1032];
		BitConverter.GetBytes(number).CopyTo(array7, 0);
		byte[] array8 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetNodeConnectionDriverKeyName, array7);
		if (array8 != null && array8.Length > 8)
		{
			rawDevice.DriverKey = Kernel32.WideString(array8, 8);
			if (rawDevice.DriverKey != null && driverKeys.TryGetValue(rawDevice.DriverKey, out var value))
			{
				rawDevice.Node = value;
			}
		}
		if ((rawPort.Flags & 4) != 0)
		{
			byte[] array9 = new byte[24];
			BitConverter.GetBytes(number).CopyTo(array9, 0);
			BitConverter.GetBytes(24).CopyTo(array9, 4);
			byte[] array10 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetNodeConnectionSuperSpeedPlusInformation, array9);
			log?.Add(text + " SUPERSPEEDPLUS_INFORMATION", array10);
			if (array10 != null && array10.Length >= 24)
			{
				SublinkSpeed sublinkSpeed = SublinkSpeed.Decode(BitConverter.ToUInt32(array10, 8));
				int num = BitConverter.ToInt32(array10, 12);
				if (sublinkSpeed.Mbps > 0.0)
				{
					rawDevice.SspLaneMbps = sublinkSpeed.Mbps;
				}
				if (num > 0 && num < 8)
				{
					rawDevice.SspLanes = num;
				}
			}
		}
		if (rawPort.Status == ConnectionStatus.DeviceConnected && readDescriptors)
		{
			string key = $"{hub.Name}|{number}|{rawDevice.Address}|{rawDevice.Vid:X4}{rawDevice.Pid:X4}|{rawDevice.DriverKey}";
			if (log != null || !DescriptorCache.TryGetValue(key, out var value2))
			{
				value2 = Describe(handle, number, rawDevice, log, text);
				DescriptorCache[key] = value2;
			}
			rawDevice.Described = value2;
		}
		if (rawDevice.IsHub)
		{
			byte[] array11 = new byte[1032];
			BitConverter.GetBytes(number).CopyTo(array11, 0);
			byte[] array12 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetNodeConnectionName, array11);
			string text3 = ((array12 != null && array12.Length > 8) ? Kernel32.WideString(array12, 8) : null);
			if (!string.IsNullOrWhiteSpace(text3))
			{
				int expectedType = ((rawDevice.Speed >= 3) ? 3 : 2);
				rawDevice.ChildHub = WalkHub(text3, expectedType, driverKeys, hubs, readDescriptors, log, errors, depth + 1);
				if (rawDevice.ChildHub != null)
				{
					rawDevice.ChildHub.Node = rawDevice.Node;
				}
			}
		}
		return rawPort;
	}

	private static Described Describe(SafeFileHandle handle, int port, RawDevice device, RawLog? log, string tag)
	{
		byte[] array = Request(handle, port, 2, 0, 0, 9);
		if (array != null && array.Length >= 4)
		{
			int num = array[2] | (array[3] << 8);
			if (num > 9 && num < 4096)
			{
				array = Request(handle, port, 2, 0, 0, num) ?? array;
			}
		}
		log?.Add(tag + " CONFIGURATION_DESCRIPTOR", array);
		byte[] array2 = null;
		if (device.BcdUsb >= 513)
		{
			array2 = Request(handle, port, 15, 0, 0, 5);
			if (array2 != null && array2.Length >= 4)
			{
				int num2 = array2[2] | (array2[3] << 8);
				if (num2 > 5 && num2 < 4096)
				{
					array2 = Request(handle, port, 15, 0, 0, num2) ?? array2;
				}
			}
			log?.Add(tag + " BOS_DESCRIPTOR", array2);
		}
		return new Described(ConfigInfo.Parse(array), BosInfo.Parse(array2), Text(device.ManufacturerIndex), Text(device.ProductIndex), Text(device.SerialIndex), array, array2);
		string? Text(int index)
		{
			if (index == 0)
			{
				return null;
			}
			byte[] data = Request(handle, port, 3, index, 1033, 255);
			log?.Add($"{tag} STRING[{index}]", data);
			return UsbStrings.Parse(data);
		}
	}

	private static byte[]? Request(SafeFileHandle handle, int port, int type, int index, int language, int length)
	{
		byte[] array = new byte[12 + length];
		BitConverter.GetBytes(port).CopyTo(array, 0);
		array[4] = 128;
		array[5] = 6;
		BitConverter.GetBytes((ushort)((type << 8) | index)).CopyTo(array, 6);
		BitConverter.GetBytes((ushort)language).CopyTo(array, 8);
		BitConverter.GetBytes((ushort)length).CopyTo(array, 10);
		byte[] array2 = Kernel32.IoctlInPlace(handle, Ioctl.UsbGetDescriptorFromNodeConnection, array);
		if (array2 == null || array2.Length <= 12)
		{
			return null;
		}
		return array2[12..];
	}

	private static List<UsbConnector> Pair(List<RawHub> halves, UsbController controller, Dictionary<string, RawHub> hubs, bool isRoot, UsbDevice? parent)
	{
		List<RawPort> source = halves.SelectMany((RawHub h) => h.Ports).ToList();
		Dictionary<(string, int), RawPort> dictionary = source.ToDictionary((RawPort p) => (p.Hub.Name.ToUpperInvariant(), Number: p.Number));
		HashSet<RawPort> hashSet = new HashSet<RawPort>();
		List<UsbConnector> list = new List<UsbConnector>();
		foreach (RawPort item2 in from p in source
			orderby p.Hub.HubType == 3 || p.SpeaksUsb3 || (p.Device?.Speed ?? 0) >= 3 descending, p.Number
			select p)
		{
			if (!hashSet.Add(item2))
			{
				continue;
			}
			RawPort rawPort = null;
			if (item2.CompanionPort > 0)
			{
				string item3 = (item2.CompanionHub ?? item2.Hub.Name).ToUpperInvariant();
				if (dictionary.TryGetValue((item3, item2.CompanionPort), out var value) && !hashSet.Contains(value))
				{
					rawPort = value;
					hashSet.Add(value);
				}
			}
			if (rawPort == null && !isRoot && halves.Count == 2)
			{
				RawHub rawHub = ((halves[0] == item2.Hub) ? halves[1] : halves[0]);
				if (dictionary.TryGetValue((rawHub.Name.ToUpperInvariant(), item2.Number), out var value2) && !hashSet.Contains(value2))
				{
					rawPort = value2;
					hashSet.Add(value2);
				}
			}
			if (rawPort == null && item2.Device != null && item2.Device.IsHub && item2.Device.ChildHub != null && item2.Device.Speed >= 3)
			{
				RawPort rawPort2 = source.FirstOrDefault(delegate(RawPort p)
				{
					if (!hashSet.Contains(p) && p.Device != null && p.Device.IsHub && p.Device.ChildHub != null && p.Device.Speed < 3)
					{
						PnpNode? node = item2.Device.Node;
						if (node == null || !node.ContainerId.HasValue || !(item2.Device.Node.ContainerId == p.Device.Node?.ContainerId))
						{
							if (item2.Device.Vid == p.Device.Vid && item2.Device.BcdDevice == p.Device.BcdDevice)
							{
								return item2.Device.ChildHub.PortCount == p.Device.ChildHub.PortCount;
							}
							return false;
						}
						return true;
					}
					return false;
				});
				if (rawPort2 != null)
				{
					rawPort = rawPort2;
					hashSet.Add(rawPort2);
				}
			}
			RawPort[] array = ((rawPort == null) ? new RawPort[1] { item2 } : new RawPort[2] { item2, rawPort });
			controller = item2.Hub.Controller ?? rawPort?.Hub.Controller ?? controller;
			UsbConnector usbConnector = new UsbConnector
			{
				Controller = controller,
				HubName = item2.Hub.Name,
				IsRoot = isRoot,
				Port = item2.Number,
				CompanionPort = rawPort?.Number,
				TypeC = array.Any((RawPort p) => p.TypeC),
				UserConnectable = array.Any((RawPort p) => p.UserConnectable),
				DebugCapable = array.Any((RawPort p) => p.DebugCapable),
				SuperSpeedCapable = (array.Any((RawPort p) => p.SpeaksUsb3) || item2.Hub.HubType == 3)
			};
			RawPort[] array2 = array;
			for (int num = 0; num < array2.Length; num++)
			{
				string text = ConnectionStatusText.Fault(array2[num].Status);
				if (text != null)
				{
					usbConnector.Faults.Add(text);
				}
			}
			List<RawDevice> list2 = (from p in array
				where p.Device != null
				select p.Device).ToList();
			if (list2.Count == 2 && list2.All((RawDevice d) => d.IsHub && d.ChildHub != null))
			{
				RawDevice primary = list2.OrderByDescending((RawDevice d) => d.Speed).First();
				RawDevice rawDevice = list2.First((RawDevice d) => d != primary);
				UsbDevice usbDevice = Build(primary, usbConnector, parent, array.First((RawPort p) => p.Device == primary));
				usbDevice.MergedHalves = true;
				usbDevice.HubPorts = Math.Max(primary.ChildHub.PortCount, rawDevice.ChildHub.PortCount);
				int num2 = 2;
				List<RawHub> list3 = new List<RawHub>(num2);
				CollectionsMarshal.SetCount(list3, num2);
				Span<RawHub> span = CollectionsMarshal.AsSpan(list3);
				int num3 = 0;
				span[num3] = primary.ChildHub;
				num3++;
				span[num3] = rawDevice.ChildHub;
				AddChildren(usbDevice, list3, controller, hubs);
				usbConnector.Devices.Add(usbDevice);
			}
			else
			{
				foreach (RawDevice raw in list2)
				{
					UsbDevice usbDevice2 = Build(raw, usbConnector, parent, array.First((RawPort p) => p.Device == raw));
					if (raw.ChildHub != null)
					{
						usbDevice2.HubPorts = raw.ChildHub.PortCount;
						int num4 = 1;
						List<RawHub> list4 = new List<RawHub>(num4);
						CollectionsMarshal.SetCount(list4, num4);
						Span<RawHub> span2 = CollectionsMarshal.AsSpan(list4);
						int index = 0;
						span2[index] = raw.ChildHub;
						AddChildren(usbDevice2, list4, controller, hubs);
					}
					usbConnector.Devices.Add(usbDevice2);
				}
			}
			list.Add(usbConnector);
		}
		return list;
	}

	private static void AddChildren(UsbDevice hub, List<RawHub> halves, UsbController controller, Dictionary<string, RawHub> hubs)
	{
		hub.HubBusPowered = halves.Select((RawHub h) => h.BusPowered).FirstOrDefault((bool? b) => b.HasValue);
		foreach (UsbConnector item in Pair(halves, controller, hubs, isRoot: false, hub))
		{
			foreach (UsbDevice device in item.Devices)
			{
				hub.Children.Add(device);
			}
		}
	}

	private static UsbDevice Build(RawDevice raw, UsbConnector connector, UsbDevice? parent, RawPort port)
	{
		PnpNode node = raw.Node;
		Described described = raw.Described;
		string text = node?.InstanceId ?? $"{port.Hub.Name}#{port.Number}";
		string text2 = null;
		string text3 = text.Split('\\').LastOrDefault();
		if (node != null && text3 != null && !text3.Contains('&') && text3.Length >= 4)
		{
			text2 = text3;
		}
		if (text2 == null)
		{
			text2 = described?.Serial;
		}
		uint v2Flags = raw.V2Flags;
		bool flag = raw.Speed >= 3 || (v2Flags & 1) != 0;
		bool flag2 = (v2Flags & 4) != 0;
		BosInfo bosInfo = described?.Bos;
		bool superSpeedCapable = (v2Flags & 2) != 0 || (bosInfo?.DeclaresSuperSpeed ?? false) || flag;
		bool superSpeedPlusCapable = (v2Flags & 8) != 0 || (bosInfo?.DeclaresSuperSpeedPlus ?? false) || flag2;
		double? num = raw.Speed switch
		{
			0 => 1.5, 
			1 => 12.0, 
			2 => 480.0, 
			_ => 5000.0, 
		};
		int? num2 = null;
		if (flag2)
		{
			double num3 = raw.SspLaneMbps ?? 10000.0;
			num2 = raw.SspLanes;
			num = num3 * (double)(num2 ?? 1);
		}
		else if (flag)
		{
			num = 5000.0;
		}
		ConfigInfo configInfo = described?.Config;
		string text4 = described?.Manufacturer;
		string text5 = ((text4 == null) ? UsbVendors.Name(raw.Vid) : null);
		string text6 = node?.BusReportedName ?? described?.Product ?? node?.FriendlyName;
		if (string.IsNullOrWhiteSpace(text6))
		{
			text6 = $"USB device {raw.Vid:X4}:{raw.Pid:X4}";
		}
		BillboardInfo billboardInfo = bosInfo?.Billboard;
		UsbDevice obj = new UsbDevice
		{
			Id = text,
			PersistentId = ((text2 != null) ? $"{raw.Vid:X4}:{raw.Pid:X4}:{text2}" : null),
			Name = text6,
			Vendor = (text4 ?? text5),
			VendorFromTable = (text4 == null && text5 != null),
			VendorId = raw.Vid,
			ProductId = raw.Pid,
			BcdUsb = raw.BcdUsb,
			BcdDevice = raw.BcdDevice,
			Serial = text2,
			DeviceClass = raw.DeviceClass,
			SpeedMbps = ((port.Status == ConnectionStatus.DeviceConnected) ? num : ((double?)null)),
			Lanes = num2,
			OperatingSuperSpeed = flag,
			OperatingSuperSpeedPlus = flag2,
			SuperSpeedCapable = superSpeedCapable,
			SuperSpeedPlusCapable = superSpeedPlusCapable,
			DeclaredMbps = bosInfo?.DeclaredMbps,
			MaxPowerMilliamps = configInfo?.MaxPowerMilliamps(flag),
			SelfPowered = configInfo?.SelfPowered,
			IsHub = (raw.IsHub || raw.DeviceClass == 9),
			AltModes = (billboardInfo?.Modes ?? new List<AltModeInfo>()),
			AltModeRunning = billboardInfo?.Running,
			AltModeFailure = billboardInfo?.Failure,
			Interfaces = (configInfo?.Interfaces ?? new List<UsbInterfaceInfo>()),
			Status = port.Status,
			ProblemCode = node?.ProblemCode,
			InstanceId = text,
			PnpClass = node?.ClassName,
			Service = node?.Service,
			ContainerId = node?.ContainerId,
			Connector = connector,
			Parent = parent,
			PortLabel = ((parent == null) ? connector.Label : $"port {port.Number} of {parent.Name}")
		};
		obj.TypeLabel = Classifier.TypeLabel(obj, node);
		obj.Verdict = LinkVerdict.Explain(obj, connector, parent);
		return obj;
	}
}
