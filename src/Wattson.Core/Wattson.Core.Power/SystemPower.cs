using System;
using System.Collections.Generic;
using Wattson.Core.Native;

namespace Wattson.Core.Power;

public static class SystemPower
{
	public readonly record struct Status(bool? AcOnline, bool BatteryPresentFlag, int? Percent, bool EnergySaverOn, int? SecondsLeft);

	public readonly record struct BatteryState(bool AcOnLine, bool BatteryPresent, bool Charging, bool Discharging, uint MaxCapacity, uint RemainingCapacity, int Rate, uint EstimatedTime);

	public static Status? ReadStatus()
	{
		if (!Kernel32.GetSystemPowerStatus(out var status))
		{
			return null;
		}
		object obj = status.ACLineStatus switch
		{
			0 => false, 
			1 => true, 
			_ => null, 
		};
		bool flag = status.BatteryFlag != byte.MaxValue && (status.BatteryFlag & 0x80) == 0;
		int? num = ((status.BatteryLifePercent <= 100) ? new int?(status.BatteryLifePercent) : ((int?)null));
		return new Status(SecondsLeft: (status.BatteryLifeTime >= 0) ? new int?(status.BatteryLifeTime) : ((int?)null), AcOnline: (bool?)obj, BatteryPresentFlag: flag, Percent: flag ? num : ((int?)null), EnergySaverOn: status.SystemStatusFlag == 1);
	}

	public unsafe static BatteryState? ReadBatteryState()
	{
		byte* ptr = stackalloc byte[32];
		if (PowrProf.CallNtPowerInformation(5, null, 0, ptr, 32) != 0)
		{
			return null;
		}
		return new BatteryState(*ptr != 0, ptr[1] != 0, ptr[2] != 0, ptr[3] != 0, ((uint*)ptr)[2], ((uint*)ptr)[3], ((int*)ptr)[4], ((uint*)ptr)[5]);
	}

	public unsafe static byte[] RawBatteryState()
	{
		byte[] array = new byte[32];
		fixed (byte* output = array)
		{
			PowrProf.CallNtPowerInformation(5, null, 0, output, 32);
		}
		return array;
	}

	public unsafe static List<(uint Number, uint MaxMhz, uint CurrentMhz, uint MhzLimit)> ReadProcessors()
	{
		int processorCount = Environment.ProcessorCount;
		byte[] array = new byte[24 * processorCount];
		List<(uint, uint, uint, uint)> list = new List<(uint, uint, uint, uint)>();
		fixed (byte* ptr = array)
		{
			if (PowrProf.CallNtPowerInformation(11, null, 0, ptr, array.Length) != 0)
			{
				return list;
			}
			for (int i = 0; i < processorCount; i++)
			{
				uint* ptr2 = (uint*)(ptr + 24 * i);
				list.Add((*ptr2, ptr2[1], ptr2[2], ptr2[3]));
			}
		}
		return list;
	}
}
