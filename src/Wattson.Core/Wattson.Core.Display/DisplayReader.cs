using System;
using System.Collections.Generic;
using Wattson.Core.Native;

namespace Wattson.Core.Display;

public static class DisplayReader
{
	private const int PathSize = 72;

	private const int ModeSize = 64;

	public unsafe static List<DisplayInfo> Read()
	{
		List<DisplayInfo> list = new List<DisplayInfo>();
		try
		{
			if (User32.GetDisplayConfigBufferSizes(2u, out var pathCount, out var modeCount) != 0)
			{
				return list;
			}
			byte[] array = new byte[72 * pathCount];
			byte[] array2 = new byte[64 * modeCount];
			fixed (byte* ptr = array)
			{
				fixed (byte* ptr2 = array2)
				{
					if (User32.QueryDisplayConfig(2u, ref pathCount, ptr, ref modeCount, ptr2, IntPtr.Zero) != 0)
					{
						return list;
					}
					for (int i = 0; i < pathCount; i++)
					{
						byte* num = ptr + 72 * i;
						LUID adapter = *(LUID*)(num + 20);
						uint id = ((uint*)num)[7];
						uint num2 = ((uint*)num)[8];
						int outputTechnology = ((int*)num)[9];
						uint num3 = ((uint*)num)[12];
						uint num4 = ((uint*)num)[13];
						int num5 = ((int*)num)[14];
						ulong pixelRate = 0uL;
						int width = 0;
						int height = 0;
						int totalWidth = 0;
						int totalHeight = 0;
						double value = ((num4 != 0) ? ((double)num3 / (double)num4) : 0.0);
						if (num2 < modeCount)
						{
							byte* ptr3 = ptr2 + 64 * num2;
							if (*(int*)ptr3 == 2)
							{
								byte* num6 = ptr3 + 16;
								pixelRate = *(ulong*)num6;
								uint num7 = ((uint*)num6)[4];
								uint num8 = ((uint*)num6)[5];
								if (num8 != 0)
								{
									value = (double)num7 / (double)num8;
								}
								width = ((int*)num6)[6];
								height = ((int*)num6)[7];
								totalWidth = ((int*)num6)[8];
								totalHeight = ((int*)num6)[9];
							}
						}
						(string? Name, string? Manufacturer, int Product) tuple = TargetName(adapter, id);
						string item = tuple.Name;
						string item2 = tuple.Manufacturer;
						int item3 = tuple.Product;
						(int? Bpc, int? Encoding, bool? Hdr) tuple2 = AdvancedColor(adapter, id);
						int? item4 = tuple2.Bpc;
						int? item5 = tuple2.Encoding;
						bool? item6 = tuple2.Hdr;
						DisplayInfo displayInfo = new DisplayInfo
						{
							Name = (item ?? "Display"),
							Manufacturer = item2,
							ProductCode = item3,
							OutputTechnology = outputTechnology,
							Width = width,
							Height = height,
							RefreshHz = Math.Round(value, 2),
							TotalWidth = totalWidth,
							TotalHeight = totalHeight,
							PixelRate = pixelRate,
							BitsPerChannel = item4,
							ColorEncoding = item5,
							HdrEnabled = item6
						};
						bool interlaced = (uint)(num5 - 2) <= 1u;
						displayInfo.Interlaced = interlaced;
						list.Add(displayInfo);
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private unsafe static (string? Name, string? Manufacturer, int Product) TargetName(LUID adapter, uint id)
	{
		byte* ptr = stackalloc byte[420];
		new Span<byte>(ptr, 420).Clear();
		*(int*)ptr = 2;
		((int*)ptr)[1] = 420;
		*(LUID*)(ptr + 8) = adapter;
		((int*)ptr)[4] = (int)id;
		if (User32.DisplayConfigGetDeviceInfo(ptr) != 0)
		{
			return (Name: null, Manufacturer: null, Product: 0);
		}
		ushort raw = ((ushort*)ptr)[14];
		ushort item = ((ushort*)ptr)[15];
		string text = new string((char*)ptr + 18, 0, 64).TrimEnd('\0').Trim();
		return (Name: (text.Length > 0) ? text : null, Manufacturer: PnpId(raw), Product: item);
	}

	internal static string? PnpId(ushort raw)
	{
		ushort[] array = new ushort[2]
		{
			(ushort)((raw >> 8) | (raw << 8)),
			raw
		};
		foreach (ushort num in array)
		{
			char c = (char)(64 + ((num >> 10) & 0x1F));
			char c2 = (char)(64 + ((num >> 5) & 0x1F));
			char c3 = (char)(64 + (num & 0x1F));
			if (char.IsAsciiLetterUpper(c) && char.IsAsciiLetterUpper(c2) && char.IsAsciiLetterUpper(c3))
			{
				return new string(new char[3] { c, c2, c3 });
			}
		}
		return null;
	}

	private unsafe static (int? Bpc, int? Encoding, bool? Hdr) AdvancedColor(LUID adapter, uint id)
	{
		byte* ptr = stackalloc byte[36];
		new Span<byte>(ptr, 36).Clear();
		*(int*)ptr = 15;
		((int*)ptr)[1] = 36;
		*(LUID*)(ptr + 8) = adapter;
		((int*)ptr)[4] = (int)id;
		if (User32.DisplayConfigGetDeviceInfo(ptr) == 0)
		{
			int num = ((int*)ptr)[6];
			int num2 = ((int*)ptr)[7];
			int num3 = ((int*)ptr)[8];
			return (Bpc: (num2 > 0 && num2 <= 16) ? new int?(num2) : ((int?)null), Encoding: (num >= 0 && num <= 4) ? new int?(num) : ((int?)null), Hdr: num3 == 2);
		}
		byte* ptr2 = stackalloc byte[32];
		new Span<byte>(ptr2, 32).Clear();
		*(int*)ptr2 = 9;
		((int*)ptr2)[1] = 32;
		*(LUID*)(ptr2 + 8) = adapter;
		((int*)ptr2)[4] = (int)id;
		if (User32.DisplayConfigGetDeviceInfo(ptr2) != 0)
		{
			return (Bpc: null, Encoding: null, Hdr: null);
		}
		int num4 = ((int*)ptr2)[6];
		int num5 = ((int*)ptr2)[7];
		return (Bpc: (num5 > 0 && num5 <= 16) ? new int?(num5) : ((int?)null), Encoding: (num4 >= 0 && num4 <= 4) ? new int?(num4) : ((int?)null), Hdr: null);
	}
}
