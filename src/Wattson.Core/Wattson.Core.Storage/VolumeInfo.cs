using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Storage;

public sealed class VolumeInfo
{
	public string VolumeName { get; set; } = "";

	public List<string> MountPoints { get; set; } = new List<string>();

	public string? Label { get; set; }

	public string? FileSystem { get; set; }

	public ulong TotalBytes { get; set; }

	public ulong FreeBytes { get; set; }

	public List<int> DiskNumbers { get; set; } = new List<int>();

	public List<string> Ancestry { get; set; } = new List<string>();

	public string Id => VolumeName;

	public string DisplayName
	{
		get
		{
			string label = Label;
			string text;
			if (label == null || label.Length <= 0)
			{
				text = MountPoints.FirstOrDefault();
				if (text == null)
				{
					return "Volume";
				}
			}
			else
			{
				text = label;
			}
			return text;
		}
	}

	public string? Root => MountPoints.FirstOrDefault();

	public string Summary
	{
		get
		{
			if (TotalBytes == 0L)
			{
				return "size unknown";
			}
			return Format.Bytes(FreeBytes) + " free of " + Format.Bytes(TotalBytes);
		}
	}

	public bool LivesOn(string instanceId)
	{
		if (instanceId.Length > 0)
		{
			return Ancestry.Any((string a) => a.Equals(instanceId, StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}
}
