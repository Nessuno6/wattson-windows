using System;
using System.Runtime.InteropServices;

namespace Wattson.Core.Native;

internal static class PowrProf
{
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void EffectivePowerModeCallback(int mode, IntPtr context);

	public const int SystemBatteryState = 5;

	public const int ProcessorInformation = 11;

	[DllImport("powrprof.dll")]
	public unsafe static extern uint CallNtPowerInformation(int level, void* input, int inputSize, void* output, int outputSize);

	[DllImport("powrprof.dll")]
	public static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);

	[DllImport("powrprof.dll")]
	public static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);

	[DllImport("powrprof.dll")]
	public static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);

	[DllImport("powrprof.dll")]
	public static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);

	[DllImport("powrprof.dll")]
	public static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, uint value);

	[DllImport("powrprof.dll")]
	public static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, uint value);

	[DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
	public static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme, IntPtr subgroup, IntPtr setting, byte[]? buffer, ref uint size);

	[DllImport("powrprof.dll")]
	public static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);

	[DllImport("powrprof.dll")]
	public static extern uint PowerGetActualOverlayScheme(out Guid overlay);

	[DllImport("powrprof.dll")]
	public static extern uint PowerSetActiveOverlayScheme(Guid overlay);

	[DllImport("powrprof.dll")]
	public static extern uint PowerGetUserConfiguredACPowerMode(out Guid mode);

	[DllImport("powrprof.dll")]
	public static extern uint PowerGetUserConfiguredDCPowerMode(out Guid mode);

	[DllImport("powrprof.dll")]
	public static extern uint PowerSetUserConfiguredACPowerMode(ref Guid mode);

	[DllImport("powrprof.dll")]
	public static extern uint PowerSetUserConfiguredDCPowerMode(ref Guid mode);

	[DllImport("powrprof.dll")]
	public static extern int PowerRegisterForEffectivePowerModeNotifications(uint version, EffectivePowerModeCallback callback, IntPtr context, out IntPtr handle);

	[DllImport("powrprof.dll")]
	public static extern int PowerUnregisterFromEffectivePowerModeNotifications(IntPtr handle);

	[DllImport("kernel32.dll")]
	public static extern IntPtr LocalFree(IntPtr memory);
}
