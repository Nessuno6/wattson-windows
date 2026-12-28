using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Power;

public sealed class PowerSnapshot
{
	public DateTime At { get; set; } = DateTime.Now;

	public bool? AcOnline { get; set; }

	public bool HasBattery { get; set; }

	public int? BatteryPercent { get; set; }

	public bool BatteryCharging { get; set; }

	public bool BatteryDischarging { get; set; }

	public double? BatteryWatts { get; set; }

	public double? BatteryVolts { get; set; }

	public double? RemainingWh { get; set; }

	public double? FullWh { get; set; }

	public double? DesignWh { get; set; }

	public int? MinutesToEmpty { get; set; }

	public int? MinutesToFull { get; set; }

	public bool BatteryCritical { get; set; }

	public List<BatteryInfo> Batteries { get; set; } = new List<BatteryInfo>();

	public bool EnergySaverOn { get; set; }

	public EnergyMeter.Reading Meters { get; set; } = new EnergyMeter.Reading();

	public List<GpuReading> Gpus { get; set; } = new List<GpuReading>();

	public double? RestOfSystemWatts { get; set; }

	public double? UsbBusWatts { get; set; }

	public bool ExternalPower => AcOnline ?? (!HasBattery);

	public double? SystemWatts
	{
		get
		{
			if (HasBattery && AcOnline == false)
			{
				double? batteryWatts = BatteryWatts;
				if (batteryWatts.HasValue && batteryWatts.GetValueOrDefault() < 0.0)
				{
					return 0.0 - BatteryWatts;
				}
			}
			return null;
		}
	}

	public double? ComponentWatts
	{
		get
		{
			double num = 0.0;
			bool flag = false;
			double? packageWatts = Meters.PackageWatts;
			if (packageWatts.HasValue)
			{
				double valueOrDefault = packageWatts.GetValueOrDefault();
				num += valueOrDefault;
				flag = true;
			}
			packageWatts = Meters.MemoryWatts;
			if (packageWatts.HasValue)
			{
				double valueOrDefault2 = packageWatts.GetValueOrDefault();
				num += valueOrDefault2;
				flag = true;
			}
			foreach (GpuReading gpu in Gpus)
			{
				packageWatts = gpu.PowerWatts;
				if (packageWatts.HasValue)
				{
					double valueOrDefault3 = packageWatts.GetValueOrDefault();
					num += valueOrDefault3;
					flag = true;
				}
			}
			if (!flag)
			{
				return null;
			}
			return num;
		}
	}

	public double EffectiveRestOfSystemWatts
	{
		get
		{
			double? systemWatts = SystemWatts;
			if (systemWatts.HasValue)
			{
				return Math.Max(0.0, systemWatts.GetValueOrDefault() - ComponentWatts.GetValueOrDefault());
			}
			if (HasBattery && AcOnline == true)
			{
				double num = RestOfSystemWatts ?? (3.6 + 0.06 * ComponentWatts.GetValueOrDefault());
				return Math.Max(0.0, num + UsbBusWatts.GetValueOrDefault());
			}
			return Math.Max(0.0, RestOfSystemWatts.GetValueOrDefault() + UsbBusWatts.GetValueOrDefault());
		}
	}

	public double? FullSystemLoadWatts
	{
		get
		{
			double? systemWatts = SystemWatts;
			if (systemWatts.HasValue)
			{
				return systemWatts.GetValueOrDefault();
			}
			double? componentWatts = ComponentWatts;
			if (componentWatts.HasValue)
			{
				return componentWatts.GetValueOrDefault() + EffectiveRestOfSystemWatts;
			}
			return null;
		}
	}

	public double? TotalLoadWatts
	{
		get
		{
			double? systemWatts = SystemWatts;
			if (systemWatts.HasValue)
			{
				return systemWatts.GetValueOrDefault();
			}
			double? fullSystemLoadWatts = FullSystemLoadWatts;
			double? batteryWatts = BatteryWatts;
			if (AcOnline == true && batteryWatts.HasValue && batteryWatts.GetValueOrDefault() > 0.05)
			{
				return fullSystemLoadWatts.GetValueOrDefault() + batteryWatts.GetValueOrDefault();
			}
			return fullSystemLoadWatts;
		}
	}

