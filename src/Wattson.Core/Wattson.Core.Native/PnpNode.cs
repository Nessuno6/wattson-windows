using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Wattson.Core.Native;

public sealed class PnpNode
{
	public uint DevInst { get; }

	public string InstanceId { get; }

	public PnpNode? Parent
	{
		get
		{
			if (CfgMgr.CM_Get_Parent(out var parent, DevInst, 0u) != 0)
			{
				return null;
			}
			return FromDevInst(parent);
		}
	}

	public IEnumerable<PnpNode> Children
	{
		get
		{
			if (CfgMgr.CM_Get_Child(out var child, DevInst, 0u) != 0)
			{
				yield break;
			}
			while (true)
			{
				PnpNode pnpNode = FromDevInst(child);
				if (pnpNode != null)
				{
					yield return pnpNode;
				}
				if (CfgMgr.CM_Get_Sibling(out var sibling, child, 0u) != 0)
				{
					break;
				}
				child = sibling;
			}
		}
	}

	public (uint Status, uint Problem) Status
	{
		get
		{
			if (CfgMgr.CM_Get_DevNode_Status(out var status, out var problem, DevInst, 0u) != 0)
			{
				return (Status: 0u, Problem: 0u);
			}
			return (Status: status, Problem: problem);
		}
	}

	public uint? ProblemCode
	{
		get
		{
			var (num, value) = Status;
			if ((num & 0x400) == 0)
			{
				return null;
			}
			return value;
		}
	}

	public string? FriendlyName => String(DevKeys.FriendlyName) ?? String(DevKeys.DeviceDesc);

	public string? DeviceDesc => String(DevKeys.DeviceDesc);

	public string? BusReportedName => String(DevKeys.BusReportedDeviceDesc);

	public string? Manufacturer => String(DevKeys.Manufacturer);

	public string? Service => String(DevKeys.Service);

	public string? ClassName => String(DevKeys.Class);

	public string? DriverKey => String(DevKeys.Driver);

	public string? Enumerator => String(DevKeys.EnumeratorName);

	public List<string> HardwareIds => Strings(DevKeys.HardwareIds);

	public List<string> CompatibleIds => Strings(DevKeys.CompatibleIds);

	public List<string> LocationPaths => Strings(DevKeys.LocationPaths);

	public uint? BusNumber => UInt32(DevKeys.BusNumber);

	public uint? Address => UInt32(DevKeys.Address);

	public uint? CapabilityFlags => UInt32(DevKeys.Capabilities);

	public Guid? ContainerId
	{
		get
		{
			Guid? guid = Guid(DevKeys.ContainerId);
			if (guid.HasValue && !(guid == DevKeys.MachineContainer) && !(guid == System.Guid.Empty))
			{
				return guid;
			}
			return null;
		}
	}

