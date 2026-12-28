namespace Wattson.Core.Usb;

public sealed class AltModeInfo
{
	public int Svid { get; set; }

	public int Mode { get; set; }

	public int StringIndex { get; set; }

	public int State { get; set; }

	public string Name => SvidName(Svid);

	public string StateText => State switch
	{
		3 => "running", 
		2 => "tried and failed", 
		1 => "not attempted, or exited", 
		_ => "failed (no reason given)", 
	};

	public static string SvidName(int svid)
	{
		return svid switch
		{
			65281 => "DisplayPort", 
			32903 => "Thunderbolt", 
			1452 => "Apple", 
			6127 => "Lenovo", 
			16700 => "Dell", 
			1008 => "HP", 
			7516 => "Fresco Logic", 
			8457 => "VIA Labs", 
			1256 => "Samsung", 
			6353 => "Google", 
			2821 => "ASUS", 
			5426 => "Razer", 
			32902 => "Intel", 
			_ => $"SVID 0x{svid:X4}", 
		};
	}
}
