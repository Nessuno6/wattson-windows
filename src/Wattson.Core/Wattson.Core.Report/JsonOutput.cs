using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;

namespace Wattson.Core.Report;

public static class JsonOutput
{
	private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
	{
		WriteIndented = true,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
		Converters = { (JsonConverter)new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
	};

	public static string Render(Reading reading)
	{
		PowerSnapshot power = reading.Power;
		return JsonSerializer.Serialize(new
		{
			version = typeof(JsonOutput).Assembly.GetName().Version?.ToString(3),
			at = reading.At,
			power = new
			{
				externalPower = power.AcOnline,
				hasBattery = power.HasBattery,
				batteryPercent = power.BatteryPercent,
				batteryState = power.BatteryState,
				batteryWatts = power.BatteryWatts,
				systemWatts = power.SystemWatts,
				batteryVolts = power.BatteryVolts,
				remainingWh = power.RemainingWh,
				fullChargeWh = power.FullWh,
				designWh = power.DesignWh,
				capacityPercent = power.CapacityPercent,
				cycleCount = power.CycleCount,
				temperatureC = power.TemperatureC,
				minutesToEmpty = power.MinutesToEmpty,
				minutesToFull = power.MinutesToFull,
				drainingOnCharger = power.DrainingOnCharger,
				energySaverOn = power.EnergySaverOn,
				batteries = power.Batteries,
				rapl = new
				{
					packageWatts = power.Meters.PackageWatts,
					coresWatts = power.Meters.CoresWatts,
					graphicsWatts = power.Meters.GraphicsWatts,
					memoryWatts = power.Meters.MemoryWatts,
					meters = power.Meters.Meters
				},
				gpus = power.Gpus.Select((GpuReading g) => new
				{
					Name = g.Name,
					PowerWatts = g.PowerWatts,
					PowerLimitWatts = g.PowerLimitWatts,
					TemperatureC = g.TemperatureC,
					GraphicsMHz = g.GraphicsMHz,
					MaxGraphicsMHz = g.MaxGraphicsMHz,
					UtilizationPercent = g.UtilizationPercent,
					PState = g.PState,
					ThrottleReasons = g.ThrottleReasons,
					limitingReasons = g.LimitingReasons
				}),
				componentWatts = power.ComponentWatts
			},
			powerMode = ((reading.Mode == null) ? null : new
			{
				scheme = reading.Mode.Scheme,
				schemeName = reading.Mode.SchemeName,
				overlay = (reading.Mode.OverlayAvailable ? PowerModeControl.Label(reading.Mode.Overlay) : null),
				overlayGuid = reading.Mode.OverlayGuid,
				energySaverThresholdAc = reading.Mode.EnergySaverThresholdAc,
				energySaverThresholdDc = reading.Mode.EnergySaverThresholdDc
			}),
			cpu = ((reading.Cpu == null) ? null : new
			{
				CpuName = reading.Cpu.CpuName,
				AchievedMHz = reading.Cpu.AchievedMHz,
				BaseMHz = reading.Cpu.BaseMHz,
				CeilingMHz = reading.Cpu.CeilingMHz,
				BusyPercent = reading.Cpu.BusyPercent,
				PerformanceLimitPercent = reading.Cpu.PerformanceLimitPercent,
				PerformanceLimitFlags = reading.Cpu.PerformanceLimitFlags,
				thermalZones = reading.Cpu.Zones,
				level = reading.Cpu.Level.Label(),
				reason = ThrottleReader.Reason(reading.Cpu, power, reading.Mode)
			}),
			usb4 = new
			{
				routers = reading.Usb4.Roots,
				displayTunnels = reading.Usb4.DisplayTunnels,
				rundownCapturedAt = reading.Usb4.Rundown?.CapturedAt
			},
			usb = new
			{
				controllers = reading.Usb.Controllers,
				connectors = reading.Usb.Connectors,
				deviceCount = reading.Usb.DeviceCount,
				errors = reading.Usb.Errors
			},
			displays = reading.Displays.Select((DisplayInfo d) => new
			{
				Name = d.Name,
				Manufacturer = d.Manufacturer,
				ProductCode = d.ProductCode,
				connection = d.Connection,
				Width = d.Width,
				Height = d.Height,
				RefreshHz = d.RefreshHz,
				TotalWidth = d.TotalWidth,
				TotalHeight = d.TotalHeight,
				PixelRate = d.PixelRate,
				BitsPerChannel = d.BitsPerChannel,
				ColorEncoding = d.ColorEncoding,
				HdrEnabled = d.HdrEnabled,
				dataRateGbps = d.DataRateGbps,
				compression = d.CompressionVerdict
			}),
			volumes = reading.Volumes.Where((VolumeInfo v) => v.MountPoints.Count > 0)
		}, Options);
	}
}
