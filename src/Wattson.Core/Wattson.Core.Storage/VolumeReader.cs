using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Wattson.Core.Native;

namespace Wattson.Core.Storage;

public static class VolumeReader
{
	private static readonly Guid DiskInterface = new Guid("53f56307-b6bf-11d0-94f2-00a0c91efb8b");

	public static List<VolumeInfo> Read()
	{
		Dictionary<int, List<string>> disks = DiskAncestry();
		List<VolumeInfo> list = new List<VolumeInfo>();
		char[] array = new char[512];
		IntPtr intPtr = Kernel32.FindFirstVolumeW(array, array.Length);
		if (intPtr == new IntPtr(-1))
		{
			return list;
		}
		try
		{
			do
			{
				string volume = new string(array).TrimEnd('\0');
				try
				{
					VolumeInfo volumeInfo = ReadVolume(volume, disks);
					if (volumeInfo != null)
					{
						list.Add(volumeInfo);
					}
				}
				catch
				{
				}
				Array.Clear(array);
			}
			while (Kernel32.FindNextVolumeW(intPtr, array, array.Length));
			return list;
		}
		finally
		{
			Kernel32.FindVolumeClose(intPtr);
		}
	}

	private static VolumeInfo? ReadVolume(string volume, Dictionary<int, List<string>> disks)
	{
		List<string> list = new List<string>();
		char[] array = new char[1024];
		if (Kernel32.GetVolumePathNamesForVolumeNameW(volume, array, array.Length, out var _))
		{
			list = CfgMgr.MultiString(array);
		}
		List<int> list2 = new List<int>();
		using (SafeFileHandle safeFileHandle = Kernel32.CreateFileW(volume.TrimEnd('\\'), 0u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero))
		{
			if (!safeFileHandle.IsInvalid)
			{
				byte[] array2 = Kernel32.Ioctl(safeFileHandle, Ioctl.VolumeGetVolumeDiskExtents, null, 200);
				if (array2 != null && array2.Length >= 8)
				{
					int num = BitConverter.ToInt32(array2, 0);
					for (int i = 0; i < num && 8 + 24 * i + 4 <= array2.Length; i++)
					{
						list2.Add(BitConverter.ToInt32(array2, 8 + 24 * i));
					}
				}
			}
		}
		string text = null;
		string text2 = null;
		ulong totalBytes = 0uL;
		ulong freeBytes = 0uL;
		if (list.Count > 0)
		{
			StringBuilder stringBuilder = new StringBuilder(261);
			StringBuilder stringBuilder2 = new StringBuilder(261);
			if (Kernel32.GetVolumeInformationW(volume, stringBuilder, stringBuilder.Capacity, out var _, out var _, out var _, stringBuilder2, stringBuilder2.Capacity))
			{
				text = stringBuilder.ToString();
				text2 = stringBuilder2.ToString();
			}
			if (Kernel32.GetDiskFreeSpaceExW(volume, out var _, out var total, out var totalFree))
			{
				totalBytes = total;
				freeBytes = totalFree;
			}
		}
		List<string> value;
		List<string> ancestry = list2.SelectMany((int d) => disks.TryGetValue(d, out value) ? value : new List<string>()).Distinct().ToList();
		return new VolumeInfo
		{
			VolumeName = volume,
			MountPoints = list,
			Label = (string.IsNullOrWhiteSpace(text) ? null : text),
			FileSystem = (string.IsNullOrWhiteSpace(text2) ? null : text2),
			TotalBytes = totalBytes,
			FreeBytes = freeBytes,
			DiskNumbers = list2,
			Ancestry = ancestry
		};
	}

	private static Dictionary<int, List<string>> DiskAncestry()
	{
		Dictionary<int, List<string>> dictionary = new Dictionary<int, List<string>>();
		foreach (string item in PnpNode.Interfaces(DiskInterface))
		{
			using SafeFileHandle safeFileHandle = Kernel32.CreateFileW(item, 0u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
			if (safeFileHandle.IsInvalid)
			{
				continue;
			}
			byte[] array = Kernel32.Ioctl(safeFileHandle, Ioctl.StorageGetDeviceNumber, null, 12);
			if (array == null || array.Length < 8)
			{
				continue;
			}
			PnpNode pnpNode = PnpNode.FromInterface(item);
			if (pnpNode != null)
			{
				List<string> list = new List<string> { pnpNode.InstanceId };
				list.AddRange(from a in pnpNode.Ancestors()
					select a.InstanceId);
				dictionary[BitConverter.ToInt32(array, 4)] = list;
			}
		}
		return dictionary;
	}

	public static string? EjectDevice(string usbInstanceId)
	{
		PnpNode pnpNode = PnpNode.FromInstanceId(usbInstanceId);
		if (pnpNode == null)
		{
			return "The device is no longer there.";
		}
		return pnpNode.RequestEject();
	}
}
