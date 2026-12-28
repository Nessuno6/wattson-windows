using System;
using System.Text;

namespace Wattson.Core.Usb;

public static class UsbStrings
{
	public static string? Parse(byte[]? data)
	{
		if (data == null || data.Length < 2 || data[1] != 3)
		{
			return null;
		}
		int num = Math.Min(data[0], data.Length);
		if (num <= 2)
		{
			return null;
		}
		string text = Encoding.Unicode.GetString(data, 2, (num - 2) & -2).TrimEnd('\0').Trim();
		if (text.Length != 0)
		{
			return text;
		}
		return null;
	}
}
