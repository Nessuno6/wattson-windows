using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Wattson.Core.Native;

internal static class Kernel32
{
	public struct SYSTEM_POWER_STATUS
	{
		public byte ACLineStatus;

		public byte BatteryFlag;

		public byte BatteryLifePercent;

		public byte SystemStatusFlag;

		public int BatteryLifeTime;

		public int BatteryFullLifeTime;
	}

	public const uint GENERIC_READ = 2147483648u;

	public const uint GENERIC_WRITE = 1073741824u;

	public const uint FILE_SHARE_READ = 1u;

	public const uint FILE_SHARE_WRITE = 2u;

	public const uint OPEN_EXISTING = 3u;

	public const uint FILE_ATTRIBUTE_NORMAL = 128u;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

	[DllImport("kernel32.dll", SetLastError = true)]
	public unsafe static extern bool DeviceIoControl(SafeFileHandle handle, uint code, void* input, int inputSize, void* output, int outputSize, out int returned, IntPtr overlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern IntPtr FindFirstVolumeW(char[] name, int length);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool FindNextVolumeW(IntPtr handle, char[] name, int length);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool FindVolumeClose(IntPtr handle);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool GetVolumePathNamesForVolumeNameW(string volume, char[] names, int length, out int needed);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool GetVolumeInformationW(string root, StringBuilder label, int labelSize, out uint serial, out uint maxComponent, out uint flags, StringBuilder fileSystem, int fileSystemSize);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool GetDiskFreeSpaceExW(string root, out ulong freeToCaller, out ulong total, out ulong totalFree);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	public static extern uint GetDriveTypeW(string root);

	public static SafeFileHandle Open(string path, uint access = 3221225472u)
	{
		return CreateFileW(path, access, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
	}

	public unsafe static byte[]? Ioctl(SafeFileHandle handle, uint code, byte[]? input, int outputSize)
	{
		byte[] array = new byte[Math.Max(outputSize, 0)];
		fixed (byte* input2 = input)
		{
			fixed (byte* output = array)
			{
				if (!DeviceIoControl(handle, code, input2, (input != null) ? input.Length : 0, output, array.Length, out var returned, IntPtr.Zero))
				{
					return null;
				}
				if (returned < array.Length)
				{
					Array.Resize(ref array, returned);
				}
				return array;
			}
		}
	}

	public unsafe static byte[]? IoctlInPlace(SafeFileHandle handle, uint code, byte[] buffer)
	{
		fixed (byte* ptr = buffer)
		{
			if (!DeviceIoControl(handle, code, ptr, buffer.Length, ptr, buffer.Length, out var returned, IntPtr.Zero))
			{
				return null;
			}
			byte[] array = new byte[returned];
			Array.Copy(buffer, array, returned);
			return array;
		}
	}

	public static string? WideString(byte[] buffer, int offset, int maxBytes = int.MaxValue)
	{
		if (offset >= buffer.Length)
		{
			return null;
		}
		int count = Math.Min(buffer.Length - offset, maxBytes) & -2;
		string text = Encoding.Unicode.GetString(buffer, offset, count);
		int num = text.IndexOf('\0');
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		return text;
	}
}
