using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Power;

public sealed class PowerReader : IDisposable
{
	private readonly BatteryReader _batteries = new BatteryReader();

	private readonly EnergyMeter _meter = new EnergyMeter();

	private NvidiaGpu? _gpu;

	private bool _gpuTried;

	private readonly bool _readGpu;

	private double _calibratedBaseRestWatts = 3.6;

	public bool HasEnergyMeter => _meter.IsAvailable;

	public bool HasNvml => _gpu != null;

	public PowerReader(bool readGpu = true)
	{
		_readGpu = readGpu;
	}

	public PowerSnapshot Read()
	{
		if (_readGpu && !_gpuTried)
		{
			_gpuTried = true;
			try
			{
				_gpu = NvidiaGpu.TryOpen();
			}
			catch
			{
				_gpu = null;
			}
		}
		SystemPower.Status? status = SystemPower.ReadStatus();
		SystemPower.BatteryState? batteryState = SystemPower.ReadBatteryState();
		List<BatteryInfo> list = _batteries.Read();
		EnergyMeter.Reading meters = _meter.Read();
		List<GpuReading> gpus;
		try
		{
			gpus = _gpu?.Read() ?? new List<GpuReading>();
		}
		catch
		{
			gpus = new List<GpuReading>();
		}
		bool flag = list.Count > 0 || (batteryState.HasValue && batteryState.GetValueOrDefault().BatteryPresent) || (status?.BatteryPresentFlag ?? false);
		bool? acOnline = status?.AcOnline ?? batteryState?.AcOnLine;
		if (!acOnline.HasValue && list.Count > 0)
		{
			acOnline = list.Any((BatteryInfo b) => b.OnLine);
		}
		double? num = null;
		List<BatteryInfo> list2 = list.Where((BatteryInfo b) => b.RateMilliWatts.HasValue).ToList();
		if (list2.Count > 0)
		{
			num = (double)list2.Sum((BatteryInfo b) => b.RateMilliWatts.Value) / 1000.0;
		}
		else if (batteryState.HasValue)
		{
			SystemPower.BatteryState valueOrDefault = batteryState.GetValueOrDefault();
			if (valueOrDefault.BatteryPresent && valueOrDefault.Rate != int.MinValue && valueOrDefault.Rate != 0)
			{
				num = (double)valueOrDefault.Rate / 1000.0;
			}
		}
		List<BatteryInfo> list3 = list.Where((BatteryInfo b) => !b.RelativeCapacity).ToList();
		double? num2 = ((list3.Count > 0 && list3.All((BatteryInfo b) => b.Capacity.HasValue)) ? new double?((double)list3.Sum((BatteryInfo b) => b.Capacity.Value) / 1000.0) : ((double?)null));
		double? num3 = ((list3.Count > 0 && list3.All((BatteryInfo b) => b.FullChargedCapacity.HasValue)) ? new double?((double)list3.Sum((BatteryInfo b) => b.FullChargedCapacity.Value) / 1000.0) : ((double?)null));
		double? designWh = ((list3.Count > 0 && list3.All((BatteryInfo b) => b.DesignedCapacity.HasValue)) ? new double?((double)list3.Sum((BatteryInfo b) => b.DesignedCapacity.Value) / 1000.0) : ((double?)null));
		int? num4 = status?.Percent;
		if (!num4.HasValue && num2.HasValue && num2.GetValueOrDefault() > 0.0 && num3.HasValue && num3.GetValueOrDefault() > 0.0)
		{
			num4 = (int)Math.Round(Math.Clamp(100.0 * num2.Value / num3.Value, 0.0, 100.0));
		}
		uint? num5 = list.Select((BatteryInfo b) => b.VoltageMilliVolts).FirstOrDefault((uint? v) => v.HasValue);
		double? num6;
		if (num5.HasValue)
		{
			uint valueOrDefault2 = num5.GetValueOrDefault();
			num6 = (double)valueOrDefault2 / 1000.0;
		}
		else
		{
			num6 = null;
		}
		double? batteryVolts = num6;
		int? num7 = null;
		int? num8 = list.Select((BatteryInfo b) => b.EstimatedSeconds).FirstOrDefault((int? e) => e.HasValue);
		if (acOnline != true && num8.HasValue && num8.GetValueOrDefault() > 0)
		{
			num7 = num8.Value / 60;
		}
		else
		{
			if (acOnline != true && batteryState.HasValue)
			{
				SystemPower.BatteryState valueOrDefault3 = batteryState.GetValueOrDefault();
				if (valueOrDefault3.Discharging)
				{
					uint estimatedTime = valueOrDefault3.EstimatedTime;
					if (estimatedTime != 0 && estimatedTime < uint.MaxValue)
					{
						num7 = (int)(valueOrDefault3.EstimatedTime / 60);
						goto IL_078a;
					}
				}
			}
			if (acOnline != true && num.HasValue && num.GetValueOrDefault() < -0.5 && num2.HasValue && num2.GetValueOrDefault() > 0.0)
			{
				num7 = (int)(num2.Value / (0.0 - num.Value) * 60.0);
			}
		}
		goto IL_078a;
		IL_0621:
		object obj3;
		int? minutesToFull;
		((PowerSnapshot)obj3).MinutesToFull = minutesToFull;
		((PowerSnapshot)obj3).BatteryCritical = list.Any((BatteryInfo b) => b.Critical);
		((PowerSnapshot)obj3).Batteries = list;
		((PowerSnapshot)obj3).EnergySaverOn = status?.EnergySaverOn ?? false;
		((PowerSnapshot)obj3).Meters = meters;
		((PowerSnapshot)obj3).Gpus = gpus;
		PowerSnapshot powerSnapshot = (PowerSnapshot)obj3;
		double valueOrDefault4 = powerSnapshot.ComponentWatts.GetValueOrDefault();
		if (powerSnapshot.SystemWatts.HasValue && valueOrDefault4 > 0.1)
		{
			double num9 = Math.Clamp(powerSnapshot.SystemWatts.Value - valueOrDefault4, 1.5, 18.0);
			_calibratedBaseRestWatts = 0.8 * _calibratedBaseRestWatts + 0.2 * Math.Max(1.5, num9 - 0.06 * valueOrDefault4);
		}
		if (powerSnapshot.HasBattery)
		{
			powerSnapshot.RestOfSystemWatts = Math.Round(_calibratedBaseRestWatts + 0.06 * valueOrDefault4, 2);
		}
		return (PowerSnapshot)obj3;
		IL_078a:
		int? num10 = null;
		if (num.HasValue && num.GetValueOrDefault() > 0.5 && num2.HasValue && num3.HasValue && num3 > num2)
		{
			num10 = (int)((num3.Value - num2.Value) / num.Value * 60.0);
		}
		obj3 = new PowerSnapshot
		{
			AcOnline = acOnline,
			HasBattery = flag,
			BatteryPercent = (flag ? num4 : ((int?)null)),
			BatteryCharging = (list.Any((BatteryInfo b) => b.Charging) || (batteryState?.Charging ?? false)),
			BatteryDischarging = (list.Any((BatteryInfo b) => b.Discharging) || (batteryState?.Discharging ?? false)),
			BatteryWatts = (flag ? num : ((double?)null)),
			BatteryVolts = batteryVolts,
			RemainingWh = num2,
			FullWh = num3,
			DesignWh = designWh
		};
		int? minutesToEmpty;
		if (num7.HasValue)
		{
			int valueOrDefault5 = num7.GetValueOrDefault();
			if (valueOrDefault5 > 0 && valueOrDefault5 < 2880)
			{
				minutesToEmpty = num7;
				goto IL_093f;
			}
		}
		minutesToEmpty = null;
		goto IL_093f;
		IL_093f:
		((PowerSnapshot)obj3).MinutesToEmpty = minutesToEmpty;
		if (num10.HasValue)
		{
			int valueOrDefault6 = num10.GetValueOrDefault();
			if (valueOrDefault6 > 0 && valueOrDefault6 < 2880)
			{
				minutesToFull = num10;
				goto IL_0621;
			}
		}
		minutesToFull = null;
		goto IL_0621;
	}

	public void Dispose()
	{
		_meter.Dispose();
		_gpu?.Dispose();
	}
}
