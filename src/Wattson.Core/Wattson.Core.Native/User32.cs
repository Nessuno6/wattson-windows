using System;
using System.Runtime.InteropServices;

namespace Wattson.Core.Native;

internal static class User32
{
	public const uint QDC_ONLY_ACTIVE_PATHS = 2u;

	[DllImport("user32.dll")]
	public static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

	[DllImport("user32.dll")]
	public unsafe static extern int QueryDisplayConfig(uint flags, ref uint pathCount, byte* paths, ref uint modeCount, byte* modes, IntPtr topology);

	[DllImport("user32.dll")]
	public unsafe static extern int DisplayConfigGetDeviceInfo(byte* packet);
}