	public (uint Bus, uint Device, uint Function)? PciAddress
	{
		get
		{
			if (!InstanceId.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			uint? busNumber = BusNumber;
			uint? address = Address;
			if (!busNumber.HasValue || !address.HasValue)
			{
				return null;
			}
			return (busNumber.Value, address.Value >> 16, address.Value & 0xFFFF);
		}
	}

	private PnpNode(uint devInst, string instanceId)
	{
		DevInst = devInst;
		InstanceId = instanceId;
	}

	public static PnpNode? FromInstanceId(string instanceId)
	{
		if (string.IsNullOrEmpty(instanceId))
		{
			return null;
		}
		if (CfgMgr.CM_Locate_DevNodeW(out var devInst, instanceId, 0u) != 0)
		{
			return null;
		}
		return FromDevInst(devInst);
	}

	public static PnpNode? FromDevInst(uint devInst)
	{
		char[] array = new char[400];
		if (CfgMgr.CM_Get_Device_IDW(devInst, array, array.Length, 0u) != 0)
		{
			return null;
		}
		return new PnpNode(devInst, new string(array).TrimEnd('\0'));
	}

	public static List<string> InstanceIds(string? enumerator)
	{
		uint flags = 0x100u | ((enumerator != null) ? 1u : 0u);
		if (CfgMgr.CM_Get_Device_ID_List_SizeW(out var length, enumerator, flags) != 0 || length <= 1)
		{
			return new List<string>();
		}
		char[] buffer = new char[length];
		if (CfgMgr.CM_Get_Device_ID_ListW(enumerator, buffer, length, flags) != 0)
		{
			return new List<string>();
		}
		return CfgMgr.MultiString(buffer);
	}

	public static List<string> Interfaces(Guid interfaceClass)
	{
		Guid cls = interfaceClass;
		if (CfgMgr.CM_Get_Device_Interface_List_SizeW(out var length, ref cls, null, 0u) != 0 || length <= 1)
		{
			return new List<string>();
		}
		char[] buffer = new char[length];
		if (CfgMgr.CM_Get_Device_Interface_ListW(ref cls, null, buffer, length, 0u) != 0)
		{
			return new List<string>();
		}
		return CfgMgr.MultiString(buffer);
	}

	public static PnpNode? FromInterface(string interfacePath)
	{
		CfgMgr.DEVPROPKEY key = DevKeys.InstanceId;
		int size = 0;
		CfgMgr.CM_Get_Device_Interface_PropertyW(interfacePath, ref key, out var type, null, ref size, 0u);
		if (size <= 0)
		{
			return null;
		}
		byte[] buffer = new byte[size];
		if (CfgMgr.CM_Get_Device_Interface_PropertyW(interfacePath, ref key, out type, buffer, ref size, 0u) != 0)
		{
			return null;
		}
		return FromInstanceId(Kernel32.WideString(buffer, 0) ?? "");
	}

	public IEnumerable<PnpNode> Descendants(int maxDepth = 8)
	{
		if (maxDepth <= 0)
		{
			yield break;
		}
		foreach (PnpNode child in Children)
		{
			yield return child;
			foreach (PnpNode descendant in child.Descendants(maxDepth - 1))
			{
				yield return descendant;
			}
		}
	}

	public IEnumerable<PnpNode> Ancestors()
	{
		PnpNode parent = Parent;
		int num = 0;
		while (parent != null && num++ < 32)
		{
			yield return parent;
			parent = parent.Parent;
		}
	}

	internal byte[]? Raw(CfgMgr.DEVPROPKEY key, out uint type)
	{
		int size = 0;
		type = 0u;
		if (CfgMgr.CM_Get_DevNode_PropertyW(DevInst, ref key, out type, null, ref size, 0u) != 26 || size <= 0)
		{
			return null;
		}
		byte[] array = new byte[size];
		if (CfgMgr.CM_Get_DevNode_PropertyW(DevInst, ref key, out type, array, ref size, 0u) != 0)
		{
			return null;
		}
		return array;
	}

	internal string? String(CfgMgr.DEVPROPKEY key)
	{
		uint type;
		byte[] array = Raw(key, out type);
		if (array == null || type != 18)
		{
			return null;
		}
		string text = Kernel32.WideString(array, 0);
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim();
		}
		return null;
	}

	internal List<string> Strings(CfgMgr.DEVPROPKEY key)
	{
		uint type;
		byte[] array = Raw(key, out type);
		if (array == null || type != 8210)
		{
			return new List<string>();
		}
		return CfgMgr.MultiString(Encoding.Unicode.GetChars(array));
	}

	internal uint? UInt32(CfgMgr.DEVPROPKEY key)
	{
		uint type;
		byte[] array = Raw(key, out type);
		if (array == null || array.Length < 4 || type != 7)
		{
			return null;
		}
		return BitConverter.ToUInt32(array, 0);
	}

	internal Guid? Guid(CfgMgr.DEVPROPKEY key)
	{
		uint type;
		byte[] array = Raw(key, out type);
		if (array == null || array.Length < 16 || type != 13)
		{
			return null;
		}
		return new Guid(array.AsSpan(0, 16));
	}

