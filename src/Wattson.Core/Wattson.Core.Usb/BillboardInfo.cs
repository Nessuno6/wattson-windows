using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Usb;

public sealed class BillboardInfo
{
	public int AdditionalInfoUrlIndex { get; set; }

	public int PreferredMode { get; set; }

	public int VconnPower { get; set; }

	public int? Version { get; set; }

	public int? AdditionalFailureInfo { get; set; }

	public List<AltModeInfo> Modes { get; set; } = new List<AltModeInfo>();

	public string? Failure
	{
		get
		{
			List<AltModeInfo> list = Modes.Where(delegate(AltModeInfo m)
			{
				int state = m.State;
				return (state == 0 || state == 2) ? true : false;
			}).ToList();
			int? additionalFailureInfo;
			if (list.Count == 0)
			{
				additionalFailureInfo = AdditionalFailureInfo;
				if (additionalFailureInfo.HasValue)
				{
					int valueOrDefault = additionalFailureInfo.GetValueOrDefault();
					if ((valueOrDefault & 3) != 0)
					{
						if ((valueOrDefault & 1) == 0)
						{
							return "USB PD negotiation failed";
						}
						return "Not enough power for the alternate mode";
					}
				}
				return null;
			}
			string text = string.Join(", ", list.Select((AltModeInfo m) => m.Name + " " + m.StateText));
			additionalFailureInfo = AdditionalFailureInfo;
			if (additionalFailureInfo.HasValue)
			{
				int valueOrDefault2 = additionalFailureInfo.GetValueOrDefault();
				if ((valueOrDefault2 & 1) != 0)
				{
					text += " — not enough power";
				}
				if ((valueOrDefault2 & 2) != 0)
				{
					text += " — USB PD negotiation failed";
				}
			}
			return text;
		}
	}

	public string? Running
	{
		get
		{
			List<string> list = (from m in Modes
				where m.State == 3
				select m.Name).Distinct().ToList();
			if (list.Count != 0)
			{
				return string.Join(", ", list);
			}
			return null;
		}
	}
}
