using System;

namespace Wattson.Core.Usb;

public readonly record struct SublinkSpeed(int Id, int Exponent, bool Asymmetric, bool Transmit, int Protocol, int Mantissa)
{
	public double Mbps => (double)Mantissa * Math.Pow(1000.0, Exponent) / 1000000.0;

	public static SublinkSpeed Decode(uint value)
	{
		return new SublinkSpeed((int)(value & 0xF), (int)((value >> 4) & 3), ((value >> 6) & 1) != 0, ((value >> 7) & 1) != 0, (int)((value >> 14) & 3), (int)(value >> 16));
	}
}
