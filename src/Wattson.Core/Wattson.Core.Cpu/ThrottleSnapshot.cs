using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Cpu;

public sealed class ThrottleSnapshot
{
	public string? CpuName { get; set; }

	public double? AchievedMHz { get; set; }

	public double? BaseMHz { get; set; }

	public double? CeilingMHz { get; set; }

	public double? BusyPercent { get; set; }

	public double? PerformanceLimitPercent { get; set; }

	public uint? PerformanceLimitFlags { get; set; }

	public List<ThermalZone> Zones { get; set; } = new List<ThermalZone>();

	public double? FractionOfCeiling
	{
		get
		{
			double? achievedMHz = AchievedMHz;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault = achievedMHz.GetValueOrDefault();
				achievedMHz = CeilingMHz;
				if (achievedMHz.HasValue && achievedMHz.GetValueOrDefault() > 0.0)
				{
					return valueOrDefault / CeilingMHz.Value;
				}
			}
			return null;
		}
	}

	public bool IsBusy
	{
		get
		{
			double? busyPercent = BusyPercent;
			if (busyPercent.HasValue)
			{
				return busyPercent.GetValueOrDefault() > 40.0;
			}
			return false;
		}
	}

	public bool HasSpeed => AchievedMHz.HasValue;

	public ThrottleLevel SpeedLevel
	{
		get
		{
			if (IsBusy)
			{
				double? fractionOfCeiling = FractionOfCeiling;
				if (fractionOfCeiling.HasValue)
				{
					double valueOrDefault = fractionOfCeiling.GetValueOrDefault();
					if (!(valueOrDefault >= 0.85))
					{
						if (!(valueOrDefault >= 0.75))
						{
							if (valueOrDefault >= 0.6)
							{
								return ThrottleLevel.Moderate;
							}
							return ThrottleLevel.Heavy;
						}
						return ThrottleLevel.Slight;
					}
					return ThrottleLevel.None;
				}
			}
			return ThrottleLevel.None;
		}
	}

	public ThrottleLevel LimitLevel
	{
		get
		{
			List<double> list = new List<double>();
			double? performanceLimitPercent = PerformanceLimitPercent;
			if (performanceLimitPercent.HasValue)
			{
				double valueOrDefault = performanceLimitPercent.GetValueOrDefault();
				list.Add(valueOrDefault);
			}
			list.AddRange(from z in Zones
				where z.PassiveLimitPercent.HasValue
				select z.PassiveLimitPercent.Value);
			ThrottleLevel throttleLevel = ThrottleLevel.None;
			if (list.Count > 0)
			{
				double num = list.Min();
				throttleLevel = ((!(num >= 99.5)) ? ((num >= 90.0) ? ThrottleLevel.Slight : ((!(num >= 75.0)) ? ThrottleLevel.Heavy : ThrottleLevel.Moderate)) : ThrottleLevel.None);
			}
			if (throttleLevel == ThrottleLevel.None && Zones.Any(delegate(ThermalZone z)
			{
				uint? throttleReasons = z.ThrottleReasons;
				return throttleReasons.HasValue && throttleReasons.GetValueOrDefault() != 0;
			}))
			{
				throttleLevel = ThrottleLevel.Slight;
			}
			return throttleLevel;
		}
	}

	public ThrottleLevel Level => (ThrottleLevel)Math.Max((int)SpeedLevel, (int)LimitLevel);

	public bool HeatIsLimiting => Zones.Any((ThermalZone z) => z.IsLimiting);
}
