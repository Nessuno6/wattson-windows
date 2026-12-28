using Wattson.Core;

namespace Wattson.App;

internal static class Glyph
{
	public const string Refresh = "\ue72c";

	public const string Settings = "\ue713";

	public const string Usb = "\ue88e";

	public const string CardReader = "\ue7f1";

	public const string Saver = "\ue8be";

	public const string Storage = "\ueda2";

	public const string Ethernet = "\ue839";

	public const string Display = "\ue7f4";

	public const string Audio = "\ue767";

	public const string Camera = "\ue722";

	public const string Keyboard = "\ue765";

	public const string Mouse = "\ue962";

	public const string Phone = "\ue8ea";

	public const string Bolt = "\ue945";

	public const string Battery = "\uebaa";

	public const string Bluetooth = "\ue702";

	public const string Warning = "\ue7ba";

	public const string Plug = "\ue83e";

	public const string ChevronDown = "\ue70d";

	public const string ChevronUp = "\ue70e";

	public const string ChevronRight = "\ue76c";

	public const string Search = "\ue721";

	public const string Speed = "\uec4a";

	public const string Leaf = "\uec0a";

	public const string Folder = "\ue838";

	public const string Eject = "\ue7e8";

	public const string Clock = "\ue823";

	public const string Shield = "\uea18";

	public const string Thermometer = "\ue9ca";

	public static string Hub
	{
		get
		{
			if (!(Theme.IconFamily == "Segoe Fluent Icons"))
			{
				return "\ue88e";
			}
			return "\uf22c";
		}
	}

	public static string For(CardIcon icon)
	{
		return icon switch
		{
			CardIcon.Hub => Hub, 
			CardIcon.Storage => "\ueda2", 
			CardIcon.CardReader => "\ue7f1", 
			CardIcon.Ethernet => "\ue839", 
			CardIcon.Display => "\ue7f4", 
			CardIcon.Audio => "\ue767", 
			CardIcon.Camera => "\ue722", 
			CardIcon.Keyboard => "\ue765", 
			CardIcon.Mouse => "\ue962", 
			CardIcon.Phone => "\ue8ea", 
			CardIcon.Thunderbolt => "\ue945", 
			CardIcon.Battery => "\uebaa", 
			CardIcon.Bluetooth => "\ue702", 
			CardIcon.Warning => "\ue7ba", 
			CardIcon.Plug => "\ue83e", 
			_ => "\ue88e", 
		};
	}
}
