using System;
using System.Globalization;

namespace Wattson.Core;

public static class Format
{
	private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

	public static string Watts(double watts, int decimals = 2)
	{
		return watts.ToString("F" + decimals, CultureInfo.CurrentCulture) + " W";
	}

	public static string SignedWatts(double watts, int decimals = 2)
	{
		if (Math.Abs(watts) < 0.5 * Math.Pow(10.0, -decimals))
		{
			return 0.0.ToString("F" + decimals, CultureInfo.CurrentCulture) + " W";
		}
		return ((watts > 0.0) ? "+" : "") + watts.ToString("F" + decimals, CultureInfo.CurrentCulture) + " W";
	}

	public static string Duration(int minutes)
	{
		if (minutes >= 60)
		{
			return $"{minutes / 60} h {minutes % 60} min";
		}
		return $"{minutes} min";
	}

	public static string Rate(double mbps)
	{
		if (mbps >= 1000.0)
		{
			double num = mbps / 1000.0;
			if (!(Math.Abs(num - Math.Round(num)) < 0.001))
			{
				return num.ToString("0.##", Invariant) + " Gbps";
			}
			return num.ToString("F0", Invariant) + " Gbps";
		}
		if (!(Math.Abs(mbps - Math.Round(mbps)) < 0.001))
		{
			return mbps.ToString("0.#", Invariant) + " Mbps";
		}
		return mbps.ToString("F0", Invariant) + " Mbps";
	}

	public static string UsbRate(double mbps)
	{
		if (!(mbps <= 2.0))
		{
			if (!(mbps <= 13.0))
			{
				if (!(mbps <= 500.0))
				{
					if (!(mbps <= 5100.0))
					{
						if (!(mbps <= 10100.0))
						{
							if (mbps <= 20100.0)
							{
								return "SuperSpeed+ (20 Gbps)";
							}
							return Rate(mbps);
						}
						return "SuperSpeed+ (10 Gbps)";
					}
					return "SuperSpeed (5 Gbps)";
				}
				return "High Speed (480 Mbps)";
			}
			return "Full Speed (12 Mbps)";
		}
		return "Low Speed (1.5 Mbps)";
	}

	public static string UsbVersion(int bcd)
	{
		int value = (bcd >> 8) & 0xFF;
		string text = (bcd & 0xFF).ToString("X2");
		if (text.EndsWith('0'))
		{
			string text2 = text;
			text = text2.Substring(0, text2.Length - 1);
		}
		return $"USB {value:X}.{text}";
	}

	public static string Bytes(ulong bytes)
	{
		string[] array = new string[6] { "B", "KB", "MB", "GB", "TB", "PB" };
		double num = bytes;
		int num2 = 0;
		while (num >= 1000.0 && num2 < array.Length - 1)
		{
			num /= 1000.0;
			num2++;
		}
		if (num2 != 0)
		{
			return num.ToString((num >= 100.0) ? "F0" : "F2", CultureInfo.CurrentCulture) + " " + array[num2];
		}
		return $"{bytes} B";
	}

	public static string GHz(double mhz)
	{
		return (mhz / 1000.0).ToString("F2", CultureInfo.CurrentCulture) + " GHz";
	}

	public static string MiddleTruncated(string text, int limit)
	{
		if (text.Length <= limit || limit <= 5)
		{
			return text;
		}
		int num = (limit - 1) / 2;
		string text2 = text.Substring(0, num);
		int num2 = limit - 1 - num;
		int length = text.Length;
		int num3 = length - num2;
		return text2 + "…" + text.Substring(num3, length - num3);
	}

	public static string LowercaseFirst(string text)
	{
		if (text.Length != 0)
		{
			return char.ToLowerInvariant(text[0]) + text.Substring(1, text.Length - 1);
		}
		return text;
	}

	public static string Hex4(int value)
	{
		return value.ToString("X4");
	}
}
