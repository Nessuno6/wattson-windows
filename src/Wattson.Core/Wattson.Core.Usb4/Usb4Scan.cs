using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Usb4;

public sealed class Usb4Scan
{
	public List<Usb4Router> Roots { get; set; } = new List<Usb4Router>();

	public int DisplayTunnels { get; set; }

	public Usb4Rundown? Rundown { get; set; }

	public bool HasAnything => Roots.Count > 0;

	public IEnumerable<Usb4Router> All => from r in Roots.SelectMany((Usb4Router r) => r.Flatten())
		select r.Router;
}