	public List<(string Key, string Value)> AllProperties()
	{
		List<(string, string)> list = new List<(string, string)>();
		int count = 0;
		CfgMgr.CM_Get_DevNode_Property_Keys(DevInst, null, ref count, 0u);
		if (count <= 0)
		{
			return list;
		}
		CfgMgr.DEVPROPKEY[] array = new CfgMgr.DEVPROPKEY[count];
		if (CfgMgr.CM_Get_DevNode_Property_Keys(DevInst, array, ref count, 0u) != 0)
		{
			return list;
		}
		foreach (CfgMgr.DEVPROPKEY item in array.Take(count))
		{
			uint type;
			byte[] array2 = Raw(item, out type);
			if (array2 != null)
			{
				list.Add((DevKeys.NameOf(item) ?? item.ToString(), RenderProperty(array2, type)));
			}
		}
		return list;
	}

	internal static string RenderProperty(byte[] raw, uint type)
	{
		try
		{
			string result;
			switch (type)
			{
			case 18u:
				result = Kernel32.WideString(raw, 0) ?? "";
				break;
			case 8210u:
				result = string.Join(" | ", CfgMgr.MultiString(Encoding.Unicode.GetChars(raw)));
				break;
			case 13u:
				if (raw.Length >= 16)
				{
					result = new Guid(raw.AsSpan(0, 16)).ToString("B");
					break;
				}
				goto default;
			case 7u:
				if (raw.Length >= 4)
				{
					result = $"0x{BitConverter.ToUInt32(raw, 0):X8} ({BitConverter.ToUInt32(raw, 0)})";
					break;
				}
				goto default;
			case 6u:
				if (raw.Length >= 4)
				{
					result = BitConverter.ToInt32(raw, 0).ToString();
					break;
				}
				goto default;
			case 9u:
				if (raw.Length >= 8)
				{
					result = $"0x{BitConverter.ToUInt64(raw, 0):X16}";
					break;
				}
				goto default;
			case 5u:
				if (raw.Length >= 2)
				{
					result = $"0x{BitConverter.ToUInt16(raw, 0):X4}";
					break;
				}
				goto default;
			case 3u:
				if (raw.Length >= 1)
				{
					result = $"0x{raw[0]:X2}";
					break;
				}
				goto default;
			case 17u:
				if (raw.Length >= 1)
				{
					result = ((raw[0] != 0) ? "true" : "false");
					break;
				}
				goto default;
			case 16u:
				if (raw.Length >= 8)
				{
					result = DateTime.FromFileTimeUtc(BitConverter.ToInt64(raw, 0)).ToString("u");
					break;
				}
				goto default;
			default:
				result = $"type 0x{type:X} " + Convert.ToHexString(raw.AsSpan(0, Math.Min(raw.Length, 64))) + ((raw.Length > 64) ? "…" : "");
				break;
			}
			return result;
		}
		catch
		{
			return $"type 0x{type:X} ({raw.Length} bytes)";
		}
	}

	public string? RequestEject()
	{
		StringBuilder stringBuilder = new StringBuilder(260);
		int vetoType;
		int num = CfgMgr.CM_Request_Device_EjectW(DevInst, out vetoType, stringBuilder, stringBuilder.Capacity, 0u);
		if (num == 0 && vetoType == 0)
		{
			return null;
		}
		string value = stringBuilder.ToString();
		string text = vetoType switch
		{
			1 => "it is a legacy device", 
			2 => "something is still closing it", 
			3 => "a program is using it", 
			4 => "a service is using it", 
			5 => "a program has a file open on it", 
			6 => "the device refused", 
			7 => "its driver refused", 
			8 => "the request was not valid for it", 
			9 => "there is not enough power", 
			10 => "it cannot be disabled", 
			11 => "a legacy driver refused", 
			12 => "it needs administrator rights", 
			13 => "it is already removed", 
			_ => $"Windows refused (CM error 0x{num:X})", 
		};
		if (!string.IsNullOrWhiteSpace(value))
		{
			return $"Windows did not eject it: {text} ({value}).";
		}
		return "Windows did not eject it: " + text + ".";
	}

	public override string ToString()
	{
		return InstanceId;
	}
}
