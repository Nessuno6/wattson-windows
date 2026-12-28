using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core.Report;

public static class HealthCheck
{
	public static int Run(TextWriter output)
	{
		int failures = 0;
		SystemPower.Status? status = SystemPower.ReadStatus();
		bool hasValue = status.HasValue;
		object obj;
		if (status.HasValue)
		{
			SystemPower.Status valueOrDefault = status.GetValueOrDefault();
			obj = "AC " + (valueOrDefault.AcOnline?.ToString() ?? "unknown") + ", battery " + (valueOrDefault.BatteryPresentFlag ? (valueOrDefault.Percent + "%") : "none");
		}
		else
		{
			obj = "no answer";
		}
		Line("GetSystemPowerStatus", hasValue, (string)obj, required: true);
		SystemPower.BatteryState? batteryState = SystemPower.ReadBatteryState();
		bool hasValue2 = batteryState.HasValue;
		object obj2;
		if (batteryState.HasValue)
		{
			SystemPower.BatteryState valueOrDefault2 = batteryState.GetValueOrDefault();
			obj2 = $"present {valueOrDefault2.BatteryPresent}, rate {valueOrDefault2.Rate} mW";
		}
		else
		{
			obj2 = "no answer";
		}
		Line("SYSTEM_BATTERY_STATE", hasValue2, (string)obj2, required: true);
		List<BatteryInfo> list = new BatteryReader().Read();
		Line("Battery class IOCTLs", list.Count > 0, (list.Count > 0) ? string.Join("; ", list.Select((BatteryInfo x) => $"{x.Name ?? "battery"}: rate {x.RateMilliWatts?.ToString() ?? "?"} mW, {x.Capacity?.ToString() ?? "?"} mWh")) : "no battery (normal on a desktop)");
		using (EnergyMeter energyMeter = new EnergyMeter())
		{
			Thread.Sleep(300);
			EnergyMeter.Reading reading = energyMeter.Read();
			Line("Energy Meter counters (RAPL)", energyMeter.IsAvailable, (!energyMeter.IsAvailable) ? "not present (common on AMD)" : (reading.HasAnything ? string.Join(", ", reading.Meters.Select((KeyValuePair<string, double> m) => $"{m.Key} {m.Value:0.0} W")) : "present, no sample yet"));
		}
		using (ThrottleReader throttleReader = new ThrottleReader())
		{
			Thread.Sleep(500);
			ThrottleSnapshot throttleSnapshot = throttleReader.Read();
			bool isSupported = throttleReader.IsSupported;
			double? achievedMHz = throttleSnapshot.AchievedMHz;
			object obj3;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault3 = achievedMHz.GetValueOrDefault();
				obj3 = $"{valueOrDefault3:0} MHz, limit {throttleSnapshot.PerformanceLimitPercent?.ToString("0") ?? "?"}%";
			}
			else
			{
				obj3 = "no sample";
			}
			Line("Processor Information counters", isSupported, (string)obj3, required: true);
			Line("Thermal Zone counters", throttleSnapshot.Zones.Count > 0, (throttleSnapshot.Zones.Count > 0) ? string.Join(", ", throttleSnapshot.Zones.Select((ThermalZone z) => $"{z.Name} {z.TemperatureC:0} °C")) : "none exposed");
			bool hasValue3 = throttleSnapshot.CeilingMHz.HasValue;
			achievedMHz = throttleSnapshot.CeilingMHz;
			object obj4;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault4 = achievedMHz.GetValueOrDefault();
				obj4 = $"{valueOrDefault4:0} MHz";
			}
			else
			{
				obj4 = "not declared by this CPU";
			}
			Line("CPUID leaf 16h (max clock)", hasValue3, (string)obj4);
		}
		try
		{
			using NvidiaGpu nvidiaGpu = NvidiaGpu.TryOpen();
			List<GpuReading> list2 = nvidiaGpu?.Read() ?? new List<GpuReading>();
			Line("NVML (NVIDIA GPU)", list2.Count > 0, (list2.Count > 0) ? string.Join(", ", list2.Select((GpuReading g) => $"{g.Name} {g.PowerWatts:0.0} W")) : "no NVIDIA driver");
		}
		catch (Exception ex)
		{
			Line("NVML (NVIDIA GPU)", ok: false, ex.Message);
		}
		PowerModeState powerModeState = PowerModeControl.Read();
		Line("Power plan", powerModeState.Scheme.HasValue, powerModeState.SchemeName ?? "unknown", required: true);
		Line("Power mode overlay", powerModeState.OverlayAvailable, powerModeState.OverlayAvailable ? PowerModeControl.Label(powerModeState.Overlay) : "not available on this plan or Windows");
		bool energySaverSettingsAvailable = powerModeState.EnergySaverSettingsAvailable;
		uint? energySaverThresholdDc = powerModeState.EnergySaverThresholdDc;
		object obj5;
		if (energySaverThresholdDc.HasValue)
		{
			uint valueOrDefault5 = energySaverThresholdDc.GetValueOrDefault();
			obj5 = $"{valueOrDefault5}% on battery";
		}
		else
		{
			obj5 = "not readable";
		}
		Line("Energy saver threshold", energySaverSettingsAvailable, (string)obj5);
		using (EffectivePowerModeWatcher effectivePowerModeWatcher = new EffectivePowerModeWatcher())
		{
			Thread.Sleep(200);
			bool isActive = effectivePowerModeWatcher.IsActive;
			int? current = effectivePowerModeWatcher.Current;
			object obj6 = (current.HasValue ? PowerModeControl.EffectiveLabel(current.GetValueOrDefault()) : (effectivePowerModeWatcher.IsActive ? "registered" : "not available"));
			Line("Effective power mode notification", isActive, (string)obj6);
		}
		UsbScan usbScan = UsbScanner.Scan(readDescriptors: false);
		Line("USB host controllers", usbScan.Controllers.Count > 0, $"{usbScan.Controllers.Count} controllers, {usbScan.Controllers.Sum((UsbController c) => c.RootPortCount)} root ports", required: true);
		Line("USB hub IOCTLs", usbScan.Errors.Count == 0, (usbScan.Errors.Count == 0) ? $"{usbScan.DeviceCount} devices" : string.Join("; ", usbScan.Errors.Take(3)));
		Line("Port connector properties", usbScan.Controllers.Any((UsbController c) => c.HasTypeCPorts || c.RootPortCount > 0), usbScan.Controllers.Any((UsbController c) => c.HasTypeCPorts) ? "USB-C ports reported" : "no USB-C ports reported");
		Usb4Scan usb4Scan = Usb4Scanner.Scan(usbScan.Controllers);
		Line("USB4 / Thunderbolt routers", usb4Scan.HasAnything, usb4Scan.HasAnything ? string.Join(", ", usb4Scan.Roots.Select((Usb4Router r) => $"{r.DisplayName} ({r.KindLabel}, {r.Children.Count} attached)")) : "none on this machine");
		Usb4Rundown usb4Rundown = Usb4Rundown.Load(Usb4Rundown.FilePath);
		Line("USB4 link rundown file", usb4Rundown != null, (usb4Rundown != null) ? $"read {usb4Rundown.CapturedAt:g}" : "never read (WattsonCli --usb4, as administrator)");
		List<DisplayInfo> list3 = DisplayReader.Read();
		Line("DisplayConfig", list3.Count > 0, string.Join(", ", list3.Select((DisplayInfo d) => d.Name + " via " + d.Connection)), required: true);
		List<VolumeInfo> list4 = VolumeReader.Read();
		Line("Volumes", list4.Count > 0, $"{list4.Count((VolumeInfo v) => v.MountPoints.Count > 0)} mounted", required: true);
		return (failures != 0) ? 1 : 0;
		void Line(string source, bool ok, string detail, bool required = false)
		{
			if (!ok && required)
			{
				failures++;
			}
			output.WriteLine($"{(ok ? "ok  " : (required ? "FAIL" : "--  "))}  {source,-34} {detail}");
		}
	}
}
