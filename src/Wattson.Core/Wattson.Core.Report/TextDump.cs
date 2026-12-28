using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core.Report;

public static class TextDump
{
	public static string Render(Reading reading)
	{
		StringBuilder stringBuilder = new StringBuilder();
		PowerSection(stringBuilder, reading);
		stringBuilder.AppendLine();
		CpuSection(stringBuilder, reading);
		stringBuilder.AppendLine();
		Usb4Section(stringBuilder, reading);
		stringBuilder.AppendLine();
		PortsSection(stringBuilder, reading);
		stringBuilder.AppendLine();
		DisplaysSection(stringBuilder, reading);
		stringBuilder.AppendLine();
		FaultsSection(stringBuilder, reading);
		return stringBuilder.ToString();
	}

	private static void PowerSection(StringBuilder s, Reading reading)
	{
		PowerSnapshot power = reading.Power;
		s.AppendLine("=== POWER ===");
		StringBuilder stringBuilder = s;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
		handler.AppendLiteral("External power:  ");
		bool? acOnline = power.AcOnline;
		string key = ((!acOnline.HasValue) ? "unknown" : ((acOnline != true) ? "no" : "yes"));
		handler.AppendFormatted(key);
		stringBuilder2.AppendLine(ref handler);
		double? batteryWatts;
		if (power.HasBattery)
		{
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(18, 2, stringBuilder);
			handler.AppendLiteral("Battery:         ");
			handler.AppendFormatted(power.BatteryPercent?.ToString() ?? "?");
			handler.AppendLiteral("%");
			string batteryState = power.BatteryState;
			handler.AppendFormatted((batteryState != null) ? (", " + batteryState) : "");
			stringBuilder3.AppendLine(ref handler);
			batteryWatts = power.BatteryWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("Battery flow:    ");
				handler.AppendFormatted(Format.SignedWatts(valueOrDefault));
				stringBuilder4.AppendLine(ref handler);
			}
			batteryWatts = power.SystemWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault2 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(43, 1, stringBuilder);
				handler.AppendLiteral("System draw:     ");
				handler.AppendFormatted(Format.Watts(valueOrDefault2));
				handler.AppendLiteral(" (measured by the battery)");
				stringBuilder5.AppendLine(ref handler);
			}
			batteryWatts = power.BatteryVolts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault3 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder6 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(19, 1, stringBuilder);
				handler.AppendLiteral("Pack voltage:    ");
				handler.AppendFormatted(valueOrDefault3, "0.000");
				handler.AppendLiteral(" V");
				stringBuilder6.AppendLine(ref handler);
			}
			batteryWatts = power.RemainingWh;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault4 = batteryWatts.GetValueOrDefault();
				batteryWatts = power.FullWh;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault5 = batteryWatts.GetValueOrDefault();
					stringBuilder = s;
					StringBuilder stringBuilder7 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(27, 2, stringBuilder);
					handler.AppendLiteral("Charge:          ");
					handler.AppendFormatted(valueOrDefault4, "0.00");
					handler.AppendLiteral(" Wh of ");
					handler.AppendFormatted(valueOrDefault5, "0.00");
					handler.AppendLiteral(" Wh");
					stringBuilder7.AppendLine(ref handler);
				}
			}
			int? minutesToEmpty = power.MinutesToEmpty;
			if (minutesToEmpty.HasValue)
			{
				int valueOrDefault6 = minutesToEmpty.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder8 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(37, 1, stringBuilder);
				handler.AppendLiteral("Runs for:        ");
				handler.AppendFormatted(Format.Duration(valueOrDefault6));
				handler.AppendLiteral(" at the current draw");
				stringBuilder8.AppendLine(ref handler);
			}
			minutesToEmpty = power.MinutesToFull;
			if (minutesToEmpty.HasValue)
			{
				int valueOrDefault7 = minutesToEmpty.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder9 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("Full in:         ");
				handler.AppendFormatted(Format.Duration(valueOrDefault7));
				stringBuilder9.AppendLine(ref handler);
			}
			List<string> list = new List<string>();
			batteryWatts = power.CapacityPercent;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault8 = batteryWatts.GetValueOrDefault();
				list.Add($"{valueOrDefault8:0.0}% of design capacity");
			}
			minutesToEmpty = power.CycleCount;
			if (minutesToEmpty.HasValue)
			{
				int valueOrDefault9 = minutesToEmpty.GetValueOrDefault();
				list.Add($"{valueOrDefault9} cycles");
			}
			batteryWatts = power.TemperatureC;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault10 = batteryWatts.GetValueOrDefault();
				list.Add($"{valueOrDefault10:0.0} °C");
			}
			if (list.Count > 0)
			{
				stringBuilder = s;
				StringBuilder stringBuilder10 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("Condition:       ");
				handler.AppendFormatted(string.Join(" · ", list));
				stringBuilder10.AppendLine(ref handler);
			}
			foreach (BatteryInfo battery in power.Batteries)
			{
				stringBuilder = s;
				StringBuilder stringBuilder11 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(21, 3, stringBuilder);
				handler.AppendLiteral("  Pack:          ");
				handler.AppendFormatted(battery.Name ?? "?");
				handler.AppendLiteral(" by ");
				handler.AppendFormatted(battery.Manufacturer ?? "?");
				handler.AppendFormatted((battery.Chemistry != null) ? (", " + battery.Chemistry) : "");
				stringBuilder11.AppendLine(ref handler);
				if (battery.Serial != null)
				{
					stringBuilder = s;
					StringBuilder stringBuilder12 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
					handler.AppendLiteral("  Serial:        ");
					handler.AppendFormatted(battery.Serial);
					stringBuilder12.AppendLine(ref handler);
				}
				DateOnly? manufactureDate = battery.ManufactureDate;
				if (manufactureDate.HasValue)
				{
					DateOnly valueOrDefault11 = manufactureDate.GetValueOrDefault();
					stringBuilder = s;
					StringBuilder stringBuilder13 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
					handler.AppendLiteral("  Made:          ");
					handler.AppendFormatted(valueOrDefault11, "yyyy-MM-dd");
					stringBuilder13.AppendLine(ref handler);
				}
				if (battery.RelativeCapacity)
				{
					s.AppendLine("  Note:          capacity reported in relative units; no watts can be derived");
				}
			}
			if (power.DrainingOnCharger)
			{
				s.AppendLine("WARNING:         the battery is going down while on external power");
			}
		}
		else
		{
			s.AppendLine("Battery:         none");
		}
		stringBuilder = s;
		StringBuilder stringBuilder14 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
		handler.AppendLiteral("Energy saver:    ");
		handler.AppendFormatted(power.EnergySaverOn ? "on" : "off");
		stringBuilder14.AppendLine(ref handler);
		if (power.Meters.HasAnything)
		{
			batteryWatts = power.Meters.PackageWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault12 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder15 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(24, 1, stringBuilder);
				handler.AppendLiteral("CPU package:     ");
				handler.AppendFormatted(Format.Watts(valueOrDefault12));
				handler.AppendLiteral(" (RAPL)");
				stringBuilder15.AppendLine(ref handler);
			}
			batteryWatts = power.Meters.CoresWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault13 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder16 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("  CPU cores:     ");
				handler.AppendFormatted(Format.Watts(valueOrDefault13));
				stringBuilder16.AppendLine(ref handler);
			}
			batteryWatts = power.Meters.GraphicsWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault14 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder17 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("  Integrated GPU:");
				handler.AppendFormatted<string>(Format.Watts(valueOrDefault14), 10);
				stringBuilder17.AppendLine(ref handler);
			}
			batteryWatts = power.Meters.MemoryWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault15 = batteryWatts.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder18 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(24, 1, stringBuilder);
				handler.AppendLiteral("Memory:          ");
				handler.AppendFormatted(Format.Watts(valueOrDefault15));
				handler.AppendLiteral(" (RAPL)");
				stringBuilder18.AppendLine(ref handler);
			}
			foreach (KeyValuePair<string, double> item in power.Meters.Meters.Where((KeyValuePair<string, double> m) => !m.Key.StartsWith("rapl_", StringComparison.OrdinalIgnoreCase)))
			{
				item.Deconstruct(out key, out var value);
				string value2 = key;
				double watts = value;
				stringBuilder = s;
				StringBuilder stringBuilder19 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 2, stringBuilder);
				handler.AppendLiteral("Meter ");
				handler.AppendFormatted(value2);
				handler.AppendLiteral(": ");
				handler.AppendFormatted(Format.Watts(watts));
				stringBuilder19.AppendLine(ref handler);
			}
		}
		else
		{
			s.AppendLine("Energy meters:   none on this machine");
		}
		foreach (GpuReading gpu in power.Gpus)
		{
			List<string> list2 = new List<string>();
			batteryWatts = gpu.PowerWatts;
			if (batteryWatts.HasValue)
			{
				string text = Format.Watts(batteryWatts.GetValueOrDefault());
				batteryWatts = gpu.PowerLimitWatts;
				object obj;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault16 = batteryWatts.GetValueOrDefault();
					obj = $" of {valueOrDefault16:0} W limit";
				}
				else
				{
					obj = "";
				}
				list2.Add(text + (string)obj);
			}
			batteryWatts = gpu.TemperatureC;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault17 = batteryWatts.GetValueOrDefault();
				list2.Add($"{valueOrDefault17:0} °C");
			}
			batteryWatts = gpu.GraphicsMHz;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault18 = batteryWatts.GetValueOrDefault();
				string text2 = $"{valueOrDefault18:0} MHz";
				batteryWatts = gpu.MaxGraphicsMHz;
				object obj2;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault19 = batteryWatts.GetValueOrDefault();
					obj2 = $" of {valueOrDefault19:0}";
				}
				else
				{
					obj2 = "";
				}
				list2.Add(text2 + (string)obj2);
			}
			batteryWatts = gpu.UtilizationPercent;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault20 = batteryWatts.GetValueOrDefault();
				list2.Add($"{valueOrDefault20:0}% busy");
			}
			int? pState = gpu.PState;
			if (pState.HasValue)
			{
				int valueOrDefault21 = pState.GetValueOrDefault();
				list2.Add($"P{valueOrDefault21}");
			}
			stringBuilder = s;
			StringBuilder stringBuilder20 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(6, 2, stringBuilder);
			handler.AppendLiteral("GPU ");
			handler.AppendFormatted(gpu.Name);
			handler.AppendLiteral(": ");
			handler.AppendFormatted(string.Join(" · ", list2));
			stringBuilder20.AppendLine(ref handler);
			if (gpu.LimitingReasons.Count > 0)
			{
				stringBuilder = s;
				StringBuilder stringBuilder21 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(16, 1, stringBuilder);
				handler.AppendLiteral("  Held back by: ");
				handler.AppendFormatted(string.Join(", ", gpu.LimitingReasons));
				stringBuilder21.AppendLine(ref handler);
			}
		}
		batteryWatts = power.ComponentWatts;
		if (batteryWatts.HasValue)
		{
			double valueOrDefault22 = batteryWatts.GetValueOrDefault();
			stringBuilder = s;
			StringBuilder stringBuilder22 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(20, 2, stringBuilder);
			handler.AppendLiteral("Measured parts:  ");
			handler.AppendFormatted(Format.Watts(valueOrDefault22));
			handler.AppendLiteral(" (");
			handler.AppendFormatted(power.ComponentLabel);
			handler.AppendLiteral(")");
			stringBuilder22.AppendLine(ref handler);
		}
		if (power.EffectiveRestOfSystemWatts > 0.05)
		{
			StringBuilder stringBuilder23 = s;
			StringBuilder stringBuilder24 = stringBuilder23;
			StringBuilder.AppendInterpolatedStringHandler handler2 = new StringBuilder.AppendInterpolatedStringHandler(39, 1, stringBuilder23);
			handler2.AppendLiteral("Rest of system:  ");
			handler2.AppendFormatted(Format.Watts(power.EffectiveRestOfSystemWatts));
			handler2.AppendLiteral(" (display, board, USB)");
			stringBuilder24.AppendLine(ref handler2);
		}
		if (power.FullSystemLoadWatts.HasValue)
		{
			StringBuilder stringBuilder23 = s;
			StringBuilder stringBuilder25 = stringBuilder23;
			StringBuilder.AppendInterpolatedStringHandler handler2 = new StringBuilder.AppendInterpolatedStringHandler(49, 1, stringBuilder23);
			handler2.AppendLiteral("System full load:");
			handler2.AppendFormatted<string>(Format.Watts(power.FullSystemLoadWatts.Value), 9);
			handler2.AppendLiteral(" (CPU + memory + rest of system)");
			stringBuilder25.AppendLine(ref handler2);
		}
		if (power.AcOnline == true && power.TotalLoadWatts.HasValue)
		{
			StringBuilder stringBuilder23 = s;
			StringBuilder stringBuilder26 = stringBuilder23;
			StringBuilder.AppendInterpolatedStringHandler handler2 = new StringBuilder.AppendInterpolatedStringHandler(20, 2, stringBuilder23);
			handler2.AppendLiteral("USB-C total load:");
			handler2.AppendFormatted<string>(Format.Watts(power.TotalLoadWatts.Value), 9);
			handler2.AppendLiteral(" (");
			handler2.AppendFormatted(power.HeadlineLabel);
			handler2.AppendLiteral(")");
			stringBuilder26.AppendLine(ref handler2);
		}
		PowerModeState mode = reading.Mode;
		if (mode == null)
		{
			return;
		}
		stringBuilder = s;
		StringBuilder stringBuilder27 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
		handler.AppendLiteral("Power plan:      ");
		handler.AppendFormatted(mode.SchemeName ?? mode.Scheme?.ToString() ?? "?");
		stringBuilder27.AppendLine(ref handler);
		if (mode.OverlayAvailable)
		{
			stringBuilder = s;
			StringBuilder stringBuilder28 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("Power mode:      ");
			handler.AppendFormatted(PowerModeControl.Label(mode.Overlay));
			stringBuilder28.AppendLine(ref handler);
		}
		if (mode.Effective != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder29 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("In effect:       ");
			handler.AppendFormatted(mode.Effective);
			stringBuilder29.AppendLine(ref handler);
		}
		uint? energySaverThresholdDc = mode.EnergySaverThresholdDc;
		if (!energySaverThresholdDc.HasValue)
		{
			return;
		}
		uint valueOrDefault23 = energySaverThresholdDc.GetValueOrDefault();
		string text3 = $"Energy saver at: {valueOrDefault23}% on battery";
		energySaverThresholdDc = mode.EnergySaverThresholdAc;
		object obj3;
		if (energySaverThresholdDc.HasValue)
		{
			uint valueOrDefault24 = energySaverThresholdDc.GetValueOrDefault();
			if (valueOrDefault24 != 0)
			{
				obj3 = $", {valueOrDefault24}% plugged in";
				goto IL_0e57;
			}
		}
		obj3 = "";
		goto IL_0e57;
		IL_0e57:
		s.AppendLine(text3 + (string)obj3);
	}

	private static void CpuSection(StringBuilder s, Reading reading)
	{
		s.AppendLine("=== CPU ===");
		ThrottleSnapshot cpu = reading.Cpu;
		if (cpu == null)
		{
			s.AppendLine("Processor counters are not readable on this machine.");
			return;
		}
		StringBuilder stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler;
		if (cpu.CpuName != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder2 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("Processor:       ");
			handler.AppendFormatted(cpu.CpuName);
			stringBuilder2.AppendLine(ref handler);
		}
		double? achievedMHz = cpu.AchievedMHz;
		if (achievedMHz.HasValue)
		{
			double valueOrDefault = achievedMHz.GetValueOrDefault();
			achievedMHz = cpu.CeilingMHz;
			object obj;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault2 = achievedMHz.GetValueOrDefault();
				obj = " of " + Format.GHz(valueOrDefault2) + " maximum";
			}
			else
			{
				achievedMHz = cpu.BaseMHz;
				if (achievedMHz.HasValue)
				{
					double valueOrDefault3 = achievedMHz.GetValueOrDefault();
					obj = " (base " + Format.GHz(valueOrDefault3) + ", maximum not declared)";
				}
				else
				{
					obj = "";
				}
			}
			string value = (string)obj;
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder);
			handler.AppendLiteral("Running at:      ");
			handler.AppendFormatted(Format.GHz(valueOrDefault));
			handler.AppendFormatted(value);
			stringBuilder3.AppendLine(ref handler);
		}
		achievedMHz = cpu.BusyPercent;
		if (achievedMHz.HasValue)
		{
			double valueOrDefault4 = achievedMHz.GetValueOrDefault();
			stringBuilder = s;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(18, 1, stringBuilder);
			handler.AppendLiteral("Busy:            ");
			handler.AppendFormatted(valueOrDefault4, "0");
			handler.AppendLiteral("%");
			stringBuilder4.AppendLine(ref handler);
		}
		achievedMHz = cpu.PerformanceLimitPercent;
		if (!achievedMHz.HasValue)
		{
			goto IL_0234;
		}
		double valueOrDefault5 = achievedMHz.GetValueOrDefault();
		stringBuilder = s;
		StringBuilder stringBuilder5 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(18, 2, stringBuilder);
		handler.AppendLiteral("Perf. limit:     ");
		handler.AppendFormatted(valueOrDefault5, "0");
		handler.AppendLiteral("%");
		uint? performanceLimitFlags = cpu.PerformanceLimitFlags;
		object obj2;
		if (performanceLimitFlags.HasValue)
		{
			uint valueOrDefault6 = performanceLimitFlags.GetValueOrDefault();
			if (valueOrDefault6 != 0)
			{
				obj2 = $" (flags 0x{valueOrDefault6:X})";
				goto IL_042c;
			}
		}
		obj2 = "";
		goto IL_042c;
		IL_0234:
		foreach (ThermalZone zone in cpu.Zones)
		{
			List<string> list = new List<string>();
			achievedMHz = zone.TemperatureC;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault7 = achievedMHz.GetValueOrDefault();
				list.Add($"{valueOrDefault7:0.0} °C");
			}
			achievedMHz = zone.PassiveLimitPercent;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault8 = achievedMHz.GetValueOrDefault();
				list.Add($"passive limit {valueOrDefault8:0}%");
			}
			uint? throttleReasons = zone.ThrottleReasons;
			if (throttleReasons.HasValue)
			{
				uint valueOrDefault9 = throttleReasons.GetValueOrDefault();
				if (valueOrDefault9 != 0)
				{
					list.Add($"throttle reasons 0x{valueOrDefault9:X}");
				}
			}
			stringBuilder = s;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder);
			handler.AppendLiteral("Thermal zone ");
			handler.AppendFormatted(zone.Name);
			handler.AppendLiteral(": ");
			handler.AppendFormatted(string.Join(" · ", list));
			stringBuilder6.AppendLine(ref handler);
		}
		stringBuilder = s;
		StringBuilder stringBuilder7 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
		handler.AppendLiteral("Throttling:      ");
		handler.AppendFormatted(cpu.Level.Label());
		stringBuilder7.AppendLine(ref handler);
		string text = ThrottleReader.Reason(cpu, reading.Power, reading.Mode);
		if (text != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder8 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("Reason:          ");
			handler.AppendFormatted(text);
			stringBuilder8.AppendLine(ref handler);
		}
		return;
		IL_042c:
		handler.AppendFormatted((string)obj2);
		stringBuilder5.AppendLine(ref handler);
		goto IL_0234;
	}

	private static void Usb4Section(StringBuilder s, Reading reading)
	{
		s.AppendLine("=== USB4 / THUNDERBOLT ===");
		if (!reading.Usb4.HasAnything)
		{
			s.AppendLine("No USB4 host router or Thunderbolt controller on this machine.");
			return;
		}
		StringBuilder stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler;
		foreach (Usb4Router root in reading.Usb4.Roots)
		{
			foreach (var item3 in root.Flatten())
			{
				Usb4Router item = item3.Router;
				int item2 = item3.Depth;
				string value = new string(' ', item2 * 4);
				stringBuilder = s;
				StringBuilder stringBuilder2 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(3, 3, stringBuilder);
				handler.AppendFormatted(value);
				handler.AppendFormatted(item.DisplayName);
				handler.AppendLiteral(" [");
				handler.AppendFormatted(item.KindLabel);
				handler.AppendLiteral("]");
				stringBuilder2.AppendLine(ref handler);
				RouterLink link = item.Link;
				if (link != null)
				{
					string summary = link.Summary;
					if (summary != null)
					{
						stringBuilder = s;
						StringBuilder stringBuilder3 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(10, 3, stringBuilder);
						handler.AppendFormatted(value);
						handler.AppendLiteral("  • Link: ");
						handler.AppendFormatted(summary);
						handler.AppendFormatted((link.State != null) ? (", " + link.State) : "");
						stringBuilder3.AppendLine(ref handler);
					}
					string supported = link.Supported;
					if (supported != null)
					{
						stringBuilder = s;
						StringBuilder stringBuilder4 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
						handler.AppendFormatted(value);
						handler.AppendLiteral("  • Supports: ");
						handler.AppendFormatted(supported);
						stringBuilder4.AppendLine(ref handler);
					}
					string tunnelSummary = link.TunnelSummary;
					if (tunnelSummary != null)
					{
						stringBuilder = s;
						StringBuilder stringBuilder5 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder);
						handler.AppendFormatted(value);
						handler.AppendLiteral("  • Inside it: ");
						handler.AppendFormatted(tunnelSummary);
						stringBuilder5.AppendLine(ref handler);
					}
					string firmware = link.Firmware;
					if (firmware != null)
					{
						stringBuilder = s;
						StringBuilder stringBuilder6 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
						handler.AppendFormatted(value);
						handler.AppendLiteral("  • Firmware: ");
						handler.AppendFormatted(firmware);
						stringBuilder6.AppendLine(ref handler);
					}
				}
				string rootRouterInstanceId = item.RootRouterInstanceId;
				if (rootRouterInstanceId != null)
				{
					stringBuilder = s;
					StringBuilder stringBuilder7 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder);
					handler.AppendFormatted(value);
					handler.AppendLiteral("  • Root router: ");
					handler.AppendFormatted(rootRouterInstanceId);
					stringBuilder7.AppendLine(ref handler);
				}
				foreach (string controller in item.Controllers)
				{
					stringBuilder = s;
					StringBuilder stringBuilder8 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(20, 2, stringBuilder);
					handler.AppendFormatted(value);
					handler.AppendLiteral("  • USB controller: ");
					handler.AppendFormatted(controller);
					stringBuilder8.AppendLine(ref handler);
				}
				foreach (string pcieEndpoint in item.PcieEndpoints)
				{
					stringBuilder = s;
					StringBuilder stringBuilder9 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder);
					handler.AppendFormatted(value);
					handler.AppendLiteral("  • Over PCIe: ");
					handler.AppendFormatted(pcieEndpoint);
					stringBuilder9.AppendLine(ref handler);
				}
				uint? problemCode = item.ProblemCode;
				if (problemCode.HasValue)
				{
					uint valueOrDefault = problemCode.GetValueOrDefault();
					stringBuilder = s;
					StringBuilder stringBuilder10 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(13, 2, stringBuilder);
					handler.AppendFormatted(value);
					handler.AppendLiteral("  • PROBLEM: ");
					handler.AppendFormatted(ProblemCodes.Describe(valueOrDefault));
					stringBuilder10.AppendLine(ref handler);
				}
				stringBuilder = s;
				StringBuilder stringBuilder11 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
				handler.AppendFormatted(value);
				handler.AppendLiteral("  • Instance: ");
				handler.AppendFormatted(item.InstanceId);
				stringBuilder11.AppendLine(ref handler);
			}
		}
		stringBuilder = s;
		StringBuilder stringBuilder12 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(28, 1, stringBuilder);
		handler.AppendLiteral("DisplayPort tunnels in use: ");
		handler.AppendFormatted(reading.Usb4.DisplayTunnels);
		stringBuilder12.AppendLine(ref handler);
		Usb4Rundown rundown = reading.Usb4.Rundown;
		s.AppendLine((rundown != null) ? $"Link details read {rundown.CapturedAt:g} ({rundown.EventCount} events)." : "Link details not read. Run `WattsonCli --usb4` as administrator for speeds, lanes and tunnels.");
	}

	private static void PortsSection(StringBuilder s, Reading reading)
	{
		StringBuilder stringBuilder = s;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(22, 1, stringBuilder);
		handler.AppendLiteral("=== USB (");
		handler.AppendFormatted(reading.Usb.DeviceCount);
		handler.AppendLiteral(" devices) ===");
		stringBuilder2.AppendLine(ref handler);
		foreach (UsbController controller in reading.Usb.Controllers)
		{
			List<string> list = new List<string>();
			list.Add($"{controller.RootPortCount} root ports");
			if (controller.HasSuperSpeedPorts)
			{
				list.Add("USB 3");
			}
			if (controller.HasTypeCPorts)
			{
				list.Add("has USB-C");
			}
			if (controller.Usb4HostRouter != null)
			{
				list.Add("inside " + controller.Usb4HostRouter);
			}
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder);
			handler.AppendLiteral("Controller: ");
			handler.AppendFormatted(controller.Name);
			handler.AppendLiteral(" (");
			handler.AppendFormatted(string.Join(", ", list));
			handler.AppendLiteral(")");
			stringBuilder3.AppendLine(ref handler);
		}
		foreach (UsbConnector connector in reading.Usb.Connectors)
		{
			stringBuilder = s;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(4, 3, stringBuilder);
			handler.AppendFormatted(connector.Label);
			handler.AppendLiteral(" on ");
			handler.AppendFormatted(connector.Controller.Name);
			handler.AppendFormatted(connector.UserConnectable ? "" : " [firmware marks it not user-accessible]");
			stringBuilder4.AppendLine(ref handler);
			foreach (string fault in connector.Faults)
			{
				stringBuilder = s;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(10, 1, stringBuilder);
				handler.AppendLiteral("   FAULT: ");
				handler.AppendFormatted(fault);
				stringBuilder5.AppendLine(ref handler);
			}
			foreach (UsbDevice device in connector.Devices)
			{
				Device(s, reading, device, "   ");
			}
		}
		foreach (string error in reading.Usb.Errors)
		{
			stringBuilder = s;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
			handler.AppendLiteral("(scan: ");
			handler.AppendFormatted(error);
			handler.AppendLiteral(")");
			stringBuilder6.AppendLine(ref handler);
		}
	}

	private static void Device(StringBuilder s, Reading reading, UsbDevice device, string indent)
	{
		string text = string.Join(" · ", new string[2] { device.TypeLabel, device.Version }.Where((string x) => x != null));
		StringBuilder stringBuilder = s;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(0, 3, stringBuilder);
		handler.AppendFormatted(indent);
		handler.AppendFormatted(device.Name);
		handler.AppendFormatted((text.Length > 0) ? (" [" + text + "]") : "");
		stringBuilder2.AppendLine(ref handler);
		string speedDescription = device.SpeedDescription;
		if (speedDescription != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Speed: ");
			handler.AppendFormatted(speedDescription);
			stringBuilder3.AppendLine(ref handler);
		}
		int? maxPowerMilliamps = device.MaxPowerMilliamps;
		if (maxPowerMilliamps.HasValue)
		{
			int valueOrDefault = maxPowerMilliamps.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				stringBuilder = s;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(50, 3, stringBuilder);
				handler.AppendFormatted(indent);
				handler.AppendLiteral("  • Power: ");
				handler.AppendFormatted(valueOrDefault);
				handler.AppendLiteral(" mA at 5 V allocated (");
				handler.AppendFormatted((double)(valueOrDefault * 5) / 1000.0, "0.0");
				handler.AppendLiteral(" W, not measured)");
				stringBuilder4.AppendLine(ref handler);
			}
		}
		if (device.IsHub)
		{
			bool? hubBusPowered = device.HubBusPowered;
			if (hubBusPowered.HasValue)
			{
				bool valueOrDefault2 = hubBusPowered == true;
				stringBuilder = s;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 4, stringBuilder);
				handler.AppendFormatted(indent);
				handler.AppendLiteral("  • Hub: ");
				handler.AppendFormatted(valueOrDefault2 ? "bus-powered" : "self-powered");
				handler.AppendLiteral(", ");
				handler.AppendFormatted(device.HubPorts);
				handler.AppendLiteral(" ports");
				handler.AppendFormatted(device.MergedHalves ? ", USB 3 and USB 2 halves" : "");
				stringBuilder5.AppendLine(ref handler);
			}
		}
		string vendor = device.Vendor;
		if (vendor != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 3, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Vendor: ");
			handler.AppendFormatted(vendor);
			handler.AppendFormatted(device.VendorFromTable ? " (from vendor ID)" : "");
			stringBuilder6.AppendLine(ref handler);
		}
		string usbIds = device.UsbIds;
		if (usbIds != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder7 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(13, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • VID:PID: ");
			handler.AppendFormatted(usbIds);
			stringBuilder7.AppendLine(ref handler);
		}
		string serial = device.Serial;
		if (serial != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder8 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Serial: ");
			handler.AppendFormatted(serial);
			stringBuilder8.AppendLine(ref handler);
		}
		if (device.AltModes.Count > 0)
		{
			stringBuilder = s;
			StringBuilder stringBuilder9 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Alt modes: ");
			handler.AppendFormatted(string.Join(", ", device.AltModes.Select((AltModeInfo m) => m.Name + " (" + m.StateText + ")")));
			stringBuilder9.AppendLine(ref handler);
		}
		string altModeFailure = device.AltModeFailure;
		if (altModeFailure != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder10 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Alt mode: ");
			handler.AppendFormatted(altModeFailure);
			stringBuilder10.AppendLine(ref handler);
		}
		string verdict = device.Verdict;
		if (verdict != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder11 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(10, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Link: ");
			handler.AppendFormatted(verdict);
			stringBuilder11.AppendLine(ref handler);
		}
		string problemText = device.ProblemText;
		if (problemText != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder12 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(13, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • PROBLEM: ");
			handler.AppendFormatted(problemText);
			stringBuilder12.AppendLine(ref handler);
		}
		string text2 = ConnectionStatusText.Fault(device.Status);
		if (text2 != null)
		{
			stringBuilder = s;
			StringBuilder stringBuilder13 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • FAULT: ");
			handler.AppendFormatted(text2);
			stringBuilder13.AppendLine(ref handler);
		}
		foreach (VolumeInfo item in reading.VolumesOn(device))
		{
			stringBuilder = s;
			StringBuilder stringBuilder14 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 5, stringBuilder);
			handler.AppendFormatted(indent);
			handler.AppendLiteral("  • Volume ");
			handler.AppendFormatted(item.Root);
			handler.AppendLiteral(" ");
			handler.AppendFormatted(item.Label ?? "");
			handler.AppendLiteral(" ");
			handler.AppendFormatted(item.FileSystem ?? "");
			handler.AppendLiteral(": ");
			handler.AppendFormatted(item.Summary);
			stringBuilder14.AppendLine(ref handler);
		}
		foreach (UsbDevice child in device.Children)
		{
			Device(s, reading, child, indent + "    ");
		}
	}

	private static void DisplaysSection(StringBuilder s, Reading reading)
	{
		s.AppendLine("=== DISPLAYS ===");
		if (reading.Displays.Count == 0)
		{
			s.AppendLine("No active displays reported.");
		}
		foreach (DisplayInfo display in reading.Displays)
		{
			StringBuilder stringBuilder = s;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 3, stringBuilder);
			handler.AppendFormatted(display.Name);
			handler.AppendFormatted((display.Manufacturer != null) ? (" (" + display.Manufacturer + ")") : "");
			handler.AppendLiteral(": ");
			handler.AppendFormatted(display.Connection);
			stringBuilder2.AppendLine(ref handler);
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
			handler.AppendLiteral("   Mode:    ");
			handler.AppendFormatted(display.ModeSummary);
			stringBuilder3.AppendLine(ref handler);
			double? dataRateGbps = display.DataRateGbps;
			if (dataRateGbps.HasValue)
			{
				double valueOrDefault = dataRateGbps.GetValueOrDefault();
				stringBuilder = s;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(49, 2, stringBuilder);
				handler.AppendLiteral("   Needs:   ");
				handler.AppendFormatted(valueOrDefault, "0.00");
				handler.AppendLiteral(" Gbps uncompressed (pixel clock ");
				handler.AppendFormatted((double)display.PixelRate / 1000000.0, "0.##");
				handler.AppendLiteral(" MHz)");
				stringBuilder4.AppendLine(ref handler);
			}
			string compressionVerdict = display.CompressionVerdict;
			if (compressionVerdict != null)
			{
				stringBuilder = s;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral("   Verdict: ");
				handler.AppendFormatted(compressionVerdict);
				stringBuilder5.AppendLine(ref handler);
			}
		}
	}

	private static void FaultsSection(StringBuilder s, Reading reading)
	{
		s.AppendLine("=== FAULTS ===");
		bool flag = false;
		foreach (UsbConnector connector in reading.Usb.Connectors)
		{
			foreach (string fault in connector.Faults)
			{
				flag = true;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 2, s);
				handler.AppendFormatted(connector.Label);
				handler.AppendLiteral(": ");
				handler.AppendFormatted(fault);
				s.AppendLine(ref handler);
			}
			foreach (UsbDevice item in from r in connector.Devices.SelectMany((UsbDevice d) => d.Flatten())
				select r.Device)
			{
				string problemText = item.ProblemText;
				if (problemText != null)
				{
					flag = true;
					StringBuilder.AppendInterpolatedStringHandler handler2 = new StringBuilder.AppendInterpolatedStringHandler(2, 2, s);
					handler2.AppendFormatted(item.Name);
					handler2.AppendLiteral(": ");
					handler2.AppendFormatted(problemText);
					s.AppendLine(ref handler2);
				}
				string altModeFailure = item.AltModeFailure;
				if (altModeFailure != null)
				{
					flag = true;
					StringBuilder.AppendInterpolatedStringHandler handler3 = new StringBuilder.AppendInterpolatedStringHandler(17, 2, s);
					handler3.AppendFormatted(item.Name);
					handler3.AppendLiteral(": alternate mode ");
					handler3.AppendFormatted(altModeFailure);
					s.AppendLine(ref handler3);
				}
			}
		}
		foreach (Usb4Router item2 in reading.Usb4.All)
		{
			uint? problemCode = item2.ProblemCode;
			if (problemCode.HasValue)
			{
				uint valueOrDefault = problemCode.GetValueOrDefault();
				flag = true;
				StringBuilder.AppendInterpolatedStringHandler handler4 = new StringBuilder.AppendInterpolatedStringHandler(2, 2, s);
				handler4.AppendFormatted(item2.DisplayName);
				handler4.AppendLiteral(": ");
				handler4.AppendFormatted(ProblemCodes.Describe(valueOrDefault));
				s.AppendLine(ref handler4);
			}
		}
		if (reading.Power.DrainingOnCharger)
		{
			flag = true;
			s.AppendLine("Battery draining on external power.");
		}
		if (!flag)
		{
			s.AppendLine("None right now.");
		}
	}
}
