using System.Collections.Generic;

namespace Wattson.Core.Power;

public sealed class GpuReading
{
	public string Name { get; set; } = "GPU";

	public double? PowerWatts { get; set; }

	public double? PowerLimitWatts { get; set; }

	public double? TemperatureC { get; set; }

	public double? GraphicsMHz { get; set; }

	public double? MaxGraphicsMHz { get; set; }

	public double? UtilizationPercent { get; set; }

	public ulong? ThrottleReasons { get; set; }

	public int? PState { get; set; }

	public List<string> LimitingReasons
	{
		get
		{
			List<string> list = new List<string>();
			ulong? throttleReasons = ThrottleReasons;
			if (throttleReasons.HasValue)
			{
				ulong valueOrDefault = throttleReasons.GetValueOrDefault();
				if ((valueOrDefault & 4) != 0L)
				{
					list.Add("power limit");
				}
				if ((valueOrDefault & 0x20) != 0L)
				{
					list.Add("heat (driver)");
				}
				if ((valueOrDefault & 0x40) != 0L)
				{
					list.Add("heat (hardware)");
				}
				if ((valueOrDefault & 8) != 0L && (valueOrDefault & 0x40) == 0L && (valueOrDefault & 0x80) == 0L)
				{
					list.Add("hardware slowdown");
				}
				if ((valueOrDefault & 0x80) != 0L)
				{
					list.Add("power brake (external power supply)");
				}
				return list;
			}
			return list;
		}
	}

	public bool IsIdle
	{
		get
		{
			ulong? throttleReasons = ThrottleReasons;
			if (throttleReasons.HasValue)
			{
				return (throttleReasons.GetValueOrDefault() & 1) != 0;
			}
			return false;
		}
	}
}
