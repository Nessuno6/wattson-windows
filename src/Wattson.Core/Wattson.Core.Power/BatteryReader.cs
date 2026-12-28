using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Wattson.Core.Native;

namespace Wattson.Core.Power;

public sealed class BatteryReader
{
	private static readonly Guid BatteryInterface = new Guid("72631e54-78a4-11d0-bcf7-00aa00b7b32a");

	private const uint UnknownValue = uint.MaxValue;

	private const int UnknownRate = int.MinValue;

	private readonly Dictionary<string, (uint Tag, BatteryInfo Info)> _cache = new Dictionary<string, (uint, BatteryInfo)>();

	public List<BatteryInfo> Read()
	{
		List<BatteryInfo> list = new List<BatteryInfo>();
		foreach (string item in PnpNode.Interfaces(BatteryInterface))
		{
			try
			{
				BatteryInfo batteryInfo = ReadOne(item);
				if (batteryInfo != null)
				{
					list.Add(batteryInfo);
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private BatteryInfo? ReadOne(string path)
	{
		using SafeFileHandle safeFileHandle = Kernel32.Open(path);
		if (safeFileHandle.IsInvalid)
		{
			return null;
		}
		byte[] array = Kernel32.Ioctl(safeFileHandle, Ioctl.BatteryQueryTag, BitConverter.GetBytes(0u), 4);
		if (array == null || array.Length != 4)
		{
			return null;
		}
		uint num = BitConverter.ToUInt32(array, 0);
		if (num == 0)
		{
			return null;
		}
		if (!_cache.TryGetValue(path, out (uint, BatteryInfo) value) || value.Item1 != num)
		{
			value = (num, ReadStatic(safeFileHandle, num, path));
			_cache[path] = value;
		}
		BatteryInfo item = value.Item2;
		if (item.IsShortTerm)
		{
			return null;
		}
		byte[] array2 = new byte[20];
		BitConverter.GetBytes(num).CopyTo(array2, 0);
		byte[] array3 = Kernel32.Ioctl(safeFileHandle, Ioctl.BatteryQueryStatus, array2, 16);
		if (array3 != null && array3.Length == 16)
		{
			item.PowerState = BitConverter.ToUInt32(array3, 0);
			uint num2 = BitConverter.ToUInt32(array3, 4);
			uint num3 = BitConverter.ToUInt32(array3, 8);
			int num4 = BitConverter.ToInt32(array3, 12);
			item.Capacity = ((num2 == uint.MaxValue) ? ((uint?)null) : new uint?(num2));
			item.VoltageMilliVolts = ((num3 == uint.MaxValue || num3 == 0) ? ((uint?)null) : new uint?(num3));
			item.RateMilliWatts = ((num4 == int.MinValue || item.RelativeCapacity) ? ((int?)null) : new int?(num4));
		}
		uint? num5 = QueryUInt32(safeFileHandle, num, 2);
		double? temperatureC;
		if (num5.HasValue)
		{
			uint valueOrDefault = num5.GetValueOrDefault();
			if (valueOrDefault > 2000 && valueOrDefault < 4000)
			{
				temperatureC = (double)num5.Value / 10.0 - 273.15;
				goto IL_01d3;
			}
		}
		temperatureC = null;
		goto IL_01d3;
		IL_01d3:
		item.TemperatureC = temperatureC;
		uint? num6 = QueryUInt32(safeFileHandle, num, 3);
		BatteryInfo batteryInfo = item;
		bool flag;
		switch (num6)
		{
		case null:
		case uint.MaxValue:
		case 0u:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		batteryInfo.EstimatedSeconds = (flag ? ((int?)null) : new int?((int)Math.Min(num6.Value, 2147483647u)));
		return item;
	}

	private static BatteryInfo ReadStatic(SafeFileHandle handle, uint tag, string path)
	{
		BatteryInfo batteryInfo = new BatteryInfo
		{
			DevicePath = path
		};
		byte[] array = Query(handle, tag, 0, 64);
		if (array != null && array.Length >= 36)
		{
			uint num = BitConverter.ToUInt32(array, 0);
			batteryInfo.RelativeCapacity = (num & 0x40000000) != 0;
			batteryInfo.IsShortTerm = (num & 0x20000000) != 0;
			string text = Encoding.ASCII.GetString(array, 8, 4).Trim('\0', ' ');
			batteryInfo.Chemistry = ((text.Length > 0) ? DescribeChemistry(text) : null);
			uint num2 = BitConverter.ToUInt32(array, 12);
			uint num3 = BitConverter.ToUInt32(array, 16);
			batteryInfo.DesignedCapacity = ((num2 == 0 || num2 == uint.MaxValue) ? ((uint?)null) : new uint?(num2));
			batteryInfo.FullChargedCapacity = ((num3 == 0 || num3 == uint.MaxValue) ? ((uint?)null) : new uint?(num3));
			uint num4 = BitConverter.ToUInt32(array, 32);
			batteryInfo.CycleCount = ((num4 == 0 || num4 == uint.MaxValue) ? ((uint?)null) : new uint?(num4));
		}
		batteryInfo.Name = QueryString(handle, tag, 4);
		batteryInfo.Manufacturer = QueryString(handle, tag, 6);
		batteryInfo.UniqueId = QueryString(handle, tag, 7);
		batteryInfo.Serial = QueryString(handle, tag, 8);
		byte[] array2 = Query(handle, tag, 5, 4);
		if (array2 != null && array2.Length == 4)
		{
			byte b = array2[0];
			byte b2 = array2[1];
			ushort num5 = BitConverter.ToUInt16(array2, 2);
			if (num5 > 1990 && num5 < 2200 && b2 >= 1 && b2 <= 12 && b >= 1 && b <= 31)
			{
				try
				{
					batteryInfo.ManufactureDate = new DateOnly(num5, b2, Math.Min(b, (byte)DateTime.DaysInMonth(num5, b2)));
				}
				catch
				{
				}
			}
		}
		return batteryInfo;
	}

	private static string DescribeChemistry(string code)
	{
		string text = code.ToUpperInvariant();
		if (text != null)
		{
			int length = text.Length;
			if (length != 3)
			{
				if (length == 4)
				{
					switch (text[2])
					{
					case 'O':
						if (text == "LION")
						{
							goto IL_00d9;
						}
						goto IL_0120;
					case '-':
						if (text == "LI-I")
						{
							goto IL_00d9;
						}
						goto IL_0120;
					case 'A':
						if (text == "PBAC")
						{
							return "Lead acid";
						}
						goto IL_0120;
					case 'C':
						if (text == "NICD")
						{
							return "Nickel-cadmium";
						}
						goto IL_0120;
					case 'M':
						if (text == "NIMH")
						{
							return "Nickel-metal hydride";
						}
						goto IL_0120;
					case 'Z':
						if (text == "NIZN")
						{
							return "Nickel-zinc";
						}
						goto IL_0120;
					case 'P':
						break;
					default:
						goto IL_0120;
						IL_00d9:
						return "Lithium-ion";
					}
					if (text == "LIPO")
					{
						goto IL_0122;
					}
				}
			}
			else
			{
				char c = text[0];
				if (c != 'L')
				{
					if (c == 'R' && text == "RAM")
					{
						return "Rechargeable alkaline-manganese";
					}
				}
				else if (text == "LIP")
				{
					goto IL_0122;
				}
			}
		}
		goto IL_0120;
		IL_0120:
		return code;
		IL_0122:
		return "Lithium polymer";
	}

	private static byte[]? Query(SafeFileHandle handle, uint tag, int level, int outputSize)
	{
		byte[] array = new byte[12];
		BitConverter.GetBytes(tag).CopyTo(array, 0);
		BitConverter.GetBytes(level).CopyTo(array, 4);
		return Kernel32.Ioctl(handle, Ioctl.BatteryQueryInformation, array, outputSize);
	}

	private static uint? QueryUInt32(SafeFileHandle handle, uint tag, int level)
	{
		byte[] array = Query(handle, tag, level, 4);
		if (array == null || array.Length != 4)
		{
			return null;
		}
		return BitConverter.ToUInt32(array, 0);
	}

	private static string? QueryString(SafeFileHandle handle, uint tag, int level)
	{
		byte[] array = Query(handle, tag, level, 512);
		if (array == null || array.Length < 2)
		{
			return null;
		}
		string text = Kernel32.WideString(array, 0)?.Trim();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return null;
	}
}
