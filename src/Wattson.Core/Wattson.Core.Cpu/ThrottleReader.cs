using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Intrinsics.X86;
using System.Text;
using Microsoft.Win32;
using Wattson.Core.Native;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;

namespace Wattson.Core.Cpu;

public sealed class ThrottleReader : IDisposable
{
	private const string PerfAll = "\\Processor Information(*)\\% Processor Performance";

	private const string BusyAll = "\\Processor Information(*)\\% Processor Time";

	private const string Frequency = "\\Processor Information(_Total)\\Processor Frequency";

	private const string Busy = "\\Processor Information(_Total)\\% Processor Time";

	private const string Perf = "\\Processor Information(_Total)\\% Processor Performance";

	private const string Limit = "\\Processor Information(_Total)\\% Performance Limit";

	private const string LimitFlags = "\\Processor Information(_Total)\\Performance Limit Flags";

	private const string ZoneTemp = "\\Thermal Zone Information(*)\\Temperature";

	private const string ZoneTempPrecise = "\\Thermal Zone Information(*)\\High Precision Temperature";

	private const string ZonePassive = "\\Thermal Zone Information(*)\\% Passive Limit";

	private const string ZoneReasons = "\\Thermal Zone Information(*)\\Throttle Reasons";

	private readonly PdhQuery _query = new PdhQuery();

	private static readonly Lazy<(double? Base, double? Max, string? Name)> Cpuid = new Lazy<(double?, double?, string)>(ReadCpuid);

	public bool IsSupported { get; }

	public ThrottleReader()
	{
		IsSupported = _query.Add("\\Processor Information(_Total)\\Processor Frequency") & _query.Add("\\Processor Information(_Total)\\% Processor Performance");
		_query.Add("\\Processor Information(_Total)\\% Processor Time");
		_query.Add("\\Processor Information(*)\\% Processor Performance");
		_query.Add("\\Processor Information(*)\\% Processor Time");
		_query.Add("\\Processor Information(_Total)\\% Performance Limit");
		_query.Add("\\Processor Information(_Total)\\Performance Limit Flags");
		_query.Add("\\Thermal Zone Information(*)\\Temperature");
		_query.Add("\\Thermal Zone Information(*)\\High Precision Temperature");
		_query.Add("\\Thermal Zone Information(*)\\% Passive Limit");
		_query.Add("\\Thermal Zone Information(*)\\Throttle Reasons");
		_query.Collect();
	}

	public ThrottleSnapshot Read()
	{
		_query.Collect();
		double? num = _query.Value("\\Processor Information(_Total)\\Processor Frequency");
		double? num2 = _query.Value("\\Processor Information(_Total)\\% Processor Performance");
		double? busyPercent = _query.Value("\\Processor Information(_Total)\\% Processor Time");
		double? num3;
		double value;
		double? num4;
		if (!num.HasValue || !(num.GetValueOrDefault() > 0.0) || !num2.HasValue)
		{
			num3 = null;
		}
		else
		{
			num4 = num * num2;
			value = 100.0;
			num3 = num4 / value;
		}
		double? achievedMHz = num3;
		Dictionary<string, double> dictionary = _query.Instances("\\Processor Information(*)\\% Processor Performance");
		Dictionary<string, double> dictionary2 = _query.Instances("\\Processor Information(*)\\% Processor Time");
		double num5 = 0.0;
		double num6 = 0.0;
		foreach (KeyValuePair<string, double> item4 in dictionary)
		{
			item4.Deconstruct(out var key, out value);
			string text = key;
			double num7 = value;
			if (!text.Contains("_Total", StringComparison.OrdinalIgnoreCase) && dictionary2.TryGetValue(text, out var value2) && !(value2 < 5.0))
			{
				num5 += value2;
				num6 += num7 * value2;
			}
		}
		if (num5 > 0.0 && num.HasValue && num.GetValueOrDefault() > 0.0)
		{
			achievedMHz = num * (num6 / num5) / 100.0;
		}
		Dictionary<string, double> temps = _query.Instances("\\Thermal Zone Information(*)\\Temperature");
		Dictionary<string, double> precise = _query.Instances("\\Thermal Zone Information(*)\\High Precision Temperature");
		Dictionary<string, double> passive = _query.Instances("\\Thermal Zone Information(*)\\% Passive Limit");
		Dictionary<string, double> reasons = _query.Instances("\\Thermal Zone Information(*)\\Throttle Reasons");
		List<ThermalZone> zones = temps.Keys.Union(passive.Keys).Distinct().Select(delegate(string name)
		{
			double value4;
			double value5;
			double? num8 = ((precise.TryGetValue(name, out value4) && value4 > 0.0) ? new double?(value4 / 10.0) : ((temps.TryGetValue(name, out value5) && value5 > 0.0) ? new double?(value5) : ((double?)null)));
			ThermalZone obj2 = new ThermalZone
			{
				Name = name
			};
			double? temperatureC;
			if (num8.HasValue)
			{
				double valueOrDefault2 = num8.GetValueOrDefault();
				if (valueOrDefault2 > 200.0 && valueOrDefault2 < 450.0)
				{
					temperatureC = num8 - 273.15;
					goto IL_00d2;
				}
			}
			temperatureC = null;
			goto IL_00d2;
			IL_00d2:
			obj2.TemperatureC = temperatureC;
			obj2.PassiveLimitPercent = (passive.TryGetValue(name, out var value6) ? new double?(value6) : ((double?)null));
			obj2.ThrottleReasons = (reasons.TryGetValue(name, out var value7) ? new uint?((uint)value7) : ((uint?)null));
			return obj2;
		})
			.ToList();
		(double? Base, double? Max, string? Name) value3 = Cpuid.Value;
		double? item = value3.Base;
		double? item2 = value3.Max;
		string item3 = value3.Name;
		ThrottleSnapshot obj = new ThrottleSnapshot
		{
			CpuName = (item3 ?? RegistryCpuName()),
			AchievedMHz = achievedMHz,
			BaseMHz = (item ?? ((num.HasValue && num.GetValueOrDefault() > 0.0) ? num : ((double?)null))),
			CeilingMHz = item2,
			BusyPercent = busyPercent,
			PerformanceLimitPercent = _query.Value("\\Processor Information(_Total)\\% Performance Limit")
		};
		num4 = _query.Value("\\Processor Information(_Total)\\Performance Limit Flags");
		uint? performanceLimitFlags;
		if (num4.HasValue)
		{
			double valueOrDefault = num4.GetValueOrDefault();
			performanceLimitFlags = (uint)valueOrDefault;
		}
		else
		{
			performanceLimitFlags = null;
		}
		obj.PerformanceLimitFlags = performanceLimitFlags;
		obj.Zones = zones;
		return obj;
	}

