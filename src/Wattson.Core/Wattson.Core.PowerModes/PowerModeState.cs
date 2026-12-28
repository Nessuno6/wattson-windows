using System;

namespace Wattson.Core.PowerModes;

public sealed class PowerModeState
{
	public Guid? Scheme { get; set; }

	public string? SchemeName { get; set; }

	public Overlay Overlay { get; set; } = Overlay.Unknown;

	public Guid? OverlayGuid { get; set; }

	public string? Effective { get; set; }

	public bool OverlayAvailable { get; set; }

	public uint? EnergySaverThresholdAc { get; set; }

	public uint? EnergySaverThresholdDc { get; set; }

	public bool EnergySaverSettingsAvailable => EnergySaverThresholdDc.HasValue;
}
