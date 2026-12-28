namespace Wattson.Core.Display;

public sealed class DisplayInfo
{
	public string Name { get; set; } = "Display";

	public string? Manufacturer { get; set; }

	public int ProductCode { get; set; }

	public int OutputTechnology { get; set; }

	public int Width { get; set; }

	public int Height { get; set; }

	public double RefreshHz { get; set; }

	public int TotalWidth { get; set; }

	public int TotalHeight { get; set; }

	public ulong PixelRate { get; set; }

	public int? BitsPerChannel { get; set; }

	public int? ColorEncoding { get; set; }

	public bool? HdrEnabled { get; set; }

	public bool Interlaced { get; set; }

	public string Connection => OutputTechnology switch
	{
		0 => "VGA", 
		4 => "DVI", 
		5 => "HDMI", 
		6 => "LVDS (built in)", 
		10 => "DisplayPort", 
		11 => "Embedded DisplayPort (built in)", 
		13 => "Embedded UDI (built in)", 
		15 => "Miracast (wireless)", 
		16 => "USB display (indirect, e.g. DisplayLink)", 
		17 => "Virtual display", 
		18 => "DisplayPort over USB4 / Thunderbolt", 
		int.MinValue => "Built in", 
		-1 => "Other", 
		_ => $"output type {OutputTechnology}", 
	};

	public bool IsInternal
	{
		get
		{
			switch (OutputTechnology)
			{
			case int.MinValue:
			case 6:
			case 11:
			case 13:
				return true;
			default:
				return false;
			}
		}
	}

	public bool IsUsb4Tunnel => OutputTechnology == 18;

	public string ModeSummary
	{
		get
		{
			string text = $"{Width} × {Height} at {RefreshHz:0.##} Hz";
			int? bitsPerChannel = BitsPerChannel;
			if (bitsPerChannel.HasValue)
			{
				int valueOrDefault = bitsPerChannel.GetValueOrDefault();
				text += $", {valueOrDefault}-bit";
			}
			string encodingLabel = EncodingLabel;
			if (encodingLabel != null)
			{
				text = text + " " + encodingLabel;
			}
			if (HdrEnabled == true)
			{
				text += ", HDR";
			}
			return text;
		}
	}

	private string? EncodingLabel => ColorEncoding switch
	{
		0 => "RGB", 
		1 => "YCbCr 4:4:4", 
		2 => "YCbCr 4:2:2", 
		3 => "YCbCr 4:2:0", 
		_ => null, 
	};

	public double? DataRateGbps
	{
		get
		{
			if (PixelRate != 0L)
			{
				int? bitsPerChannel = BitsPerChannel;
				if (bitsPerChannel.HasValue)
				{
					int valueOrDefault = bitsPerChannel.GetValueOrDefault();
					bitsPerChannel = ColorEncoding;
					double num = PixelRate;
					return num * bitsPerChannel switch
					{
						2 => 2.0 * (double)valueOrDefault, 
						3 => 1.5 * (double)valueOrDefault, 
						_ => 3.0 * (double)valueOrDefault, 
					} / 1000000000.0;
				}
			}
			return null;
		}
	}

	public string? CompressionVerdict
	{
		get
		{
			double? dataRateGbps = DataRateGbps;
			double valueOrDefault;
			int num;
			if (dataRateGbps.HasValue)
			{
				valueOrDefault = dataRateGbps.GetValueOrDefault();
				int outputTechnology = OutputTechnology;
				if (outputTechnology <= 10)
				{
					if (outputTechnology != 5)
					{
						if (outputTechnology == 10)
						{
							goto IL_016d;
						}
					}
					else
					{
						if (valueOrDefault > 42.67)
						{
							return $"Needs {valueOrDefault:0.0} Gbps uncompressed, more than HDMI 2.1 can carry: it is being compressed (DSC).";
						}
						if (valueOrDefault > 14.4)
						{
							return $"Needs {valueOrDefault:0.0} Gbps uncompressed, more than HDMI 2.0 carries: this link is HDMI 2.1 FRL, or compressed.";
						}
					}
				}
				else
				{
					if (outputTechnology == 11)
					{
						num = 2;
						goto IL_00dc;
					}
					if (outputTechnology == 18)
					{
						goto IL_016d;
					}
				}
				goto IL_0174;
			}
			return null;
			IL_00dc:
			if (valueOrDefault > 77.37)
			{
				goto IL_0136;
			}
			if (num != 2)
			{
				if (num != 3)
				{
					goto IL_0136;
				}
				if (valueOrDefault > 25.92)
				{
					return $"Needs {valueOrDefault:0.0} Gbps uncompressed, more than DisplayPort 1.4 carries: this link is DisplayPort 2.x, or compressed (DSC).";
				}
			}
			goto IL_0174;
			IL_0136:
			return $"Needs {valueOrDefault:0.0} Gbps uncompressed, more than any DisplayPort link carries: it is being compressed (DSC).";
			IL_016d:
			num = 3;
			goto IL_00dc;
			IL_0174:
			return null;
		}
	}
}