	private static (double?, double?, string?) ReadCpuid()
	{
		if (!X86Base.IsSupported)
		{
			return (null, null, null);
		}
		try
		{
			int item = X86Base.CpuId(0, 0).Eax;
			double? item2 = null;
			double? item3 = null;
			if (item >= 22)
			{
				var (num, num2, _, _) = X86Base.CpuId(22, 0);
				if ((num & 0xFFFF) > 0)
				{
					item2 = num & 0xFFFF;
				}
				if ((num2 & 0xFFFF) > 0)
				{
					item3 = num2 & 0xFFFF;
				}
			}
			string text = null;
			if ((uint)X86Base.CpuId(int.MinValue, 0).Eax >= 2147483652u)
			{
				List<byte> list = new List<byte>();
				for (uint num3 = 2147483650u; num3 <= 2147483652u; num3++)
				{
					(int Eax, int Ebx, int Ecx, int Edx) tuple2 = X86Base.CpuId((int)num3, 0);
					int item4 = tuple2.Eax;
					int item5 = tuple2.Ebx;
					int item6 = tuple2.Ecx;
					int item7 = tuple2.Edx;
					int[] array = new int[4] { item4, item5, item6, item7 };
					foreach (int value in array)
					{
						list.AddRange(BitConverter.GetBytes(value));
					}
				}
				text = Encoding.ASCII.GetString(list.ToArray()).Trim('\0', ' ');
				if (text.Length == 0)
				{
					text = null;
				}
			}
			return (item2, item3, text);
		}
		catch
		{
			return (null, null, null);
		}
	}

	private static string? RegistryCpuName()
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0");
			return (registryKey?.GetValue("ProcessorNameString") as string)?.Trim();
		}
		catch
		{
			return null;
		}
	}

	public void Dispose()
	{
		_query.Dispose();
	}

	public static string? Reason(ThrottleSnapshot cpu, PowerSnapshot power, PowerModeState? mode)
	{
		double? fractionOfCeiling;
		if (cpu.Level <= ThrottleLevel.None)
		{
			if (cpu.IsBusy)
			{
				fractionOfCeiling = cpu.FractionOfCeiling;
				if (fractionOfCeiling.HasValue && fractionOfCeiling.GetValueOrDefault() < 0.85)
				{
					goto IL_0035;
				}
			}
			return null;
		}
		goto IL_0035;
		IL_0035:
		if (power.EnergySaverOn)
		{
			return "Held back by Energy saver";
		}
		ThermalZone thermalZone = cpu.Zones.FirstOrDefault((ThermalZone z) => z.IsLimiting);
		if (thermalZone != null)
		{
			fractionOfCeiling = thermalZone.TemperatureC;
			if (fractionOfCeiling.HasValue)
			{
				double valueOrDefault = fractionOfCeiling.GetValueOrDefault();
				return $"Held back by heat ({valueOrDefault:F0} °C)";
			}
			return "Held back by heat";
		}
		if (mode != null && mode.Overlay == Overlay.BestEfficiency && cpu.IsBusy)
		{
			return "Held back by the \"Best power efficiency\" power mode";
		}
		if (power.DrainingOnCharger)
		{
			return "The charger is not keeping up";
		}
		fractionOfCeiling = cpu.PerformanceLimitPercent;
		if (fractionOfCeiling.HasValue)
		{
			double valueOrDefault2 = fractionOfCeiling.GetValueOrDefault();
			if (valueOrDefault2 < 99.5)
			{
				return $"Windows reports the CPU capped at {valueOrDefault2:F0}%";
			}
		}
		return null;
	}
}
