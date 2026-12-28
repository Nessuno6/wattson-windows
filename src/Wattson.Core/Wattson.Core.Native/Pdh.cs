using System;
using System.Runtime.InteropServices;

namespace Wattson.Core.Native;

internal static class Pdh
{
	[StructLayout(LayoutKind.Explicit)]
	public struct PDH_FMT_COUNTERVALUE
	{
		[FieldOffset(0)]
		public uint CStatus;

		[FieldOffset(8)]
		public double doubleValue;
	}

	public const uint PDH_FMT_DOUBLE = 512u;

	public const uint PDH_FMT_NOCAP100 = 32768u;

	public const uint PDH_MORE_DATA = 2147485650u;

	[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
	public static extern uint PdhOpenQueryW(string? source, IntPtr userData, out IntPtr query);

	[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
	public static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr userData, out IntPtr counter);

	[DllImport("pdh.dll")]
	public static extern uint PdhCollectQueryData(IntPtr query);

	[DllImport("pdh.dll")]
	public static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out PDH_FMT_COUNTERVALUE value);

	[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
	public static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref int bufferSize, out int count, IntPtr buffer);

	[DllImport("pdh.dll")]
	public static extern uint PdhCloseQuery(IntPtr query);
}
