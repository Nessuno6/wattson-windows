using System;

namespace Wattson.Core.Power;

public sealed class BatteryInfo
{
	public string DevicePath { get; set; } = "";

	public string? Name { get; set; }

	public string? Manufacturer { get; set; }

	public string? Serial { get; set; }

	public string? UniqueId { get; set; }

	public string? Chemistry { get; set; }

	public DateOnly? ManufactureDate { get; set; }

	public bool RelativeCapacity { get; set; }

	public bool IsShortTerm { get; set; }

	public uint? DesignedCapacity { get; set; }

	public uint? FullChargedCapacity { get; set; }

	public uint? CycleCount { get; set; }

	public uint PowerState { get; set; }

	public uint? Capacity { get; set; }

	public uint? VoltageMilliVolts { get; set; }

	public int? RateMilliWatts { get; set; }

	public double? TemperatureC { get; set; }

	public int? EstimatedSeconds { get; set; }

	public bool OnLine => (PowerState & 1) != 0;

	public bool Discharging => (PowerState & 2) != 0;

	public bool Charging => (PowerState & 4) != 0;

	public bool Critical => (PowerState & 8) != 0;

	public double? CapacityPercent
	{
		get
		{
			if (DesignedCapacity.GetValueOrDefault() != 0)
			{
				uint? fullChargedCapacity = FullChargedCapacity;
				if (fullChargedCapacity.HasValue && fullChargedCapacity.GetValueOrDefault() != 0 && !RelativeCapacity)
				{
					return 100.0 * (double)FullChargedCapacity.Value / (double)DesignedCapacity.Value;
				}
			}
			return null;
		}
	}
}