	public double? HeadlineWatts
	{
		get
		{
			double? systemWatts = SystemWatts;
			if (systemWatts.HasValue)
			{
				double valueOrDefault = systemWatts.GetValueOrDefault();
				return 0.0 - valueOrDefault;
			}
			double? fullSystemLoadWatts = FullSystemLoadWatts;
			double? batteryWatts = BatteryWatts;
			if (AcOnline == true && batteryWatts.HasValue && batteryWatts.GetValueOrDefault() > 0.05)
			{
				return fullSystemLoadWatts.GetValueOrDefault() + batteryWatts.GetValueOrDefault();
			}
			return fullSystemLoadWatts;
		}
	}

	public string HeadlineLabel
	{
		get
		{
			if (SystemWatts.HasValue)
			{
				return "whole system, from the battery";
			}
			double? batteryWatts = BatteryWatts;
			if (AcOnline == true && batteryWatts.HasValue && batteryWatts.GetValueOrDefault() > 0.05)
			{
				double? fullSystemLoadWatts = FullSystemLoadWatts;
				if (fullSystemLoadWatts.HasValue)
				{
					return $"USB-C total: system full load ({fullSystemLoadWatts.Value:0.0} W) + battery (+{batteryWatts.Value:0.0} W)";
				}
				return "into battery, charging";
			}
			if (AcOnline == true && FullSystemLoadWatts.HasValue)
			{
				return "USB-C total: system full load";
			}
			return ComponentLabel;
		}
	}

	public string ComponentLabel
	{
		get
		{
			List<string> list = new List<string>();
			if (Meters.PackageWatts.HasValue)
			{
				list.Add("CPU");
			}
			if (Meters.MemoryWatts.HasValue)
			{
				list.Add("memory");
			}
			if (Gpus.Any((GpuReading g) => g.PowerWatts.HasValue))
			{
				list.Add((Gpus.Count((GpuReading g) => g.PowerWatts.HasValue) > 1) ? "GPUs" : "GPU");
			}
			if (list.Count != 0)
			{
				return string.Join(" + ", list) + ", measured";
			}
			return "nothing measured";
		}
	}

	public string? BatteryState
	{
		get
		{
			if (!HasBattery)
			{
				return null;
			}
			double? batteryWatts = BatteryWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault = batteryWatts.GetValueOrDefault();
				if (Math.Abs(valueOrDefault) > 0.05)
				{
					if (!(valueOrDefault > 0.0))
					{
						return "draining";
					}
					return "charging";
				}
			}
			if (BatteryCharging)
			{
				return "charging";
			}
			if (BatteryDischarging)
			{
				return "draining";
			}
			if (!ExternalPower)
			{
				return null;
			}
			return "holding";
		}
	}

	public bool IsCharging
	{
		get
		{
			double? batteryWatts = BatteryWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault = batteryWatts.GetValueOrDefault();
				if (Math.Abs(valueOrDefault) > 0.05)
				{
					return valueOrDefault > 0.0;
				}
			}
			return BatteryCharging;
		}
	}

	public bool DrainingOnCharger
	{
		get
		{
			if (HasBattery && AcOnline == true)
			{
				double? batteryWatts = BatteryWatts;
				if (batteryWatts.HasValue)
				{
					return batteryWatts.GetValueOrDefault() < -1.0;
				}
				return false;
			}
			return false;
		}
	}

	public double? CapacityPercent
	{
		get
		{
			double? designWh = DesignWh;
			if (designWh.HasValue && designWh.GetValueOrDefault() > 0.0)
			{
				designWh = FullWh;
				if (designWh.HasValue && designWh.GetValueOrDefault() > 0.0)
				{
					return 100.0 * FullWh.Value / DesignWh.Value;
				}
			}
			return null;
		}
	}

	public int? CycleCount => (int?)Batteries.Select((BatteryInfo b) => b.CycleCount).FirstOrDefault((uint? c) => c.HasValue);

	public double? TemperatureC => Batteries.Select((BatteryInfo b) => b.TemperatureC).FirstOrDefault((double? t) => t.HasValue);

	public string? RuntimeSummary
	{
		get
		{
			if (IsCharging)
			{
				int? minutesToFull = MinutesToFull;
				if (minutesToFull.HasValue && minutesToFull.GetValueOrDefault() > 0)
				{
					return Format.Duration(MinutesToFull.Value) + " until full";
				}
			}
			if (!IsCharging && !ExternalPower)
			{
				int? minutesToEmpty = MinutesToEmpty;
				if (minutesToEmpty.HasValue && minutesToEmpty.GetValueOrDefault() > 0)
				{
					return Format.Duration(MinutesToEmpty.Value) + " left";
				}
			}
			return null;
		}
	}
}
