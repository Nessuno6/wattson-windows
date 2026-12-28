using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Wattson.Core.Display;
using Wattson.Core.Native;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core.Report;

public static class Capture
{
	public static string FileName(string label)
	{
		string text = new string(label.Select(delegate(char c)
		{
			bool flag = char.IsLetterOrDigit(c);
			if (!flag)
			{
				flag = ((c == '-' || c == '_') ? true : false);
			}
			return flag ? c : '-';
		}).ToArray()).Trim('-');
		if (text.Length == 0)
		{
			text = "capture";
		}
		return $"wattson-capture-{text}-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
	}

	public static string Take(string label)
	{
		StringBuilder stringBuilder2;
		StringBuilder stringBuilder = (stringBuilder2 = new StringBuilder());
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(35, 1, stringBuilder2);
		handler.AppendLiteral("# Wattson for Windows raw capture: ");
		handler.AppendFormatted(label);
		stringBuilder3.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder2);
		handler.AppendLiteral("# Taken ");
		handler.AppendFormatted(DateTime.Now, "O");
		stringBuilder4.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder5 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(18, 2, stringBuilder2);
		handler.AppendLiteral("# Windows ");
		handler.AppendFormatted(Environment.OSVersion.Version);
		handler.AppendLiteral(", build ");
		handler.AppendFormatted<object>(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "DisplayVersion", "?"));
		stringBuilder5.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder6 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(12, 2, stringBuilder2);
		handler.AppendLiteral("# Machine: ");
		handler.AppendFormatted<object>(Registry.GetValue("HKEY_LOCAL_MACHINE\\HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemManufacturer", "?"));
		handler.AppendLiteral(" ");
		handler.AppendFormatted<object>(Registry.GetValue("HKEY_LOCAL_MACHINE\\HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemProductName", "?"));
		stringBuilder6.AppendLine(ref handler);
		stringBuilder.AppendLine("# WARNING: this file carries serial numbers — the machine's battery and every attached device's. Read it before sending it to anyone.");
		stringBuilder.AppendLine();
		Section(stringBuilder, "SYSTEM_POWER_STATUS", delegate
		{
			Kernel32.GetSystemPowerStatus(out var status);
			return $"ACLineStatus={status.ACLineStatus} BatteryFlag={status.BatteryFlag} BatteryLifePercent={status.BatteryLifePercent} SystemStatusFlag={status.SystemStatusFlag} BatteryLifeTime={status.BatteryLifeTime} BatteryFullLifeTime={status.BatteryFullLifeTime}";
		});
		Section(stringBuilder, "SYSTEM_BATTERY_STATE (raw)", () => Convert.ToHexString(SystemPower.RawBatteryState()));
		Section(stringBuilder, "PROCESSOR_POWER_INFORMATION", () => string.Join("\n", from p in SystemPower.ReadProcessors()
			select $"cpu {p.Number}: max {p.MaxMhz} MHz, current {p.CurrentMhz} MHz, limit {p.MhzLimit} MHz"));
		Section(stringBuilder, "Battery class", delegate
		{
			List<string> list = new List<string>();
			foreach (BatteryInfo item in new BatteryReader().Read())
			{
				list.Add(item.DevicePath ?? "");
				PropertyInfo[] properties = typeof(BatteryInfo).GetProperties();
				foreach (PropertyInfo propertyInfo in properties)
				{
					list.Add($"  {propertyInfo.Name} = {propertyInfo.GetValue(item)}");
				}
			}
			return (list.Count == 0) ? "(no batteries)" : string.Join("\n", list);
		});
		Section(stringBuilder, "Performance counters", delegate
		{
			using PdhQuery pdhQuery = new PdhQuery();
			string[] obj = new string[13]
			{
				"\\Energy Meter(*)\\Power", "\\Energy Meter(*)\\Energy", "\\Power Meter(*)\\Power", "\\Processor Information(*)\\% Processor Performance", "\\Processor Information(*)\\Processor Frequency", "\\Processor Information(*)\\% Processor Time", "\\Processor Information(*)\\% Performance Limit", "\\Processor Information(*)\\Performance Limit Flags", "\\Processor Information(*)\\% Processor Utility", "\\Thermal Zone Information(*)\\Temperature",
				"\\Thermal Zone Information(*)\\High Precision Temperature", "\\Thermal Zone Information(*)\\% Passive Limit", "\\Thermal Zone Information(*)\\Throttle Reasons"
			};
			List<string> list = obj.Where(pdhQuery.Add).ToList();
			pdhQuery.Collect();
			Thread.Sleep(1000);
			pdhQuery.Collect();
			List<string> list2 = new List<string>();
			string[] array = obj;
			foreach (string text in array)
			{
				if (!list.Contains(text))
				{
					list2.Add(text + ": (not on this machine)");
				}
				else
				{
					foreach (var (value, value2) in pdhQuery.Instances(text))
					{
						list2.Add($"{text} [{value}] = {value2}");
					}
				}
			}
			return string.Join("\n", list2);
		});
		Section(stringBuilder, "NVML", delegate
		{
			using NvidiaGpu nvidiaGpu = NvidiaGpu.TryOpen();
			if (nvidiaGpu == null)
			{
				return "(not available)";
			}
			return string.Join("\n", from g in nvidiaGpu.Read()
				select $"{g.Name}: power {g.PowerWatts} W, limit {g.PowerLimitWatts} W, temp {g.TemperatureC} C, clock {g.GraphicsMHz}/{g.MaxGraphicsMHz} MHz, util {g.UtilizationPercent}%, reasons 0x{g.ThrottleReasons:X}, P{g.PState}");
		});
		Section(stringBuilder, "Power plan and mode", delegate
		{
			List<string> lines = new List<string>();
			Guid? value = PowerModeControl.ActiveScheme();
			List<string> list = lines;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(17, 2);
			defaultInterpolatedStringHandler.AppendLiteral("active scheme ");
			defaultInterpolatedStringHandler.AppendFormatted(value);
			defaultInterpolatedStringHandler.AppendLiteral(" (");
			object obj = ((!value.HasValue) ? "?" : PowerModeControl.SchemeName(value.GetValueOrDefault()));
			defaultInterpolatedStringHandler.AppendFormatted((string)obj);
			defaultInterpolatedStringHandler.AppendLiteral(")");
			list.Add(defaultInterpolatedStringHandler.ToStringAndClear());
			Try("PowerGetEffectiveOverlayScheme", () => (PowrProf.PowerGetEffectiveOverlayScheme(out var overlay), overlay));
			Try("PowerGetActualOverlayScheme", () => (PowrProf.PowerGetActualOverlayScheme(out var overlay), overlay));
			Try("PowerGetUserConfiguredACPowerMode", () => (PowrProf.PowerGetUserConfiguredACPowerMode(out var mode), mode));
			Try("PowerGetUserConfiguredDCPowerMode", () => (PowrProf.PowerGetUserConfiguredDCPowerMode(out var mode), mode));
			PowerModeState powerModeState = PowerModeControl.Read();
			lines.Add($"energy saver threshold AC {powerModeState.EnergySaverThresholdAc}, DC {powerModeState.EnergySaverThresholdDc}");
			return string.Join("\n", lines);
			void Try(string name, Func<(uint, Guid)> call)
			{
				try
				{
					var (value2, value3) = call();
					lines.Add($"{name}: result {value2}, {value3}");
				}
				catch (Exception ex)
				{
					lines.Add(name + ": " + ex.GetType().Name);
				}
			}
		});
		UsbScanner.RawLog log = new UsbScanner.RawLog();
		UsbScan usb = null;
		Section(stringBuilder, "USB hub IOCTLs (raw buffers)", delegate
		{
			usb = UsbScanner.Scan(readDescriptors: true, log);
			return string.Join("\n", log.Lines);
		});
		Section(stringBuilder, "PnP: USB, USB4 and Thunderbolt devnodes", delegate
		{
			List<string> list = new List<string>();
			List<string> list2 = PnpNode.InstanceIds("USB").Concat(PnpNode.InstanceIds("USB4")).ToList();
			foreach (string item2 in PnpNode.InstanceIds("PCI"))
			{
				PnpNode pnpNode = PnpNode.FromInstanceId(item2);
				if (pnpNode != null)
				{
					string text = pnpNode.FriendlyName ?? "";
					string text2 = string.Join(" ", pnpNode.CompatibleIds);
					if (text2.Contains("CC_0C03", StringComparison.OrdinalIgnoreCase) || text2.Contains("CC_0C0340", StringComparison.OrdinalIgnoreCase) || (text2.Contains("CC_0880", StringComparison.OrdinalIgnoreCase) && text.Contains("Thunderbolt", StringComparison.OrdinalIgnoreCase)) || text2.Contains("CC_0604", StringComparison.OrdinalIgnoreCase) || text.Contains("Thunderbolt", StringComparison.OrdinalIgnoreCase) || text.Contains("USB4", StringComparison.OrdinalIgnoreCase))
					{
						list2.Add(item2);
					}
				}
			}
			foreach (string item3 in list2.Distinct())
			{
				PnpNode pnpNode2 = PnpNode.FromInstanceId(item3);
				if (pnpNode2 != null)
				{
					list.Add("[" + item3 + "]");
					list.Add("  parent = " + pnpNode2.Parent?.InstanceId);
					foreach (var (text3, text4) in pnpNode2.AllProperties())
					{
						list.Add("  " + text3 + " = " + text4);
					}
				}
			}
			return string.Join("\n", list);
		});
		Section(stringBuilder, "USB4 rundown file", delegate
		{
			string filePath = Usb4Rundown.FilePath;
			return File.Exists(filePath) ? File.ReadAllText(filePath) : "(never read; run WattsonCli --usb4 as administrator first for link details)";
		});
		Section(stringBuilder, "Display paths", () => string.Join("\n", from d in DisplayReader.Read()
			select $"{d.Name} mfg={d.Manufacturer} product=0x{d.ProductCode:X4} tech={d.OutputTechnology} active={d.Width}x{d.Height} total={d.TotalWidth}x{d.TotalHeight} pixelRate={d.PixelRate} refresh={d.RefreshHz} bpc={d.BitsPerChannel} encoding={d.ColorEncoding} hdr={d.HdrEnabled} interlaced={d.Interlaced}"));
		Section(stringBuilder, "Volumes", () => string.Join("\n", from v in VolumeReader.Read()
			select $"{v.VolumeName} mounts=[{string.Join(", ", v.MountPoints)}] label={v.Label} fs={v.FileSystem} total={v.TotalBytes} free={v.FreeBytes} disks=[{string.Join(",", v.DiskNumbers)}] ancestry=[{string.Join(" < ", v.Ancestry)}]"));
		return stringBuilder.ToString();
	}

	private static void Section(StringBuilder s, string title, Func<string> body)
	{
		StringBuilder stringBuilder = s;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder);
		handler.AppendLiteral("## ");
		handler.AppendFormatted(title);
		stringBuilder2.AppendLine(ref handler);
		try
		{
			s.AppendLine(body());
		}
		catch (Exception ex)
		{
			stringBuilder = s;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 2, stringBuilder);
			handler.AppendLiteral("(failed: ");
			handler.AppendFormatted(ex.GetType().Name);
			handler.AppendLiteral(": ");
			handler.AppendFormatted(ex.Message);
			handler.AppendLiteral(")");
			stringBuilder3.AppendLine(ref handler);
		}
		s.AppendLine();
	}
}
