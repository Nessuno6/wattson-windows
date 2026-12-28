using System;
using System.Runtime.InteropServices;
using Wattson.Core.Native;

namespace Wattson.Core.PowerModes;

public static class PowerModeControl
{
	public static readonly Guid BalancedScheme = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");

	public static readonly Guid EfficiencyOverlay = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");

	public static readonly Guid BalancedOverlay = Guid.Empty;

	public static readonly Guid BetterPerformanceOverlay = new Guid("3af9b8d9-7c97-431d-ad78-34a8bfea439f");

	public static readonly Guid BestPerformanceOverlay = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

	private static Guid EnergySaverSubgroup = new Guid("de830923-a562-41af-a086-e3a2c6bad2da");

	private static Guid EnergySaverThreshold = new Guid("e69653ca-cf7f-4f05-aa73-cb833fa90ad4");

	public static Overlay FromGuid(Guid guid)
	{
		if (guid == EfficiencyOverlay)
		{
			return Overlay.BestEfficiency;
		}
		if (guid == BalancedOverlay)
		{
			return Overlay.Balanced;
		}
		if (guid == BetterPerformanceOverlay)
		{
			return Overlay.BetterPerformance;
		}
		if (guid == BestPerformanceOverlay)
		{
			return Overlay.BestPerformance;
		}
		return Overlay.Unknown;
	}

	public static Guid ToGuid(Overlay overlay)
	{
		return overlay switch
		{
			Overlay.BestEfficiency => EfficiencyOverlay, 
			Overlay.BetterPerformance => BetterPerformanceOverlay, 
			Overlay.BestPerformance => BestPerformanceOverlay, 
			_ => BalancedOverlay, 
		};
	}

	public static string Label(Overlay overlay)
	{
		return overlay switch
		{
			Overlay.BestEfficiency => "Best power efficiency", 
			Overlay.Balanced => "Balanced", 
			Overlay.BetterPerformance => "Better performance", 
			Overlay.BestPerformance => "Best performance", 
			_ => "Custom", 
		};
	}

	public static string EffectiveLabel(int mode)
	{
		return mode switch
		{
			0 => "Energy saver", 
			1 => "Better battery", 
			2 => "Balanced", 
			3 => "Better performance", 
			4 => "Best performance", 
			5 => "Game mode", 
			6 => "Mixed reality", 
			_ => $"mode {mode}", 
		};
	}

	public static Guid? ActiveScheme()
	{
		try
		{
			if (PowrProf.PowerGetActiveScheme(IntPtr.Zero, out var scheme) != 0 || scheme == IntPtr.Zero)
			{
				return null;
			}
			Guid value = Marshal.PtrToStructure<Guid>(scheme);
			PowrProf.LocalFree(scheme);
			return value;
		}
		catch
		{
			return null;
		}
	}

	public static string? SchemeName(Guid scheme)
	{
		try
		{
			uint size = 0u;
			PowrProf.PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, null, ref size);
			if (size == 0)
			{
				return null;
			}
			byte[] buffer = new byte[size];
			return (PowrProf.PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, buffer, ref size) == 0) ? Kernel32.WideString(buffer, 0) : null;
		}
		catch
		{
			return null;
		}
	}

	public static PowerModeState Read(int? effectiveMode = null)
	{
		Guid? guid = ActiveScheme();
		Guid? overlayGuid = null;
		bool flag = false;
		try
		{
			if (PowrProf.PowerGetEffectiveOverlayScheme(out var overlay) == 0)
			{
				overlayGuid = overlay;
				flag = true;
			}
		}
		catch (EntryPointNotFoundException)
		{
		}
		uint? energySaverThresholdAc = null;
		uint? energySaverThresholdDc = null;
		if (guid.HasValue)
		{
			Guid scheme = guid.GetValueOrDefault();
			try
			{
				if (PowrProf.PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref EnergySaverSubgroup, ref EnergySaverThreshold, out var value) == 0)
				{
					energySaverThresholdAc = value;
				}
				if (PowrProf.PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref EnergySaverSubgroup, ref EnergySaverThreshold, out var value2) == 0)
				{
					energySaverThresholdDc = value2;
				}
			}
			catch
			{
			}
		}
		PowerModeState obj2 = new PowerModeState
		{
			Scheme = guid
		};
		object obj3 = ((!guid.HasValue) ? null : SchemeName(guid.GetValueOrDefault()));
		obj2.SchemeName = (string)obj3;
		obj2.OverlayAvailable = flag && guid == BalancedScheme;
		int overlay2 = (int)((!overlayGuid.HasValue) ? Overlay.Unknown : FromGuid(overlayGuid.GetValueOrDefault()));
		obj2.Overlay = (Overlay)overlay2;
		obj2.OverlayGuid = overlayGuid;
		object obj4 = ((!effectiveMode.HasValue) ? null : EffectiveLabel(effectiveMode.GetValueOrDefault()));
		obj2.Effective = (string)obj4;
		obj2.EnergySaverThresholdAc = energySaverThresholdAc;
		obj2.EnergySaverThresholdDc = energySaverThresholdDc;
		return obj2;
	}

	public static string? SetOverlay(Overlay overlay, bool onAc)
	{
		Guid mode = ToGuid(overlay);
		try
		{
			try
			{
				if (onAc)
				{
					PowrProf.PowerSetUserConfiguredACPowerMode(ref mode);
				}
				else
				{
					PowrProf.PowerSetUserConfiguredDCPowerMode(ref mode);
				}
			}
			catch (EntryPointNotFoundException)
			{
			}
			uint num = PowrProf.PowerSetActiveOverlayScheme(mode);
			return (num == 0) ? null : $"Windows refused the power mode change (error {num}).";
		}
		catch (EntryPointNotFoundException)
		{
			return "This version of Windows has no power mode slider.";
		}
	}

	public static string? SetEnergySaverThreshold(uint? acPercent, uint dcPercent)
	{
		Guid? guid = ActiveScheme();
		if (guid.HasValue)
		{
			Guid scheme = guid.GetValueOrDefault();
			try
			{
				uint num = PowrProf.PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref EnergySaverSubgroup, ref EnergySaverThreshold, dcPercent);
				if (num == 0 && acPercent.HasValue)
				{
					uint valueOrDefault = acPercent.GetValueOrDefault();
					num = PowrProf.PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref EnergySaverSubgroup, ref EnergySaverThreshold, valueOrDefault);
				}
				switch (num)
				{
				case 5u:
					return "Windows needs administrator rights to change this power plan.";
				default:
					return $"Windows refused the change (error {num}).";
				case 0u:
					PowrProf.PowerSetActiveScheme(IntPtr.Zero, ref scheme);
					return null;
				}
			}
			catch (Exception ex)
			{
				return ex.Message;
			}
		}
		return "Could not read the active power plan.";
	}
}
