using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Usb;

public sealed class BosInfo
{
	public List<int> CapabilityTypes { get; set; } = new List<int>();

	public bool Usb2Lpm { get; set; }

	public int? SuperSpeedSpeeds { get; set; }

	public List<SublinkSpeed> SuperSpeedPlusSpeeds { get; set; } = new List<SublinkSpeed>();

	public int? MinRxLanes { get; set; }

	public int? MinTxLanes { get; set; }

	public Guid? ContainerId { get; set; }

	public BillboardInfo? Billboard { get; set; }

	public bool DeclaresSuperSpeed
	{
		get
		{
			if (((SuperSpeedSpeeds & 8) ?? 0) != 0)
			{
				return true;
			}
			return SuperSpeedPlusSpeeds.Count > 0;
		}
	}

	public bool DeclaresSuperSpeedPlus => SuperSpeedPlusSpeeds.Any((SublinkSpeed s) => s.Protocol == 1 && s.Mbps >= 9999.0);

	public double? DeclaredMbps
	{
		get
		{
			double num = SuperSpeedPlusSpeeds.Where(delegate(SublinkSpeed s)
			{
				SublinkSpeed sublinkSpeed = s;
				return sublinkSpeed.Protocol == 1;
			}).Select(delegate(SublinkSpeed s)
			{
				SublinkSpeed sublinkSpeed = s;
				return sublinkSpeed.Mbps;
			}).DefaultIfEmpty(0.0)
				.Max();
			if (num > 0.0)
			{
				return num;
			}
			if (!DeclaresSuperSpeed)
			{
				return null;
			}
			return 5000.0;
		}
	}

	public static BosInfo? Parse(byte[]? data)
	{
		if (data == null || data.Length < 5 || data[1] != 15)
		{
			return null;
		}
		List<int> list = new List<int>();
		bool usb2Lpm = false;
		int? superSpeedSpeeds = null;
		int? minRxLanes = null;
		int? minTxLanes = null;
		List<SublinkSpeed> list2 = new List<SublinkSpeed>();
		Guid? containerId = null;
		BillboardInfo billboard = null;
		int num;
		for (int i = data[0]; i + 3 <= data.Length; i += num)
		{
			num = data[i];
			if (num < 3 || i + num > data.Length)
			{
				break;
			}
			if (data[i + 1] != 16)
			{
				continue;
			}
			byte b = data[i + 2];
			list.Add(b);
			Span<byte> span = data.AsSpan(i, num);
			switch (b)
			{
			case 2:
				if (num >= 7)
				{
					usb2Lpm = (BitConverter.ToUInt32(span.Slice(3, 4)) & 2) != 0;
				}
				break;
			case 3:
				if (num >= 10)
				{
					superSpeedSpeeds = BitConverter.ToUInt16(span.Slice(4, 2));
				}
				break;
			case 4:
				if (num >= 20)
				{
					containerId = new Guid(span.Slice(4, 16));
				}
				break;
			case 10:
				if (num >= 12)
				{
					int num2 = (int)((BitConverter.ToUInt32(span.Slice(4, 4)) & 0x1F) + 1);
					ushort num3 = BitConverter.ToUInt16(span.Slice(8, 2));
					minRxLanes = (num3 >> 8) & 0xF;
					minTxLanes = (num3 >> 12) & 0xF;
					for (int j = 0; j < num2 && 12 + 4 * j + 4 <= num; j++)
					{
						list2.Add(SublinkSpeed.Decode(BitConverter.ToUInt32(span.Slice(12 + 4 * j, 4))));
					}
				}
				break;
			case 13:
				if (num >= 44)
				{
					billboard = ParseBillboard(span);
				}
				break;
			}
		}
		return new BosInfo
		{
			CapabilityTypes = list,
			Usb2Lpm = usb2Lpm,
			SuperSpeedSpeeds = superSpeedSpeeds,
			SuperSpeedPlusSpeeds = list2,
			MinRxLanes = minRxLanes,
			MinTxLanes = minTxLanes,
			ContainerId = containerId,
			Billboard = billboard
		};
	}

	internal static BillboardInfo ParseBillboard(ReadOnlySpan<byte> cap)
	{
		byte num = cap[0];
		byte b = cap[4];
		int num2 = num - 4 * b;
		List<AltModeInfo> list = new List<AltModeInfo>();
		if (num2 >= 40)
		{
			for (int i = 0; i < b; i++)
			{
				int num3 = num2 + 4 * i;
				int state = (cap[8 + i / 4] >> 2 * (i % 4)) & 3;
				list.Add(new AltModeInfo
				{
					Svid = (cap[num3] | (cap[num3 + 1] << 8)),
					Mode = cap[num3 + 2],
					StringIndex = cap[num3 + 3],
					State = state
				});
			}
		}
		int? num4 = ((num2 >= 44) ? new int?(cap[40] | (cap[41] << 8)) : ((int?)null));
		int? additionalFailureInfo = ((num2 >= 44) ? new int?(cap[42]) : ((int?)null));
		return new BillboardInfo
		{
			AdditionalInfoUrlIndex = cap[3],
			PreferredMode = cap[5],
			VconnPower = (cap[6] | (cap[7] << 8)),
			Version = ((num4.HasValue && num4.GetValueOrDefault() > 0) ? num4 : ((int?)null)),
			AdditionalFailureInfo = additionalFailureInfo,
			Modes = list
		};
	}
}
